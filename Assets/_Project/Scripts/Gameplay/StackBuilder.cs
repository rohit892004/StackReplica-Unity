using System.Collections.Generic;
using UnityEngine;

namespace StackReplica
{
    /// <summary>
    /// The core mechanic: slides the current slab back and forth, and when asked
    /// to place it, works out the overlap, cuts off the overhang, snaps perfects
    /// and regrows the slab after a streak of perfects.
    ///
    /// It knows nothing about score, menus or sound; GameManager calls
    /// SpawnNext() and PlaceCurrent() and reacts to the result.
    /// </summary>
    public class StackBuilder : MonoBehaviour
    {
        [SerializeField] StackSettings settings;
        [SerializeField] BlockPool pool;

        readonly List<Block> tower = new List<Block>();
        Block basePillar;
        Block moving;
        Color movingColor;
        bool movingOnX;     // slabs alternate between the X and Z axis
        float travel;       // distance the moving slab has travelled since it spawned
        float speed;
        float speedMultiplier = 1f;
        float perfectTolerance;
        int perfectStreak;
        int streakBeforeMiss;

        // The top of the tower, i.e. what the next slab must land on.
        Vector3 topCenter;  // only x and z are used
        Vector2 topSize;    // x = width (X axis), y = depth (Z axis)

        public StackSettings Settings => settings;
        public float StartHue { get; private set; }
        public int Height => tower.Count;
        public float TopY => settings != null ? tower.Count * settings.blockHeight : 0f;

        void Awake()
        {
            if (settings == null || pool == null)
            {
                Debug.LogError("StackBuilder: a reference is missing. Run Tools > Stack Replica > Build Game Scene again.", this);
                enabled = false;
                return;
            }
            perfectTolerance = settings.perfectTolerance;
        }

        /// <summary>Updates speed multiplier and perfect window from LevelSystem.</summary>
        public void SetDifficulty(float newSpeedMultiplier, float newPerfectTolerance)
        {
            speedMultiplier = Mathf.Max(0.1f, newSpeedMultiplier);
            perfectTolerance = Mathf.Max(0.005f, newPerfectTolerance);
        }

        /// <summary>Shifts the run's base hue forward (used on level up).</summary>
        public void ShiftHue(float amount)
        {
            StartHue = Mathf.Repeat(StartHue + amount, 1f);
        }

        /// <summary>Removes the falling missed slab and restores streak for a rewarded continue.</summary>
        public void PrepareContinue()
        {
            if (pool == null) return;
            pool.ReleaseAllFalling();
            perfectStreak = streakBeforeMiss;
            movingOnX = !movingOnX; // SpawnNext() flips it back so the player retries this axis
        }

        /// <summary>Clears the tower and picks a new colour for the next run.</summary>
        public void ResetTower()
        {
            if (settings == null || pool == null) return;
            for (int i = 0; i < tower.Count; i++) pool.Release(tower[i]);
            tower.Clear();

            if (moving != null)
            {
                pool.Release(moving);
                moving = null;
            }
            pool.ReleaseAllFalling();

            perfectStreak = 0;
            streakBeforeMiss = 0;
            movingOnX = false;
            StartHue = Random.value;
            topCenter = Vector3.zero;
            topSize = settings.baseSize;

            Color pillarColor = StackColors.Block(settings, StartHue, 0);
            if (basePillar == null)
            {
                Vector3 size = new Vector3(settings.baseSize.x, settings.basePillarHeight, settings.baseSize.y);
                Vector3 position = new Vector3(0f, -settings.basePillarHeight * 0.5f, 0f); // top surface at y = 0
                basePillar = pool.Get(position, size, pillarColor);
            }
            else
            {
                pool.Paint(basePillar, pillarColor);
            }
        }

