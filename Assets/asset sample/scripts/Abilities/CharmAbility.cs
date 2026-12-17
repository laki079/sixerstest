using UnityEngine;

// WHAT THIS FILE IS
// An ability kind (매혹, 트릭스터): an enemy that attacks the owner is charmed
// and can't attack the owner during the NEXT round. It goes for someone else
// instead (its attacks aren't sent to the owner by a 도발 either). If the
// owner is the only one left standing on her team, it may still attack her.
// Attacking her again while charmed isn't possible, but once the charm wears
// off, a new hit charms it again.
// The charm itself is kept by BattleSystem (Charm / IsCharmedAgainst), so this
// asset keeps no battle state (one asset may sit on many units).
[CreateAssetMenu(fileName = "NewCharm", menuName = "Battle/Ability/Charm")]
public class CharmAbility : CharacterAbility
{
	// The constructor only sets STARTING values for a brand-new asset.
	public CharmAbility()
	{
		abilityName = "매혹";
		description = "자신을 공격한 적은 다음 라운드에 자신을 공격할 수 없습니다.";
	}

	// Any hit: if an enemy just attacked the owner, charm it.
	public override void OnAnyAttackHit(Unit owner, Unit attacker, Unit target, BattleSystem battle)
	{
		if (target != owner || attacker == null || attacker.IsDead())
			return;

		// Only the other team (a teammate's hit doesn't charm).
		if (battle.IsPartyMember(attacker) == battle.IsPartyMember(owner))
			return;

		battle.Charm(attacker, owner, abilityName);
	}
}
