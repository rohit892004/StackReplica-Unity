using UnityEngine;

namespace StackReplica
{
    /// <summary>
    /// Orthographic camera looking at the tower from a corner (so both slide axes are visible).
    /// Rises smoothly as the tower grows, and zooms out to show the whole tower on game over.
    /// Does no work at all once it has reached its target.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        [SerializeField] StackSettings settings;
        [SerializeField] GameManager game;
        [SerializeField] Vector3 viewAngles = new Vector3(30f, 45f, 0f);
        [SerializeField] float distance = 40f;

        Camera cam;
        float focusY, targetFocusY, focusVelocity;
        float size, targetSize, sizeVelocity;
        float smoothTime;
        bool settled;

        void Awake()
        {
            if (settings == null || game == null)
            {
                Debug.LogError("CameraRig: a reference is missing. Run Tools > Stack Replica > Build Game Scene again.", this);
                enabled = false;
                return;
            }
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            // We never use OnMouseDown-style events, so stop Unity raycasting for them every frame.
            cam.eventMask = 0;
            transform.rotation = Quaternion.Euler(viewAngles);
        }

        void OnEnable()
        {
            if (game == null) return;
            game.RunReset += HandleRunReset;
            game.BlockPlaced += HandleBlockPlaced;
            game.StateChanged += HandleStateChanged;
        }

        void OnDisable()
        {
            if (game == null) return;
            game.RunReset -= HandleRunReset;
            game.BlockPlaced -= HandleBlockPlaced;
            game.StateChanged -= HandleStateChanged;
        }

        void Start()
        {
            // First frame: jump straight to the menu view instead of gliding in.
            focusY = targetFocusY = settings.cameraLookAhead;
            size = targetSize = NormalSize();
            Apply();
            settled = true;
        }

        void HandleRunReset()
        {
            MoveTo(settings.cameraLookAhead, NormalSize(), settings.gameOverZoomTime);
        }

        void HandleBlockPlaced(PlacementResult result)
        {
            if (result.Missed) return;
            MoveTo(result.TowerTopY + settings.cameraLookAhead, NormalSize(), settings.cameraFollowTime);
        }

        void HandleStateChanged(GameState state)
        {
            if (state == GameState.Playing)
            {
                MoveTo(game.Stack.TopY + settings.cameraLookAhead, NormalSize(), settings.cameraFollowTime);
                return;
            }
            if (state != GameState.GameOver) return;

            // Frame the whole tower: a vertical tower of height H looks H * cos(pitch) tall on screen.
            float towerHeight = game.Stack.TopY;
            float onScreenHalfHeight = towerHeight * 0.5f * Mathf.Cos(viewAngles.x * Mathf.Deg2Rad);
            float zoomedSize = Mathf.Max(NormalSize(), onScreenHalfHeight + settings.gameOverPadding);
            MoveTo(towerHeight * 0.5f, zoomedSize, settings.gameOverZoomTime);
        }

        void MoveTo(float newFocusY, float newSize, float time)
        {
            targetFocusY = newFocusY;
            targetSize = newSize;
            smoothTime = time;
            settled = false;
        }

        void LateUpdate()
        {
            if (settled) return;

            focusY = Mathf.SmoothDamp(focusY, targetFocusY, ref focusVelocity, smoothTime);
            size = Mathf.SmoothDamp(size, targetSize, ref sizeVelocity, smoothTime);

            if (Mathf.Abs(focusY - targetFocusY) < 0.001f && Mathf.Abs(size - targetSize) < 0.001f)
            {
                focusY = targetFocusY;
                size = targetSize;
                focusVelocity = sizeVelocity = 0f;
                settled = true;
            }
            Apply();
        }

        void Apply()
        {
            Vector3 focus = new Vector3(0f, focusY, 0f);
            transform.position = focus - transform.forward * distance;
            cam.orthographicSize = size;
        }

        /// <summary>Orthographic size that shows cameraHalfWidth metres either side, whatever the screen shape.</summary>
        float NormalSize()
        {
            float aspect = Mathf.Max(cam.aspect, 0.01f);
            return Mathf.Max(settings.cameraHalfWidth / aspect, settings.cameraMinSize);
        }
    }
}