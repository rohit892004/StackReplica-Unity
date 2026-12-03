using System.Collections;
using UnityEngine;

namespace StackReplica
{
    /// <summary>
    /// The white ripple that spreads out around a slab on a PERFECT drop.
    /// Built from four thin bars (a rectangular frame) that expand outwards.
    /// The bars are created once and re-used.
    /// </summary>
    public class PerfectRing : MonoBehaviour
    {
        [SerializeField] StackSettings settings;
        [SerializeField] GameManager game;
        [SerializeField] Material ringMaterial;
        [SerializeField] float thickness = 0.06f;
        [SerializeField] float startGap = 0.04f;

        readonly Transform[] bars = new Transform[4];
        Coroutine playing;

        void Awake()
        {
            if (settings == null || game == null)
            {
                Debug.LogError("PerfectRing: a reference is missing. Run Tools > Stack Replica > Build Game Scene again.", this);
                enabled = false;
                return;
            }
            for (int i = 0; i < bars.Length; i++)
            {
                GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.name = "RingBar";
                Destroy(bar.GetComponent<Collider>()); // purely visual: must not hit falling pieces
                MeshRenderer meshRenderer = bar.GetComponent<MeshRenderer>();
                meshRenderer.sharedMaterial = ringMaterial;
                meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bar.transform.SetParent(transform, false);
                bar.SetActive(false);
                bars[i] = bar.transform;
            }
        }

        void OnEnable()
        {
            if (game == null) return;
            game.BlockPlaced += HandleBlockPlaced;
            game.RunReset += Hide;
        }

        void OnDisable()
        {
            if (game == null) return;
            game.BlockPlaced -= HandleBlockPlaced;
            game.RunReset -= Hide;
        }

        void HandleBlockPlaced(PlacementResult result)
        {
            if (!result.Perfect) return;
            if (playing != null) StopCoroutine(playing);
            playing = StartCoroutine(Play(result.Position, result.Size));
        }

        IEnumerator Play(Vector3 center, Vector3 size)
        {
            float y = center.y - size.y * 0.5f + thickness * 0.5f; // around the bottom edge of the slab
            SetBarsActive(true);

            float duration = Mathf.Max(settings.ringDuration, 0.01f);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                float easeOut = 1f - (1f - k) * (1f - k); // fast at first, then slows down
                Layout(center, y, size, Mathf.Lerp(startGap, settings.ringGrow, easeOut));
                yield return null;
            }

            SetBarsActive(false);
            playing = null;
        }

        void Layout(Vector3 c, float y, Vector3 size, float gap)
        {
            float halfX = size.x * 0.5f + gap;
            float halfZ = size.z * 0.5f + gap;
            Vector3 alongX = new Vector3(size.x + 2f * gap + thickness, thickness, thickness);
            Vector3 alongZ = new Vector3(thickness, thickness, size.z + 2f * gap + thickness);

            bars[0].SetPositionAndRotation(new Vector3(c.x, y, c.z + halfZ), Quaternion.identity);
            bars[1].SetPositionAndRotation(new Vector3(c.x, y, c.z - halfZ), Quaternion.identity);
            bars[2].SetPositionAndRotation(new Vector3(c.x + halfX, y, c.z), Quaternion.identity);
            bars[3].SetPositionAndRotation(new Vector3(c.x - halfX, y, c.z), Quaternion.identity);
            bars[0].localScale = alongX;
            bars[1].localScale = alongX;
            bars[2].localScale = alongZ;
            bars[3].localScale = alongZ;
        }

        void Hide()
        {
            if (playing != null)
            {
                StopCoroutine(playing);
                playing = null;
            }
            SetBarsActive(false);
        }

        void SetBarsActive(bool active)
        {
            for (int i = 0; i < bars.Length; i++) bars[i].gameObject.SetActive(active);
        }
    }
}
