using System;
using UnityEngine;

namespace YJ
{
    public enum MusicMode { Menu, Explore, Combat, Boss, Win }

    public class AudioSys : MonoBehaviour
    {
        AudioSource music;
        AudioSource sfx;
        AudioClip theme;
        AudioClip cShoot, cHit, cExpl, cReload, cPickup, cEshoot, cUi;

        public void Setup()
        {
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true; music.playOnAwake = false; music.spatialBlend = 0f;
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false; sfx.spatialBlend = 0f;

            theme = Resources.Load<AudioClip>("Audio/theme");
            if (theme != null) { music.clip = theme; }

            cShoot = Synth(0.09f, (t, n) => Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(900, 300, t / n) * t) * Decay(t, n, 30f) + Noise() * 0.15f * Decay(t, n, 40f));
            cEshoot = Synth(0.12f, (t, n) => Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(320, 120, t / n) * t) * Decay(t, n, 18f));
            cHit = Synth(0.05f, (t, n) => (Noise() * 0.6f + Mathf.Sin(2 * Mathf.PI * 1400 * t)) * Decay(t, n, 60f));
            cExpl = Synth(0.5f, (t, n) => Noise() * Decay(t, n, 6f) * 0.9f + Mathf.Sin(2 * Mathf.PI * 70 * t) * Decay(t, n, 8f));
            cReload = Synth(0.18f, (t, n) => (Mathf.Abs(t - 0.02f) < 0.01f || Mathf.Abs(t - 0.12f) < 0.01f ? Noise() : 0f) * 0.8f);
            cPickup = Synth(0.3f, (t, n) => Mathf.Sin(2 * Mathf.PI * (500 + 900 * (t / n)) * t) * Decay(t, n, 6f) * 0.6f);
            cUi = Synth(0.06f, (t, n) => Mathf.Sin(2 * Mathf.PI * 800 * t) * Decay(t, n, 40f) * 0.5f);
        }

        static float Noise() { return UnityEngine.Random.value * 2f - 1f; }
        static float Decay(float t, float n, float k) { return Mathf.Exp(-t * k); }

        AudioClip Synth(float dur, Func<float, float, float> fn)
        {
            int sr = 44100;
            int n = Mathf.Max(1, (int)(dur * sr));
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                data[i] = Mathf.Clamp(fn(t, dur), -1f, 1f);
            }
            var c = AudioClip.Create("sfx", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        public void SetMusic(MusicMode mode)
        {
            if (music == null) return;
            float vol = Game.I.musicVol * Game.I.masterVol;
            switch (mode)
            {
                case MusicMode.Menu: music.volume = vol * 0.9f; music.pitch = 1f; break;
                case MusicMode.Explore: music.volume = vol * 0.55f; music.pitch = 1f; break;
                case MusicMode.Combat: music.volume = vol * 0.8f; music.pitch = 1.04f; break;
                case MusicMode.Boss: music.volume = vol; music.pitch = 1.1f; break;
                case MusicMode.Win: music.volume = vol * 0.85f; music.pitch = 1f; break;
            }
            if (theme != null && !music.isPlaying) music.Play();
        }

        public void RefreshVolume() { if (music != null) music.volume = Mathf.Clamp01(music.volume); }

        void Play(AudioClip c, float vol = 1f, float pitchVar = 0f)
        {
            if (c == null || sfx == null) return;
            sfx.pitch = 1f + UnityEngine.Random.Range(-pitchVar, pitchVar);
            sfx.PlayOneShot(c, vol * Game.I.masterVol);
        }

        public void Shoot() { Play(cShoot, 0.5f, 0.08f); }
        public void EnemyShoot() { Play(cEshoot, 0.4f, 0.1f); }
        public void HitSfx() { Play(cHit, 0.5f); }
        public void Explosion() { Play(cExpl, 0.7f, 0.05f); }
        public void Reload() { Play(cReload, 0.6f); }
        public void Pickup() { Play(cPickup, 0.6f); }
        public void UI() { Play(cUi, 0.5f); }
    }
}
