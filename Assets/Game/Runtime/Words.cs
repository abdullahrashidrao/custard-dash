namespace WobbleRun
{
    /// <summary>Every word the player sees, in one place, so other languages can be added later.</summary>
    public static class Words
    {
        public const string Title = "Wobble Run";
        public const string Play = "PLAY";
        public const string Daily = "Daily Bowl";
        public const string Characters = "Characters";
        public const string Settings = "Settings";
        public const string TapToRun = "Tap to run";
        public const string Best = "Best {0} m";
        public const string Metres = "{0} m";
        public const string ScoreLine = "Score {0}";
        public const string NewBest = "New best!";
        public const string LostAir = "Out of air!";
        public const string LostHit = "Bonk!";
        public const string LostSpoon = "Scooped!";
        public const string Resume = "Resume";
        public const string Home = "Home";
        public const string Share = "Share";
        public const string Back = "Back";
        public const string Music = "Music";
        public const string Sounds = "Sounds";
        public const string Buzz = "Buzz";
        public const string LessMotion = "Less motion";
        public const string On = "On";
        public const string Off = "Off";
        public const string About = "About";
        public const string Hot = "HOT!";
        public const string Cold = "COLD!";
        public const string Choose = "Choose";
        public const string Chosen = "Chosen";
        public const string Unlock = "Unlock  {0}";
        public const string NeedMore = "Need {0}";
        public const string DailyOnlyChicken = "Daily Bowl: always the chicken";
        public const string GrownUp = "Grown-ups only";
        public const string HoldDots = "Hold both dots for 3 seconds";
        public const string Question = "{0} x {1} = ?";
        public const string Break = "Time for a little break?";
        public const string BreakBody = "You have played for a while. Stretch your legs!";
        public const string Ok = "OK";
        public const string Copied = "Copied!";
        public const string ShareText = "I scored {0} in today's Wobble Run Daily Bowl ({1})!";
        public const string TesterStats = "Runs today {0}   Longest run {1} m";
        public const string RunCherries = "{0} cherries";
        public const string Missions = "Missions";
        public const string MissionsHint = "All in one run. Each one gives cherries!";
        public const string MissionDone = "Mission done! +{0}";
        public const string MissionReward = "+{0}";
        public const string MissionOnePower = "Pick up a power-up";
        public const string MissionsFinished = "Missions done: {0}";
        public const string Combo = "Combo x{0}!";
        public const string Saved = "Saved!";
        public const string BestFlag = "BEST";
        public const string PassedBest = "Farther than ever!";
        public static readonly string[] PowerNames = { "Shield!", "Air bottle!", "Magnet!" };
        public static readonly string[] FlavourNames = { "Custard!", "Chocolate pudding!", "Strawberry jelly!" };
        public static readonly string[] MissionLines =
        {
            "Run {0} m",
            "Grab {0} cherries",
            "Get {0} near misses",
            "Pick up {0} power-ups",
            "Touch the bottom {0} times",
            "Score {0}",
            "Make a x{0} combo",
        };
        public const string Level = "Chef level {0}";
        public const string LevelUp = "Level up! +{0} cherries";
        public const string ToBest = "Only {0} m to your best run!";
        public const string MissionNext = "Mission: {0}  ({1}/{2})";
        public const string Tuning = "Tuning";
        public const string CopyValues = "Copy values";
        public const string HitAreas = "Hit areas";
        public const string Close = "Close";
        public const string AboutText =
            "Wobble Run\n\nMade with Unity.\n\nPrivacy: this game collects nothing. " +
            "No accounts, no ads tracking, no data leaves your phone. Your scores and settings are saved only on this phone.";

        public static readonly string[] CharacterNames = { "Chicken", "Duck", "Grandma", "Sumo", "Astronaut" };
        public static readonly string[] CharacterLines =
        {
            "Just a chicken in boots.",
            "4 seconds of air. Sinks slower.",
            "Swims up faster. Stuck a bit longer.",
            "Sinks faster. Smashes cracked biscuits!",
            "5 seconds of air. Sinks very slowly.",
        };
    }
}
