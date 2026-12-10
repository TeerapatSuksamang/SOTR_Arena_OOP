using UnityEngine;

namespace SOTR
{
    public sealed class UnarmedFist : WeaponBase
    {
        public const float Reach=1.65f;
        public UnarmedFist() : base(null) { }
        public override float SpeedMultiplier => 1f + (MatchManager.Config?.unarmedSpeedBonus ?? 0.1f);
        public override float Cooldown => 0.35f;

        public override bool Attack(TributeCharacter owner, Vector3 direction, bool aiming)
        {
            owner.PlayPunch();
            owner.Strike(direction, Reach, Random.Range(MatchManager.Config?.punchMin ?? 5, Mathf.Max(MatchManager.Config?.punchMin ?? 5, MatchManager.Config?.punchMax ?? 15)+1));
            return true;
        }
    }
}
