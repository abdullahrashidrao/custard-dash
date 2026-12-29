using UnityEngine;

namespace WobbleRun
{
    public enum Snd { Stomp, Gulp, Crack, Pop, Cherry, Heart, Bonk, Splash, Bonus, Click, Scoop, Crumble, Power, Mission, ShieldPop, Rush, Boing, Flap }

    /// <summary>Sounds made in code at start-up, plus a small music loop that goes muffled under the custard.</summary>
    public class Sfx : MonoBehaviour
    {
        const int Rate = 44100;
        AudioClip[] clips;
        AudioSource[] voices;
        int nextVoice;
        AudioSource music, scrape;
        AudioLowPassFilter musicFilter;
        float targetCutoff = 22000f;
        uint noise = 22222;
        public bool soundsOn = true;
        bool musicOn = true;

        public void Init()
        {
            clips = new AudioClip[18];
            clips[(int)Snd.Stomp] = Make("stomp", 0.18f, (t, n) => Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(95f, 45f, t / 0.18f) * t) * Env(t, 0.003f, 0.16f) * 0.9f + n * Env(t, 0.001f, 0.02f) * 0.4f);
            clips[(int)Snd.Gulp] = Make("gulp", 0.22f, (t, n) => Mathf.Sin(2 * Mathf.PI * (330f - 900f * t) * t) * Env(t, 0.01f, 0.2f) * 0.6f);
            clips[(int)Snd.Crack] = Make("crack", 0.16f, (t, n) => n * Env(t, 0.001f, 0.15f) * (0.5f + 0.5f * Mathf.Sign(Mathf.Sin(t * 900f))) * 0.7f);
            clips[(int)Snd.Pop] = Make("pop", 0.1f, (t, n) => Mathf.Sin(2 * Mathf.PI * (500f + 5000f * t) * t) * Env(t, 0.002f, 0.09f) * 0.5f);
            clips[(int)Snd.Cherry] = Make("cherry", 0.18f, (t, n) => Mathf.Sin(2 * Mathf.PI * (t < 0.07f ? 988f : 1319f) * t) * Env(t, 0.002f, 0.17f) * 0.35f);
            clips[(int)Snd.Heart] = Make("heart", 0.4f, (t, n) => (Mathf.Sin(2 * Mathf.PI * 55f * t) * (Env(t, 0.005f, 0.09f) + Env(t - 0.18f, 0.005f, 0.1f))) * 0.9f);
            clips[(int)Snd.Bonk] = Make("bonk", 0.3f, (t, n) => Square(Mathf.Lerp(260f, 120f, t / 0.3f) * t) * Env(t, 0.002f, 0.28f) * 0.35f);
            clips[(int)Snd.Splash] = Make("splash", 0.25f, (t, n) => n * Env(t, 0.01f, 0.24f) * 0.25f * (1f - t * 3f));
            clips[(int)Snd.Bonus] = Make("bonus", 0.3f, (t, n) => Mathf.Sin(2 * Mathf.PI * (t < 0.1f ? 784f : (t < 0.2f ? 988f : 1175f)) * t) * Env(t, 0.002f, 0.29f) * 0.3f);
            clips[(int)Snd.Click] = Make("click", 0.05f, (t, n) => Mathf.Sin(2 * Mathf.PI * 1200f * t) * Env(t, 0.001f, 0.04f) * 0.3f);
            clips[(int)Snd.Scoop] = Make("scoop", 0.5f, (t, n) => (Mathf.Sin(2 * Mathf.PI * (200f + 600f * t) * t) * 0.4f + n * 0.15f) * Env(t, 0.01f, 0.48f));
            clips[(int)Snd.Power] = Make("power", 0.4f, (t, n) => Mathf.Sin(2 * Mathf.PI * (523f * Mathf.Pow(2f, Mathf.Floor(t / 0.08f) * 4f / 12f)) * t) * Env(t, 0.002f, 0.38f) * 0.32f);
            clips[(int)Snd.Mission] = Make("mission", 0.7f, (t, n) => (Mathf.Sin(2 * Mathf.PI * (t < 0.12f ? 659f : (t < 0.24f ? 784f : 1047f)) * t) + 0.4f * Mathf.Sin(2 * Mathf.PI * 523f * t)) * Env(t, 0.003f, 0.68f) * 0.25f);
            clips[(int)Snd.ShieldPop] = Make("shieldpop", 0.3f, (t, n) => (Mathf.Sin(2 * Mathf.PI * (900f - 1800f * t) * t) * 0.5f + n * 0.35f * Env(t, 0.001f, 0.05f)) * Env(t, 0.002f, 0.28f));
            // Golden Rush: a quick rising run of notes with a shimmer on top.
            clips[(int)Snd.Rush] = Make("rush", 0.9f, (t, n) =>
            {
                float step = Mathf.Min(Mathf.Floor(t / 0.07f), 7f);
                float f = 392f * Mathf.Pow(2f, step * 2f / 12f + (step >= 4f ? 0.25f : 0f));
                return (Mathf.Sin(2 * Mathf.PI * f * t) * 0.5f + Mathf.Sin(2 * Mathf.PI * f * 2f * t) * 0.18f + Square(f * 0.5f * t) * 0.08f) * Env(t, 0.003f, 0.88f) * 0.45f;
            });
            // Boing: a springy wobble that slides up.
            clips[(int)Snd.Boing] = Make("boing", 0.45f, (t, n) => Mathf.Sin(2 * Mathf.PI * (180f + 520f * t) * t + 3f * Mathf.Sin(2 * Mathf.PI * 18f * t)) * Env(t, 0.003f, 0.44f) * 0.5f);
            // Flap: a soft whoosh of feathers.
            clips[(int)Snd.Flap] = Make("flap", 0.14f, (t, n) => n * Env(t, 0.01f, 0.13f) * (0.35f + 0.25f * Mathf.Sin(t * 260f)) * 0.8f);
            clips[(int)Snd.Crumble] = Make("crumble", 0.3f, (t, n) => n * Env(t, 0.002f, 0.28f) * (Mathf.Sin(t * 300f) > 0.3f ? 0.6f : 0.15f));

