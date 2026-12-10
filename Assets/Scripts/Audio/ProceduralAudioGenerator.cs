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
            if (cue == SoundCue.MatchStartHorn) duration = .85f;
            if (cue == SoundCue.CountdownTick) duration = .09f;
            if (cue == SoundCue.BowDraw) duration = .38f;
            var data = new float[(int)(duration * rate)];
            var noise = new System.Random(1337 + (int)cue);
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate, u = t / duration;
                float hz = boom ? 42f + 72f * Mathf.Exp(-12f*t) : chime ? 440f * Mathf.Pow(2f, Mathf.Floor(u*4f)/3f) :
                    cue == SoundCue.BowShoot ? 240f + 380f*Mathf.Exp(-26f*t) : 85f + 41f*(int)cue;
                if (cue == SoundCue.MatchStartHorn) hz = 155f - 12f * u;
                if (cue == SoundCue.BowDraw) hz = 110f + 240f * u;
                if (cue == SoundCue.MeleeHit) hz = 65f + 130f * Mathf.Exp(-36f * t);
                phase += 2f*Mathf.PI*hz/rate;
                float grit = (float)noise.NextDouble()*2f-1f;
                float tone = Mathf.Sin(phase) + 0.24f*Mathf.Sin(phase*2.73f);
                data[i] = (tone*(chime || boom ? 0.65f : 0.32f) + grit*(chime ? 0.015f : 0.32f)) *
                    0.82f * Mathf.Min(t*400f,1f) * Mathf.Exp(-5f*u) * (1f-u);
                if (cue == SoundCue.MatchStartHorn)
                    data[i] = (.48f * Mathf.Sin(phase) + .24f * Mathf.Sin(phase * 2f) + .07f * grit)
                        * Mathf.Min(1f, t * 30f) * Mathf.Clamp01((1f - u) * 4f);
            }
            AudioClip clip = AudioClip.Create(cue.ToString(),data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }
    }
}
