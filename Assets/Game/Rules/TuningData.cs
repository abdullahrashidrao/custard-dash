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
        // Gummy fish: leaps out of the custard and back in, then hides for a moment
        public float fishRadius = 0.55f;
        public float fishHigh = 1.9f;      // her centre height at the top of the leap
        public float fishLow = -3.1f;      // where the leap starts and ends
        public float fishJump = 1.3f;      // seconds in the air (and the custard)
        public float fishRest = 1.3f;      // seconds hidden under the bowl between leaps
        public float fishFrom = 200f;
        public float ladleFrom = 100f;     // ladles and raisins come from here
        public float whiskFrom = 300f;
        public float fishDuck = 1.4f;      // the robot ducks this far under the surface while the fish leaps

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

        // Golden Rush: cherries and near misses fill the gold bar; when it is full she smashes through everything
        public int rushNeed = 40;
        public int rushPerCherry = 1;
        public int rushPerNearMiss = 3;
        public int rushPerGolden = 10;
        public float rushTime = 5f;
        public float rushGrace = 0.75f;    // after the rush, nothing can hit her for this long
        public int pointsSmash = 20;

        // Cherry Wave: a stretch with no obstacles and a wave of cherries to dive for
        public float waveFirst = 150f;
        public float waveEvery = 250f;
        public float waveLead = 1.2f;      // seconds of plain custard before the first dip
        public int waveDips = 3;
        public float waveDepth = -1.8f;    // her centre at the bottom of a dip
        public float waveDeepDepth = -2.8f; // the middle dip goes deeper, down to the golden cherry
        public float waveCherryStep = 2f;  // metres between cherries in the wave
        public float waveWarn = 12f;       // the banner shows this many metres before the wave
        public int pointsGolden = 50;
        public int goldenCherries = 10;    // a golden cherry counts as this many cherries

        // Sticker book
        public int stickerReward = 20;     // cherries for each new sticker

        // Jelly Bounce: a jelly on the custard throws her into the sky, where a tap flaps her wings
        public float jellyFirst = 70f;
        public float jellyEvery = 250f;
        public float jellyLead = 1.2f;     // seconds of plain custard before the jelly
        public float jellyWidth = 2.2f;
        public float bounceSpeed = 8f;     // m/s up when she lands on the jelly
        public float flapSpeed = 6.5f;     // m/s up after a flap
        public float skyGravity = 20f;     // m/s/s down while she flies
        public float skyCeiling = 3.1f;    // her centre never goes above this
        public int flapsMax = 3;
        public float jellyAfter = 0.5f;    // seconds of plain custard after the latest she can land
        public float skyCherryStep = 1.6f;
        public int pointsBounce = 15;

        // Air bubbles: deep in the gaps between obstacles; touching one gives air back
        public float bubbleFrom = 40f;
        public float bubbleChance = 0.6f;
        public float bubbleMinGap = 9f;    // metres of plain custard needed between two obstacles
        public float bubbleY = -2.3f;
        public float bubbleAir = 1.5f;     // seconds of air given back
        public int pointsBubble = 15;
        public int rushPerBubble = 2;

        // C-U-S-T-A-R-D: letter badges on the safe path. Each one gives the next letter of the word.
        public float letterFrom = 40f;
        public int letterEvery = 2;        // obstacles between two letters (each jelly also has one, at the top of its arc)
        public float letterBefore = 4.5f;  // metres in front of the obstacle's danger edge, on the robot's path
        public int pointsLetter = 10;
        public int pointsWord = 200;
        public int wordCherries = 25;      // spelling the whole word gives this many cherries and starts the Golden Rush

        /// <summary>
        /// The longest she can stay in the sky after the jelly: the first arc, then each flap at the ceiling.
        /// The course leaves at least this much plain custard after a jelly.
        /// </summary>
        public float MaxFlightTime
        {
            get
            {
                float g = skyGravity;
                float first = 2f * bounceSpeed / g;
                float h = skyCeiling - topY;
                float perFlap = (flapSpeed + (float)System.Math.Sqrt(flapSpeed * flapSpeed + 2f * g * h)) / g;
                return first + flapsMax * perFlap;
            }
        }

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
