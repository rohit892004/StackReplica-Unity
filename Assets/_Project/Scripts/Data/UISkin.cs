using UnityEngine;

namespace StackReplica
{
    /// <summary>
    /// Sprite references for UI buttons so SceneBuilder and UIController
    /// preserve the chosen icon skin across scene rebuilds.
    /// </summary>
    [CreateAssetMenu(fileName = "UISkin", menuName = "Stack Replica/UI Skin")]
    public class UISkin : ScriptableObject
    {
        [Header("Sound")]
        public Sprite soundOn;
        public Sprite soundOff;

        [Header("Navigation & Actions")]
        public Sprite pause;
        public Sprite resume;
        public Sprite menu;
        public Sprite home;
        public Sprite restart;
        public Sprite play;
        public Sprite watchAd;
    }
}
