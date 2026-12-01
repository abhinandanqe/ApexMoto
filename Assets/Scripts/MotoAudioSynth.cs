using UnityEngine;

namespace ApexMoto
{
    public class MotoAudioSynth : MonoBehaviour
    {
        public static MotoAudioSynth Instance { get; private set; }

        private AudioSource _engineSrc;
        private AudioSource _sfxSrc;
        private AudioClip _coinClip;
        private AudioClip _crashClip;
        private AudioClip _missionClip;
        private AudioClip _gunClip;
        private AudioClip _rpgClip;
        private AudioClip _beepClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _engineSrc = gameObject.AddComponent<AudioSource>();
            _engineSrc.loop = true;
            _engineSrc.playOnAwake = false;
            _engineSrc.volume = 0.35f;
            _engineSrc.clip = BuildEngineLoop();

            _sfxSrc = gameObject.AddComponent<AudioSource>();
            _sfxSrc.playOnAwake = false;

            _coinClip = BuildChime(880f, 1320f, 0.14f);
            _missionClip = BuildChime(587f, 1174f, 0.30f);
            _crashClip = BuildCrash(0.35f, 85f);
            _gunClip = BuildCrash(0.14f, 210f);
            _rpgClip = BuildCrash(0.65f, 55f);
            _beepClip = BuildChime(950f, 950f, 0.05f);
        }

        public void UpdateEngine(float speedKmh, float throttle, bool isActive)
        {
            if (_engineSrc == null) return;
            if (!isActive)
            {
                if (_engineSrc.isPlaying) _engineSrc.Pause();
                return;
            }
            if (!_engineSrc.isPlaying) _engineSrc.Play();

            float speedNorm = Mathf.Clamp01(speedKmh / 220f);
            float gearCycle = (speedNorm * 5.2f) % 1f;
            float rpmNorm = Mathf.Clamp01(0.18f + speedNorm * 0.55f + gearCycle * 0.25f + Mathf.Abs(throttle) * 0.18f);
            _engineSrc.pitch = Mathf.Lerp(0.68f, 2.35f, rpmNorm);
            _engineSrc.volume = Mathf.Lerp(0.18f, 0.48f, rpmNorm);
        }

        public void PlayCoin() => PlayOne(_coinClip, 0.55f);
        public void PlayCrash(float intensity) => PlayOne(_crashClip, Mathf.Clamp(intensity, 0.25f, 0.85f));
        public void PlayMissionSuccess() => PlayOne(_missionClip, 0.65f);
        public void PlayGunshot() => PlayOne(_gunClip, 0.55f);
        public void PlayExplosion() => PlayOne(_rpgClip, 0.85f);
        public void PlayBeep() => PlayOne(_beepClip, 0.35f);

        private void PlayOne(AudioClip c, float v)
        {
            if (_sfxSrc != null && c != null) _sfxSrc.PlayOneShot(c, v);
        }

        private AudioClip BuildEngineLoop()
        {
            int sr = 22050;
            float[] data = new float[sr];
            for (int i = 0; i < sr; i++)
            {
                float t = i / (float)sr;
                float s = Mathf.Sin(2f * Mathf.PI * 58f * t) + 0.55f * Mathf.Sin(2f * Mathf.PI * 116f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * 174f * t);
                data[i] = Mathf.Clamp(s * 0.36f * (0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 14f * t)), -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("EngineLoop", sr, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildChime(float f0, float f1, float dur)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float t = i / (float)sr;
                float f = u < 0.45f ? f0 : f1;
                d[i] = Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Sin(u * Mathf.PI) * 0.65f;
            }
            AudioClip clip = AudioClip.Create("Chime", n, 1, sr, false);
            clip.SetData(d, 0);
            return clip;
        }

        private AudioClip BuildCrash(float dur, float punchFreq)
        {
            int sr = 22050;
            int n = Mathf.CeilToInt(sr * dur);
            float[] d = new float[n];
            System.Random rng = new System.Random((int)(punchFreq * 13));
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-10f * t);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float thump = Mathf.Sin(2f * Mathf.PI * punchFreq * Mathf.Exp(-10f * t) * t);
                d[i] = Mathf.Clamp((noise * 0.65f + thump * 0.6f) * env, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create("Impact", n, 1, sr, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}