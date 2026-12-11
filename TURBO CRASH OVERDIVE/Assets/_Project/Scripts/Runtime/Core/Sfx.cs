using System.Collections.Generic;
using UnityEngine;

namespace TurboCrash
{
    public enum SfxId { Laser, EnemyLaser, Explosion, Hit, Pickup, PowerUp, Dash, Boost, Missile, Shield, Victory }

    /// <summary>
    /// Efectos de sonido sintetizados por código (sin archivos de audio), para tener
    /// respuesta sonora inmediata en el prototipo. Pool de AudioSources 2D.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        static Sfx _instance;
        const int Rate = 44100;
        readonly Dictionary<SfxId, AudioClip> _clips = new Dictionary<SfxId, AudioClip>();
        readonly List<AudioSource> _pool = new List<AudioSource>();
        int _next;
        [Range(0f, 1f)] public float masterVolume = 0.5f;

        public static void Play(SfxId id, float volume = 1f, float pitch = 1f)
        {
            if (_instance == null)
            {
                var go = new GameObject("[Sfx]");
                _instance = go.AddComponent<Sfx>();
            }
            _instance.PlayInternal(id, volume, pitch);
        }

        void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            for (int i = 0; i < 16; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _pool.Add(src);
            }
            Build();
        }

        void OnDestroy() { if (_instance == this) _instance = null; }

        void PlayInternal(SfxId id, float volume, float pitch)
        {
            if (!_clips.TryGetValue(id, out var clip) || _pool.Count == 0) return;
            var src = _pool[_next];
            _next = (_next + 1) % _pool.Count;
            src.pitch = pitch * Random.Range(0.96f, 1.04f);
            src.PlayOneShot(clip, volume * masterVolume);
        }

        void Build()
        {
            _clips[SfxId.Laser] = Sweep("laser", 0.09f, 1800f, 500f, Wave.Square, 0.25f);
            _clips[SfxId.EnemyLaser] = Sweep("enemyLaser", 0.14f, 700f, 250f, Wave.Saw, 0.25f);
            _clips[SfxId.Explosion] = Noise("explosion", 0.7f, 0.9f, 4f);
            _clips[SfxId.Hit] = Noise("hit", 0.25f, 0.8f, 10f);
            _clips[SfxId.Pickup] = Arp("pickup", new[] { 880f, 1320f, 1760f }, 0.05f);
            _clips[SfxId.PowerUp] = Arp("powerup", new[] { 523f, 659f, 784f, 1046f, 1318f }, 0.06f);
            _clips[SfxId.Dash] = Sweep("dash", 0.22f, 300f, 1400f, Wave.Noisy, 0.3f);
            _clips[SfxId.Boost] = Sweep("boost", 0.45f, 120f, 600f, Wave.Saw, 0.25f);
            _clips[SfxId.Missile] = Sweep("missile", 0.35f, 400f, 900f, Wave.Noisy, 0.2f);
            _clips[SfxId.Shield] = Sweep("shield", 0.3f, 1200f, 600f, Wave.Sine, 0.35f);
            _clips[SfxId.Victory] = Arp("victory", new[] { 523f, 659f, 784f, 1046f, 784f, 1046f, 1318f }, 0.11f);
        }

        enum Wave { Sine, Square, Saw, Noisy }

        static float Osc(Wave w, float phase)
        {
            float p = phase - Mathf.Floor(phase);
            switch (w)
            {
                case Wave.Square: return p < 0.5f ? 1f : -1f;
                case Wave.Saw: return p * 2f - 1f;
                case Wave.Noisy: return Mathf.Sin(p * Mathf.PI * 2f) * 0.6f + (Random.value * 2f - 1f) * 0.4f;
                default: return Mathf.Sin(p * Mathf.PI * 2f);
            }
        }

        static AudioClip Sweep(string name, float dur, float f0, float f1, Wave w, float vol)
        {
            int n = Mathf.CeilToInt(dur * Rate);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float f = Mathf.Lerp(f0, f1, t);
                phase += f / Rate;
                float env = Mathf.Min(1f, t * 40f) * (1f - t) * (1f - t);
                data[i] = Osc(w, phase) * env * vol;
            }
            return Make(name, data);
        }

        static AudioClip Noise(string name, float dur, float vol, float decay)
        {
            int n = Mathf.CeilToInt(dur * Rate);
            var data = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                lp = Mathf.Lerp(lp, Random.value * 2f - 1f, 0.15f + 0.5f * (1f - t));
                data[i] = lp * Mathf.Exp(-t * decay) * vol;
            }
            return Make(name, data);
        }

        static AudioClip Arp(string name, float[] notes, float noteDur)
        {
            int per = Mathf.CeilToInt(noteDur * Rate);
            var data = new float[per * notes.Length];
            for (int k = 0; k < notes.Length; k++)
            {
                float phase = 0f;
                for (int i = 0; i < per; i++)
                {
                    float t = i / (float)per;
                    phase += notes[k] / Rate;
                    data[k * per + i] = Osc(Wave.Square, phase) * 0.18f * (1f - t);
                }
            }
            return Make(name, data);
        }

        static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
