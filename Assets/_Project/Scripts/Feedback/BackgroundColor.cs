using System.Collections;
using UnityEngine;

namespace StackReplica
{
    /// <summary>Blends the camera background towards the colour of the current height.</summary>
    [RequireComponent(typeof(Camera))]
    public class BackgroundColor : MonoBehaviour
    {
        [SerializeField] StackSettings settings;
        [SerializeField] GameManager game;
        [SerializeField] LevelSystem levels;

        Camera cam;
        Coroutine blend;

        void Awake()
        {
            if (settings == null || game == null || levels == null)
            {
                Debug.LogError("BackgroundColor: a reference is missing. Run Tools > Stack Replica > Build Game Scene again.", this);
                enabled = false;
                return;
            }
            cam = GetComponent<Camera>();
        }

        void OnEnable()
        {
            if (game != null)
            {
                game.RunReset += HandleRunReset;
                game.BlockPlaced += HandleBlockPlaced;
            }
            if (levels != null) levels.LevelChanged += HandleLevelChanged;
        }

        void OnDisable()
        {
            if (game != null)
            {
                game.RunReset -= HandleRunReset;
                game.BlockPlaced -= HandleBlockPlaced;
            }
            if (levels != null) levels.LevelChanged -= HandleLevelChanged;
        }

        void HandleRunReset()
        {
            BlendTo(StackColors.Background(settings, game.Stack.StartHue, 0));
        }

        void HandleBlockPlaced(PlacementResult result)
        {
            if (result.Missed) return;
            BlendTo(StackColors.Background(settings, game.Stack.StartHue, game.Stack.Height));
        }

        void HandleLevelChanged(int level)
        {
            if (level <= 1 || game.State != GameState.Playing) return;
            BlendTo(StackColors.Background(settings, game.Stack.StartHue, game.Stack.Height));
        }

        void BlendTo(Color target)
        {
            if (blend != null) StopCoroutine(blend);
            blend = StartCoroutine(Blend(target));
        }

        IEnumerator Blend(Color target)
        {
            Color from = cam.backgroundColor;
            float duration = Mathf.Max(settings.colourBlendTime, 0.01f);
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                cam.backgroundColor = Color.Lerp(from, target, t / duration);
                yield return null;
            }
            cam.backgroundColor = target;
            blend = null;
        }
    }
}
