using UnityEngine;
namespace SOTR
{
    public sealed class SpatialAudioManager : MonoBehaviour
    {
        public SoundBankSO bank;
        private static SpatialAudioManager instance;
        private readonly AudioSource[] voices = new AudioSource[32];
        private readonly AudioClip[] generated = new AudioClip[17];
        private int cursor;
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
            var voice=voices[cursor++ % voices.Length];
            voice.Stop();
            voice.transform.position=position;
            voice.clip=clip;
            voice.minDistance=cue==SoundCue.CapitolCannon ? 35f : 3f;
            voice.volume=cue==SoundCue.Footsteps ? 0.24f : 0.85f;
            voice.Play();
        }
        private void OnDestroy()
        {
            if(instance==this) instance=null;
            foreach(var clip in generated) if(clip) Destroy(clip);
        }
    }
}
