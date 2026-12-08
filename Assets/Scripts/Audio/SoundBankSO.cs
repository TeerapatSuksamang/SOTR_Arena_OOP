using UnityEngine;
namespace SOTR {
    [CreateAssetMenu(menuName="SOTR/Sound Bank")]
    public sealed class SoundBankSO : ScriptableObject {
        [SerializeField] private AudioClip footsteps = null;
        [SerializeField] private AudioClip jump = null;
        [SerializeField] private AudioClip dodgeRoll = null;
        [SerializeField] private AudioClip punch = null;
        [SerializeField] private AudioClip daggerSlash = null;
        [SerializeField] private AudioClip tridentThrust = null;
        [SerializeField] private AudioClip axeSwing = null;
        [SerializeField] private AudioClip axeThrow = null;
        [SerializeField] private AudioClip bowShoot = null;
        [SerializeField] private AudioClip hitConfirm = null;
        [SerializeField] private AudioClip playerHurt = null;
        [SerializeField] private AudioClip pickup = null;
        [SerializeField] private AudioClip drop = null;
        [SerializeField] private AudioClip healTick = null;
        [SerializeField] private AudioClip healComplete = null;
        [SerializeField] private AudioClip capitolCannon = null;
        [SerializeField] private AudioClip victoryFanfare = null;
        public AudioClip Get(SoundCue cue) => cue switch {
            SoundCue.Footsteps => footsteps,
            SoundCue.Jump => jump,
            SoundCue.DodgeRoll => dodgeRoll,
            SoundCue.Punch => punch,
            SoundCue.DaggerSlash => daggerSlash,
            SoundCue.TridentThrust => tridentThrust,
            SoundCue.AxeSwing => axeSwing,
            SoundCue.AxeThrow => axeThrow,
            SoundCue.BowShoot => bowShoot,
            SoundCue.HitConfirm => hitConfirm,
            SoundCue.PlayerHurt => playerHurt,
            SoundCue.Pickup => pickup,
            SoundCue.Drop => drop,
            SoundCue.HealTick => healTick,
            SoundCue.HealComplete => healComplete,
            SoundCue.CapitolCannon => capitolCannon,
            SoundCue.VictoryFanfare => victoryFanfare,
            _ => null };
    }
}
