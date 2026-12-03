using UnityEngine;

namespace StackReplica
{
    /// <summary>
    /// Colour rules: each block shifts the hue by a small step, starting from a
    /// random hue each run. Pure functions, so anything can ask "what colour is block N?".
    /// </summary>
    public static class StackColors
    {
        public static Color Block(StackSettings s, float startHue, int index)
        {
            float hue = Mathf.Repeat(startHue + index * s.hueStepPerBlock, 1f);
            return Color.HSVToRGB(hue, s.blockSaturation, s.blockValue);
        }

        public static Color Background(StackSettings s, float startHue, int index)
        {
            float hue = Mathf.Repeat(startHue + index * s.hueStepPerBlock + s.backgroundHueOffset, 1f);
            return Color.HSVToRGB(hue, s.backgroundSaturation, s.backgroundValue);
        }
    }
}
