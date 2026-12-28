using System;

namespace WobbleRun.Rules
{
    /// <summary>
    /// Every number that affects how the game feels. Values come from Docs/GAME_DESIGN.md.
    /// The Unity side keeps one of these inside the Tuning ScriptableObject.
    /// </summary>
    [Serializable]
    public class TuningData
    {
        // Measures
        public float surfaceY = 0f;
        public float bowlBottomY = -4f;
        public float topY = 0.9f;
        public float deepY = -3.2f;
        public float hitRadius = 0.6f;

        // Movement
        public float startSpeed = 7f;
        public float maxSpeed = 12f;
        public float maxSpeedAt = 1000f;
        public float stompTime = 0.6f;
        public float sinkTime = 1.2f;   // top to bottom
        public float riseTime = 1.5f;   // bottom to top
        public float stuckTime = 0.7f;
        public float tapLimit = 0.15f;
        public float surfaceTapZone = 0.3f;
        public float hopTime = 0.35f;

        // Air
        public float air = 3f;
        public float coldAir = 4.5f;
        public float lowAirWarning = 1f;

        // Spoon
        public float spoonStart = 8f;
        public float spoonStep = 2.5f;
        public float spoonRecoverDelay = 5f;
        public float spoonRecoverStep = 1f;

        // Obstacles
        public float hitKindness = 0.05f;
        public float biscuitWidth = 1.6f;
        public float biscuitBottom = -1.6f;
        public float strawberryRadius = 0.9f;
        public float strawberryY = -1.2f;
        public float ladleWidth = 2.0f;
        public float ladleBottom = 0.3f;
        public float raisinWidth = 3.0f;
        public float raisinTop = -2.9f;
        public float whiskRadius = 0.5f;
        public float whiskHigh = 1f;
        public float whiskLow = -3f;
        public float whiskPeriod = 4f;

        // Course
        public float firstObstacleAt = 30f;
        public float gapStart = 2.4f;
        public float gapEnd = 1.8f;
        public float gapEndAt = 600f;
        public float gapBothUnder = 3.4f;
        public float gapWhisk = 2.2f;
        public float hotSink = 1.4f;
        public float coldSink = 0.7f;
        public float coldRise = 0.7f;
        public float coldGap = 0.7f;
        public float zoneSwapEvery = 40f;
        public float zoneWarnAhead = 15f;
        public float thinBiscuitChance = 0.25f;

        // Robot safety margins
        public float robotSpace = 0.1f;
        public float robotTime = 0.1f;

        // Score
        public int pointsCherry = 5;
        public int pointsNearMiss = 10;
        public float nearMissDistance = 0.4f;
        public int pointsBottom = 25;
        public int pointsLowAir = 50;
        public float lowAirBonus = 0.5f;
        public int comboMax = 5;           // near misses in a row: x2, x3 ... up to this
        public float pickReach = 0.35f;    // added to her hit radius when picking up cherries and power-ups

        // Power-ups
        public float powerFrom = 60f;      // no power-ups before this distance
        public int powerEveryMin = 6;      // obstacles between two power-ups
        public int powerEveryMax = 10;
        public float powerBefore = 1.75f;  // metres in front of the obstacle's danger edge, on the robot's path
        public float shieldGrace = 0.5f;   // after the shield pops, nothing can hit her for this long
        public float airBottleTime = 4f;   // air stays full
        public float magnetTime = 6f;
        public float magnetReach = 3.5f;

        // Chef level: score fills it, each new level gives cherries
        public int levelXpBase = 400;
        public int levelXpStep = 200;
        public int levelReward = 30;
        public int levelRewardStep = 5;
        public int levelRewardMax = 80;

        // Bowls: the custard changes flavour every this many metres
        public float flavourEvery = 1000f;

        public TuningData Clone() => (TuningData)MemberwiseClone();

        public float SpeedAt(float distance)
        {
            float k = distance / maxSpeedAt;
            if (k < 0f) k = 0f;
            if (k > 1f) k = 1f;
            return startSpeed + (maxSpeed - startSpeed) * k;
        }

        public float Depth => topY - deepY;
        public float BaseSinkSpeed => Depth / sinkTime;
        public float BaseRiseSpeed => Depth / riseTime;
    }
}
