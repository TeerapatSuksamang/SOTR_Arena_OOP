using UnityEngine;
namespace SOTR {
    [CreateAssetMenu(menuName="SOTR/Sound Bank")]
    public sealed class SoundBankSO : ScriptableObject {
        [Header("Arena sound overrides")]
        [SerializeField] private AudioClip meleeSwingClip = null;
        [SerializeField, Range(0f, 1f)] private float meleeSwingVolume = 1f;
        [SerializeField] private AudioClip meleeHitClip = null;
        [SerializeField, Range(0f, 1f)] private float meleeHitVolume = 1f;
        [UnityEngine.Serialization.FormerlySerializedAs("axeThrow")]
        [SerializeField] private AudioClip axeThrowClip = null;
        [SerializeField, Range(0f, 1f)] private float axeThrowVolume = 1f;
        [SerializeField] private AudioClip bowDrawClip = null;
        [SerializeField, Range(0f, 1f)] private float bowDrawVolume = 1f;
        [UnityEngine.Serialization.FormerlySerializedAs("bowShoot")]
        [SerializeField] private AudioClip bowReleaseClip = null;
        [SerializeField, Range(0f, 1f)] private float bowReleaseVolume = 1f;
        [UnityEngine.Serialization.FormerlySerializedAs("pickup")]
        [SerializeField] private AudioClip itemPickupClip = null;
        [SerializeField, Range(0f, 1f)] private float itemPickupVolume = 1f;
        [UnityEngine.Serialization.FormerlySerializedAs("healComplete")]
        [SerializeField] private AudioClip medkitHealClip = null;
        [SerializeField, Range(0f, 1f)] private float medkitHealVolume = 1f;
        [SerializeField] private AudioClip countdownTickClip = null;
        [SerializeField, Range(0f, 1f)] private float countdownTickVolume = 1f;
        [SerializeField] private AudioClip matchStartHornClip = null;
        [SerializeField, Range(0f, 1f)] private float matchStartHornVolume = 1f;
        [UnityEngine.Serialization.FormerlySerializedAs("capitolCannon")]
        [SerializeField] private AudioClip tributeCannonClip = null;
        [SerializeField, Range(0f, 1f)] private float tributeCannonVolume = 1f;

        public float Volume(SoundCue cue) => cue switch
        {
            SoundCue.Punch => meleeSwingVolume,
            SoundCue.DaggerSlash => meleeSwingVolume,
            SoundCue.TridentThrust => meleeSwingVolume,
            SoundCue.AxeSwing => meleeSwingVolume,
            SoundCue.MeleeHit => meleeHitVolume,
            SoundCue.AxeThrow => axeThrowVolume,
            SoundCue.BowDraw => bowDrawVolume,
            SoundCue.BowShoot => bowReleaseVolume,
            SoundCue.Pickup => itemPickupVolume,
            SoundCue.HealComplete => medkitHealVolume,
            SoundCue.CountdownTick => countdownTickVolume,
            SoundCue.MatchStartHorn => matchStartHornVolume,
            SoundCue.CapitolCannon => tributeCannonVolume,
            _ => 1f
        };

        [Header("Movement and individual effects")]
        [SerializeField] private AudioClip footsteps = null;
        [SerializeField] private AudioClip jump = null;
        [SerializeField] private AudioClip dodgeRoll = null;
        [SerializeField] private AudioClip punch = null;
        [SerializeField] private AudioClip daggerSlash = null;
        [SerializeField] private AudioClip tridentThrust = null;
        [SerializeField] private AudioClip axeSwing = null;
        [SerializeField] private AudioClip hitConfirm = null;
        [SerializeField] private AudioClip playerHurt = null;
        [SerializeField] private AudioClip drop = null;
        [SerializeField] private AudioClip healTick = null;
        [SerializeField] private AudioClip victoryFanfare = null;
        public AudioClip Get(SoundCue cue) => cue switch {
            SoundCue.Footsteps => footsteps,
            SoundCue.Jump => jump,
            SoundCue.DodgeRoll => dodgeRoll,
            SoundCue.Punch => meleeSwingClip ? meleeSwingClip : punch,
            SoundCue.DaggerSlash => meleeSwingClip ? meleeSwingClip : daggerSlash,
            SoundCue.TridentThrust => meleeSwingClip ? meleeSwingClip : tridentThrust,
            SoundCue.AxeSwing => meleeSwingClip ? meleeSwingClip : axeSwing,
            SoundCue.AxeThrow => axeThrowClip,
            SoundCue.BowShoot => bowReleaseClip,
            SoundCue.HitConfirm => hitConfirm,
            SoundCue.PlayerHurt => playerHurt,
            SoundCue.Pickup => itemPickupClip,
            SoundCue.Drop => drop,
            SoundCue.HealTick => healTick,
            SoundCue.HealComplete => medkitHealClip,
            SoundCue.CapitolCannon => tributeCannonClip,
            SoundCue.VictoryFanfare => victoryFanfare,
            SoundCue.MeleeHit => meleeHitClip,
            SoundCue.BowDraw => bowDrawClip,
            SoundCue.CountdownTick => countdownTickClip,
            SoundCue.MatchStartHorn => matchStartHornClip,
            _ => null };
    }
}