        /// <summary>Creates the next slab on the other axis, at the start of its slide.</summary>
        public void SpawnNext()
        {
            if (settings == null || pool == null) return;
            movingOnX = !movingOnX;
            travel = 0f;
            speed = settings.SpeedFor(tower.Count) * speedMultiplier;

            int index = tower.Count + 1;
            float y = (index - 0.5f) * settings.blockHeight;
            Vector3 size = new Vector3(topSize.x, settings.blockHeight, topSize.y);

            Vector3 position = new Vector3(topCenter.x, y, topCenter.z);
            SetAxis(ref position, AxisValue(topCenter) - settings.spawnDistance);

            movingColor = StackColors.Block(settings, StartHue, index);
            moving = pool.Get(position, size, movingColor);
        }

        void Update()
        {
            if (moving == null) return; // nothing to do on the menu or game-over screen

            travel += speed * Time.deltaTime;
            // PingPong goes 0 -> 2d -> 0 -> ..., shifted so the slab swings from -d to +d.
            float offset = Mathf.PingPong(travel, settings.spawnDistance * 2f) - settings.spawnDistance;

            Vector3 position = moving.transform.position;
            SetAxis(ref position, AxisValue(topCenter) + offset);
            moving.transform.position = position;
        }

        /// <summary>Stops the moving slab and resolves where it landed.</summary>
        public PlacementResult PlaceCurrent()
        {
            if (moving == null || settings == null || pool == null)
            {
                Debug.LogError("StackBuilder.PlaceCurrent called without an active moving slab or required references.", this);
                return new PlacementResult(PlacementKind.Missed, 0, topCenter, Vector3.zero, TopY);
            }

            Block block = moving;
            moving = null;

            Vector3 position = block.transform.position;
            float below = AxisValue(topCenter);        // centre of the slab underneath
            float size = AxisValue(topSize);           // its size on this axis
            float delta = AxisValue(position) - below; // how far off we are
            float miss = Mathf.Abs(delta);

            // 1) Perfect: snap into place, nothing is cut.
            if (miss <= perfectTolerance)
            {
                perfectStreak++;
                float newSize = size;
                if (perfectStreak >= settings.regrowAfterPerfects)
                {
                    newSize = Mathf.Min(size + settings.regrowAmount, AxisValue(settings.baseSize));
                }

                SetAxis(ref position, below);
                AddToTower(block, position, newSize);
                return new PlacementResult(PlacementKind.Perfect, perfectStreak, position, block.transform.localScale, TopY);
            }

            int prevStreak = perfectStreak;
            perfectStreak = 0;
            float overlap = size - miss;

            // 2) Missed the tower: the whole slab falls.
            if (overlap < settings.minOverlap)
            {
                streakBeforeMiss = prevStreak;
                pool.Drop(block, settings.debrisLifetime);
                return new PlacementResult(PlacementKind.Missed, 0, position, block.transform.localScale, TopY);
            }

            streakBeforeMiss = 0;

            // 3) Normal cut: keep the overlapping part, drop the overhang.
            float direction = Mathf.Sign(delta);
            float keptCenter = below + delta * 0.5f;
            float cutCenter = keptCenter + direction * (overlap + miss) * 0.5f;

            Vector3 cutPosition = position;
            SetAxis(ref cutPosition, cutCenter);
            Vector3 cutSize = block.transform.localScale;
            SetAxis(ref cutSize, miss);
            pool.Drop(pool.Get(cutPosition, cutSize, movingColor), settings.debrisLifetime);

            SetAxis(ref position, keptCenter);
            AddToTower(block, position, overlap);
            return new PlacementResult(PlacementKind.Placed, 0, position, block.transform.localScale, TopY);
        }

        void AddToTower(Block block, Vector3 position, float axisSize)
        {
            Vector3 scale = block.transform.localScale;
            SetAxis(ref scale, axisSize);
            block.transform.localScale = scale;
            block.transform.position = position;
            tower.Add(block);

            topCenter = new Vector3(position.x, 0f, position.z);
            topSize = new Vector2(scale.x, scale.z);
        }

        // ---- Axis helpers: read/write the X or Z component depending on the current slab ----

        float AxisValue(Vector3 v) => movingOnX ? v.x : v.z;
        float AxisValue(Vector2 sizeXZ) => movingOnX ? sizeXZ.x : sizeXZ.y;

        void SetAxis(ref Vector3 v, float value)
        {
            if (movingOnX) v.x = value;
            else v.z = value;
        }
    }
}
