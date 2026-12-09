namespace GangFight
{
    // True in the web build. The browser draws with WebGL 2 on one thread, so there only the sun casts shadows, and they
    // are hard ones: soft shadows and shadowed spotlights cost the coliseo two thirds of its frame rate.
    internal static class Browser
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        public const bool Running = true;
#else
        public const bool Running = false;
#endif

        public static UnityEngine.LightShadows Shadows(bool wanted, bool sun = false) =>
            !wanted || Running && !sun ? UnityEngine.LightShadows.None : Running ? UnityEngine.LightShadows.Hard : UnityEngine.LightShadows.Soft;
    }
}
