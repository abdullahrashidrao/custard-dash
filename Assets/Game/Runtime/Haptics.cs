using UnityEngine;

namespace WobbleRun
{
    /// <summary>Short and long buzz. Uses the phone's vibrator; does nothing in the Editor or on the web.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // filled again in GameRoot.Awake
    public static class Haptics
    {
        public static bool enabled = true;
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator;
        static bool tried;
        static void Init()
        {
            if (tried) return;
            tried = true;
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
            catch { vibrator = null; }
        }
#endif
        public static void Buzz(float ms)
        {
            if (!enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            Init();
            if (vibrator != null) { try { vibrator.Call("vibrate", (long)ms); } catch { } }
#elif UNITY_IOS && !UNITY_EDITOR
            if (ms > 100f) Handheld.Vibrate();
#endif
        }
    }
}
