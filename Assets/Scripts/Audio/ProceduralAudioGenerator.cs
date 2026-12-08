using UnityEngine;
namespace SOTR
{
    public static class ProceduralAudioGenerator
    {
        public static AudioClip Generate(SoundCue cue)
        {
            const int rate = 22050;
            bool boom = cue == SoundCue.CapitolCannon;
            bool music = cue == SoundCue.VictoryFanfare;
            bool chime = music || cue == SoundCue.HealTick || cue == SoundCue.HealComplete;
            float duration = boom ? 2.4f : music ? 1.6f : chime ? 0.48f : 0.18f;
            var data = new float[(int)(duration * rate)];
            var noise = new System.Random(1337 + (int)cue);
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate, u = t / duration;
                float hz = boom ? 42f + 72f * Mathf.Exp(-12f*t) : chime ? 440f * Mathf.Pow(2f, Mathf.Floor(u*4f)/3f) :
                    cue == SoundCue.BowShoot ? 240f + 380f*Mathf.Exp(-26f*t) : 85f + 41f*(int)cue;
                phase += 2f*Mathf.PI*hz/rate;
                float grit = (float)noise.NextDouble()*2f-1f;
                float tone = Mathf.Sin(phase) + 0.24f*Mathf.Sin(phase*2.73f);
                data[i] = (tone*(chime || boom ? 0.65f : 0.32f) + grit*(chime ? 0.015f : 0.32f)) *
                    0.82f * Mathf.Min(t*400f,1f) * Mathf.Exp(-5f*u) * (1f-u);
            }
            AudioClip clip = AudioClip.Create(cue.ToString(),data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }
    }
}
