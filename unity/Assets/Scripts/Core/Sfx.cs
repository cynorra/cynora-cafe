using System.Collections.Generic;
using UnityEngine;

namespace TarlaKafe.Core
{
    public enum Sound { Tap, Plant, Water, Harvest, Cook, Coin, Level }

    /// <summary>Short sound effects synthesised at runtime, so the game needs no audio files.</summary>
    public static class Sfx
    {
        private const int Rate = 22050;
        private static readonly Dictionary<Sound, AudioClip> Clips = new Dictionary<Sound, AudioClip>();
        private static AudioSource _source;

        public static void Play(Sound sound)
        {
            var manager = GameManager.Instance;
            if (manager == null || manager.State == null || !manager.State.SoundOn) return;
            if (_source == null) _source = manager.gameObject.AddComponent<AudioSource>();
            if (!Clips.TryGetValue(sound, out var clip) || clip == null) Clips[sound] = clip = Create(sound);
            _source.PlayOneShot(clip, 0.55f);
        }

        private static AudioClip Create(Sound sound)
        {
            switch (sound)
            {
                case Sound.Tap: return Notes("tap", 0.05f, false, 520f);
                case Sound.Plant: return Sweep("plant", 0.14f, 340f, 180f, 0f);
                case Sound.Water: return Sweep("water", 0.28f, 500f, 900f, 0.35f);
                case Sound.Harvest: return Notes("harvest", 0.07f, false, 523f, 659f, 784f);
                case Sound.Cook: return Notes("cook", 0.09f, false, 392f, 523f);
                case Sound.Coin: return Notes("coin", 0.08f, true, 988f, 1319f);
                default: return Notes("level", 0.12f, true, 523f, 659f, 784f, 1047f);
            }
        }

        private static AudioClip Notes(string name, float each, bool bright, params float[] frequencies)
        {
            int length = (int)(each * Rate);
            var data = new float[length * frequencies.Length + length];
            for (int n = 0; n < frequencies.Length; n++)
            {
                for (int i = 0; i < length * 2 && n * length + i < data.Length; i++)
                {
                    float t = i / (float)Rate;
                    float wave = Mathf.Sin(2f * Mathf.PI * frequencies[n] * t);
                    if (bright) wave = wave * 0.8f + Mathf.Sin(4f * Mathf.PI * frequencies[n] * t) * 0.2f;
                    data[n * length + i] += wave * Envelope(i, length * 2) * 0.45f;
                }
            }
            return Make(name, data);
        }

        private static AudioClip Sweep(string name, float seconds, float from, float to, float wobble)
        {
            var data = new float[(int)(seconds * Rate)];
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float k = i / (float)data.Length;
                float frequency = Mathf.Lerp(from, to, k) * (1f + Mathf.Sin(k * 60f) * wobble);
                phase += 2f * Mathf.PI * frequency / Rate;
                data[i] = Mathf.Sin(phase) * Envelope(i, data.Length) * 0.5f;
            }
            return Make(name, data);
        }

        private static float Envelope(int i, int length)
        {
            float attack = Mathf.Clamp01(i / (Rate * 0.006f));
            float release = 1f - i / (float)length;
            return attack * release * release;
        }

        private static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