            voices = new AudioSource[8];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }

            var mgo = new GameObject("Music");
            mgo.transform.SetParent(transform, false);
            music = mgo.AddComponent<AudioSource>();
            music.clip = MakeMusic();
            music.loop = true;
            music.volume = 0.35f;
            musicFilter = mgo.AddComponent<AudioLowPassFilter>();
            musicFilter.cutoffFrequency = 22000f;
            music.Play();

            scrape = gameObject.AddComponent<AudioSource>();
            scrape.clip = Make("scrape", 1f, (t, n) => n * 0.3f * (0.6f + 0.4f * Mathf.Sin(t * 40f)), true);
            scrape.loop = true;
            scrape.volume = 0f;
            scrape.Play();
        }

        public void SetMusic(bool on) { musicOn = on; music.mute = !on; }
        public void SetPitch(float pitch) { if (music != null) music.pitch = pitch; }

        /// <summary>Plays a sound at a set pitch (1 = normal), for the cherry chime.</summary>
        public void PlayAt(Snd s, float pitch, float volume = 1f)
        {
            if (!soundsOn || clips == null) return;
            var v = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            v.pitch = pitch;
            v.volume = volume;
            v.clip = clips[(int)s];
            v.Play();
        }

        public void Play(Snd s, float pitchJitter = 0f, float volume = 1f)
        {
            if (!soundsOn || clips == null) return;
            var v = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            v.pitch = 1f + (pitchJitter > 0f ? Random.Range(-pitchJitter, pitchJitter) : 0f);
            v.volume = volume;
            v.clip = clips[(int)s];
            v.Play();
        }

        /// <summary>0 = no spoon, 1 = spoon right behind her.</summary>
        public void SetScrape(float k) { if (scrape != null) scrape.volume = soundsOn ? Mathf.Clamp01(k) * 0.35f : 0f; }

        public void SetUnder(bool under, float cutoff) { targetCutoff = under ? cutoff : 22000f; }

        void Update()
        {
            if (musicFilter == null) return;
            float c = musicFilter.cutoffFrequency;
            musicFilter.cutoffFrequency = Mathf.Exp(Mathf.Lerp(Mathf.Log(c), Mathf.Log(targetCutoff), Time.unscaledDeltaTime * 8f));
        }

        static float Env(float t, float attack, float decay)
        {
            if (t < 0f) return 0f;
            if (t < attack) return t / attack;
            float k = 1f - (t - attack) / decay;
            return k > 0f ? k * k : 0f;
        }

        static float Square(float phase) => Mathf.Repeat(phase, 1f) < 0.5f ? 1f : -1f;

        float Noise()
        {
            noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5;
            return (noise & 0xFFFF) / 32768f - 1f;
        }

        AudioClip Make(string name, float seconds, System.Func<float, float, float> f, bool loopSmooth = false)
        {
            int n = (int)(seconds * Rate);
            var data = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float nz = Noise();
                lp += (nz - lp) * 0.3f;
                data[i] = Mathf.Clamp(f(t, loopSmooth ? lp : nz), -1f, 1f);
            }
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        AudioClip MakeMusic()
        {
            // A cheerful 8-bar loop: bass, chords and a little tune. 120 beats a minute.
            const float beat = 0.5f;
            int bars = 8;
            int n = (int)(bars * 4 * beat * Rate);
            var data = new float[n];
            int[] roots = { 0, 0, 5, 5, 7, 7, 0, 7 };           // C C F F G G C G
            int[] tune = { 12, 14, 16, 19, 17, 16, 14, 12, 9, 12, 14, 16, 14, 12, 11, 7 };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                int b = (int)(t / beat);
                int bar = (b / 4) % bars;
                float inBeat = t - b * beat;
                float root = 130.81f * Mathf.Pow(2f, roots[bar] / 12f);
                float bass = Mathf.Sin(2 * Mathf.PI * root * 0.5f * t) * Env(inBeat, 0.005f, 0.45f) * 0.35f;
                float chord = (Tri(root * 2f * t) + Tri(root * 2f * 1.26f * t) + Tri(root * 2f * 1.5f * t)) * 0.05f
                              * ((b % 2 == 1) ? Env(inBeat, 0.005f, 0.2f) : 0f);
                int step = (int)(t / (beat * 2f)) % tune.Length;
                float inNote = t - (int)(t / (beat * 2f)) * beat * 2f;
                float mel = Tri(261.63f * Mathf.Pow(2f, tune[step] / 12f) * t) * Env(inNote, 0.01f, 0.8f) * 0.12f;
                float hat = (b % 1 == 0 && inBeat > beat * 0.5f) ? Noise() * Env(inBeat - beat * 0.5f, 0.001f, 0.03f) * 0.05f : 0f;
                data[i] = Mathf.Clamp(bass + chord + mel + hat, -1f, 1f);
            }
            var c = AudioClip.Create("music", n, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        static float Tri(float phase)
        {
            float p = Mathf.Repeat(phase, 1f);
            return p < 0.5f ? 4f * p - 1f : 3f - 4f * p;
        }
    }
}
