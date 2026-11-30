using UnityEngine;

namespace EcoSort
{
    /// <summary>Small generated sound effects, so no audio files are needed.</summary>
    public static class FeedbackSounds
    {
        static AudioClip correct, wrong, click, fanfare;

        public static AudioClip Correct => correct != null ? correct : (correct = Make("Correct", false, (660f, 0.1f), (990f, 0.22f)));
        public static AudioClip Wrong => wrong != null ? wrong : (wrong = Make("Wrong", true, (220f, 0.16f), (165f, 0.32f)));
        public static AudioClip Click => click != null ? click : (click = Make("Click", false, (1400f, 0.035f)));
        public static AudioClip Fanfare => fanfare != null ? fanfare : (fanfare = Make("Fanfare", false, (523f, 0.12f), (659f, 0.12f), (784f, 0.12f), (1047f, 0.4f)));

        public static void Play(AudioSource source, AudioClip clip)
        {
            if (source != null && clip != null) source.PlayOneShot(clip);
        }

        static AudioClip Make(string name, bool buzzy, params (float freq, float duration)[] notes)
        {
            const int rate = 44100;
            int total = 0;
            foreach (var n in notes) total += Mathf.CeilToInt(n.duration * rate);

            var samples = new float[total];
            int offset = 0;
            foreach (var n in notes)
            {
                int count = Mathf.CeilToInt(n.duration * rate);
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)rate;
                    float attack = Mathf.Clamp01(t / 0.005f);
                    float release = Mathf.Exp(-4f * t / n.duration);
                    float phase = 2f * Mathf.PI * n.freq * t;
                    float wave = Mathf.Sin(phase);
                    if (buzzy) wave = 0.6f * wave + 0.4f * Mathf.Sign(Mathf.Sin(phase)) * 0.5f;
                    samples[offset + i] = 0.35f * attack * release * wave;
                }
                offset += count;
            }

            var clip = AudioClip.Create(name, total, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
