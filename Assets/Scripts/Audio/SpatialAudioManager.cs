using UnityEngine;
namespace SOTR
{
    public sealed class SpatialAudioManager : MonoBehaviour
    {
        public SoundBankSO bank;
        private static SpatialAudioManager instance;
        private readonly AudioSource[] voices = new AudioSource[32];
        private readonly AudioClip[] generated = new AudioClip[System.Enum.GetValues(typeof(SoundCue)).Length];
        private int cursor;
        private const int GlobalVoices = 8;
        private int globalCursor;
        public bool Muted { get; private set; }
        private void Awake()
        {
            instance = this;
            for (int i=0;i<voices.Length;i++)
            {
                var obj=new GameObject("Spatial voice");
                obj.transform.SetParent(transform,false);
                var voice=obj.AddComponent<AudioSource>();
                voice.playOnAwake=false;
                voice.spatialBlend=1f;
                voice.minDistance=3f;
                voice.maxDistance=90f;
                voice.rolloffMode=AudioRolloffMode.Logarithmic;
                voices[i]=voice;
            }
        }
        public void ToggleMute()
        {
            Muted=!Muted;
            foreach(var voice in voices) voice.mute=Muted;
        }
        public static void Play(SoundCue cue, Vector3 position)
        {
            if(instance==null || instance.Muted) return;
            instance.Emit(cue,position);
        }
        private void Emit(SoundCue cue,Vector3 position)
        {
            AudioClip clip=bank!=null ? bank.Get(cue) : null;
            if(!clip) clip=generated[(int)cue] ?? (generated[(int)cue]=ProceduralAudioGenerator.Generate(cue));
            bool global = cue == SoundCue.CapitolCannon || cue == SoundCue.CountdownTick ||
                cue == SoundCue.MatchStartHorn || cue == SoundCue.VictoryFanfare;
            int index = global ? globalCursor++ % GlobalVoices :
                GlobalVoices + cursor++ % (voices.Length - GlobalVoices);
            var voice = voices[index];
            voice.spatialBlend = global ? 0f : 1f;
            voice.Stop();
            voice.transform.position=position;
            voice.clip=clip;
            voice.volume = (cue == SoundCue.Footsteps ? .24f : .85f) * (bank ? bank.Volume(cue) : 1f);
            voice.Play();
        }
        private void OnDestroy()
        {
            if(instance==this) instance=null;
            foreach(var clip in generated) if(clip) Destroy(clip);
        }
    }
}
