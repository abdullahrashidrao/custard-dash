using UnityEngine;
using WobbleRun.Rules;

namespace WobbleRun
{
    /// <summary>The one place for every number that affects feel. Edit it in the Inspector or with the in-game sliders.</summary>
    [CreateAssetMenu(menuName = "Custard Dash/Tuning", fileName = "Tuning")]
    public class Tuning : ScriptableObject
    {
        public TuningData rules = new TuningData();

        [Header("Look and feel (not rules)")]
        public float cameraSize = 4.6f;
        public float cameraCenterY = -0.15f;
        public float chickenScreenX = 0.33f;
        public float stompKick = 0.08f;
        public float loseFreeze = 0.05f;
        public float funnyTime = 0.6f;
        public float restartLock = 0.15f;
        public float springStiffness = 60f;
        public float springDamping = 4f;
        public float springSpread = 18f;
        public float stompSplash = -2.2f;
        public float countdownStep = 0.6f;
        public float breakAfterMinutes = 30f;
        public float shortBuzzMs = 25f;
        public float longBuzzMs = 180f;
        public float musicUnderCutoff = 900f;
        public float rushMusicPitch = 1.12f;
    }
}
