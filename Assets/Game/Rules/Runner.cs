namespace WobbleRun.Rules
{
    public enum RunnerMode { Top, Under, Stuck, Fly }

    /// <summary>Things that happened during one step. Used for sound, buzz, pictures and score.</summary>
    [System.Flags]
    public enum RunnerEvents
    {
        None = 0,
        Stomp = 1 << 0,
        StartSink = 1 << 1,
        Stuck = 1 << 2,
        Unstuck = 1 << 3,
        PopOut = 1 << 4,
        Surfaced = 1 << 5,
        TouchedBottom = 1 << 6,
        AirOut = 1 << 7,
        StartRise = 1 << 8,
        BackFromBottom = 1 << 9,
        LowAirSurface = 1 << 10,
        Bounce = 1 << 11,
        Flap = 1 << 12,
        Land = 1 << 13,
    }

    /// <summary>Movement numbers for one step: base tuning with custard zone and character applied.</summary>
    public struct MoveParams
    {
        public float topY, deepY, surfaceY;
        public float sinkSpeed, riseSpeed;
        public float stompTime, stuckTime, tapLimit, surfaceTapZone, hopTime;
        public float airMax, lowAirBonus;
        public float bounceSpeed, flapSpeed, skyGravity, skyCeiling;
        public int flapsMax;

        public static MoveParams From(TuningData t, CharacterStats c, Zone zone)
        {
            var p = new MoveParams
            {
                topY = t.topY, deepY = t.deepY, surfaceY = t.surfaceY,
                stompTime = t.stompTime,
                stuckTime = c.stuckTime > 0f ? c.stuckTime : t.stuckTime,
                tapLimit = t.tapLimit, surfaceTapZone = t.surfaceTapZone, hopTime = t.hopTime,
                lowAirBonus = t.lowAirBonus,
                bounceSpeed = t.bounceSpeed, flapSpeed = t.flapSpeed, skyGravity = t.skyGravity,
                skyCeiling = t.skyCeiling, flapsMax = t.flapsMax,
            };
            float sink = t.BaseSinkSpeed * c.sinkMul;
            float rise = t.BaseRiseSpeed * c.riseMul;
            float air = c.air > 0f ? c.air : t.air;
            if (zone == Zone.Hot) sink *= t.hotSink;
            if (zone == Zone.Cold)
            {
                sink *= t.coldSink;
                rise *= t.coldRise;
                air *= t.coldAir / t.air;
            }
            p.sinkSpeed = sink;
            p.riseSpeed = rise;
            p.airMax = air;
            return p;
        }
    }

    /// <summary>
    /// The chicken's up and down movement, air and "stuck" state.
    /// Pure data: copy it to take a snapshot. Step it 60 times a second.
    /// </summary>
    public struct Runner
    {
        const float Eps = 1e-4f;
        public RunnerMode mode;
        public float y;
        public float stompT;     // time left on the current stomp
        public float hopT;       // time left on the pop-out hop
        public float stuckT;
        public float touchT;     // how long the current press has lasted
        public bool pressActive; // a press that can still become a tap or a hold
        public bool fingerDown;
        public bool rising;
        public float air;
        public bool wentToBottom;
        public float lowestAir;  // smallest air during this dive
        public float vy;         // flying only: speed up (m/s)
        public int flapsLeft;    // flying only

        public static Runner Start(in MoveParams p)
        {
            return new Runner
            {
                mode = RunnerMode.Top,
                y = p.topY,
                stompT = p.stompTime,
                air = p.airMax,
                lowestAir = p.airMax,
            };
        }

        public bool IsUnder(in MoveParams p) => y < p.surfaceY;

        public RunnerEvents Step(bool down, float dt, in MoveParams p)
        {
            var ev = RunnerEvents.None;
            bool pressEdge = down && !fingerDown;
            bool releaseEdge = !down && fingerDown;
            fingerDown = down;
            rising = false;

            switch (mode)
            {
                case RunnerMode.Top:
                    if (pressEdge)
                    {
                        stompT = p.stompTime;
                        hopT = 0f;
                        ev |= RunnerEvents.Stomp;
                        break;
                    }
                    if (hopT > 0f)
                    {
                        hopT -= dt;
                        if (hopT <= 0f) { hopT = 0f; BeginSink(ref ev); }
                        break;
                    }
                    stompT -= dt;
                    if (stompT <= 0f) { stompT = 0f; BeginSink(ref ev); }
                    break;

                case RunnerMode.Under:
                    if (pressEdge)
                    {
                        // Near the surface a touch is a stomp, at once.
                        if (y >= p.topY - p.surfaceTapZone)
                        {
                            mode = RunnerMode.Top;
                            y = p.topY;
                            stompT = p.stompTime;
                            pressActive = false;
                            ev |= RunnerEvents.Stomp;
                            break;
                        }
                        pressActive = true;
                        touchT = 0f;
                    }
                    if (pressActive && down)
                    {
                        float before = touchT;
                        touchT += dt;
                        if (before < p.tapLimit - Eps && touchT >= p.tapLimit - Eps) ev |= RunnerEvents.StartRise;
                    }
                    if (pressActive && releaseEdge)
                    {
                        pressActive = false;
                        if (touchT < p.tapLimit - Eps)
                        {
                            mode = RunnerMode.Stuck;
                            stuckT = p.stuckTime;
                            ev |= RunnerEvents.Stuck;
                            break;
                        }
                    }
                    if (pressActive && down && touchT >= p.tapLimit - Eps)
                    {
                        rising = true;
                        y += p.riseSpeed * dt;
                        if (y >= p.topY)
                        {
                            y = p.topY;
                            mode = RunnerMode.Top;
                            hopT = p.hopTime;
                            stompT = 0f;
                            pressActive = false;
                            ev |= RunnerEvents.PopOut;
                        }
                    }
                    else
                    {
                        y -= p.sinkSpeed * dt;
                        if (y <= p.deepY)
                        {
                            y = p.deepY;
                            if (!wentToBottom) { wentToBottom = true; ev |= RunnerEvents.TouchedBottom; }
                        }
                    }
                    break;

                case RunnerMode.Fly:
                    // In the sky a new touch flaps her wings. Holding does nothing more.
                    if (pressEdge && flapsLeft > 0)
                    {
                        flapsLeft--;
                        vy = p.flapSpeed;
                        ev |= RunnerEvents.Flap;
                    }
                    vy -= p.skyGravity * dt;
                    y += vy * dt;
                    if (y > p.skyCeiling) { y = p.skyCeiling; if (vy > 0f) vy = 0f; }
                    if (y <= p.topY && vy < 0f)
                    {
                        // Landing hardens the custard like a stomp.
                        y = p.topY;
                        vy = 0f;
                        mode = RunnerMode.Top;
                        stompT = p.stompTime;
                        hopT = 0f;
                        pressActive = false;
                        ev |= RunnerEvents.Land | RunnerEvents.Stomp;
                    }
                    break;

                case RunnerMode.Stuck:
                    // Touches are ignored while stuck, and do not carry over.
                    pressActive = false;
                    stuckT -= dt;
                    if (stuckT <= 0f)
                    {
                        stuckT = 0f;
                        mode = RunnerMode.Under;
                        ev |= RunnerEvents.Unstuck;
                    }
                    break;
            }

            // Air
            if (y < p.surfaceY)
            {
                air -= dt;
                if (air < lowestAir) lowestAir = air;
                if (air <= 0f) { air = 0f; ev |= RunnerEvents.AirOut; }
            }
            else
            {
                if (air < p.airMax)
                {
                    ev |= RunnerEvents.Surfaced;
                    if (wentToBottom) ev |= RunnerEvents.BackFromBottom;
                    if (lowestAir < p.lowAirBonus) ev |= RunnerEvents.LowAirSurface;
                }
                air = p.airMax;
                lowestAir = p.airMax;
                wentToBottom = false;
            }
            return ev;
        }

        /// <summary>The jelly throws her up. Only works while she is on top.</summary>
        public bool Bounce(in MoveParams p)
        {
            if (mode != RunnerMode.Top) return false;
            mode = RunnerMode.Fly;
            vy = p.bounceSpeed;
            flapsLeft = p.flapsMax;
            hopT = 0f;
            stompT = 0f;
            pressActive = false;
            return true;
        }

        void BeginSink(ref RunnerEvents ev)
        {
            mode = RunnerMode.Under;
            // A finger that is still down from before does not count as a new press.
            pressActive = false;
            ev |= RunnerEvents.StartSink;
        }
    }
}
