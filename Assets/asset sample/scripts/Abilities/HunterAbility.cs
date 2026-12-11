using UnityEngine;
using UnityEngine.Serialization;

// WHAT THIS FILE IS
// An ability kind (사냥꾼): while the owner is standing, every attack by the
// owner's TEAM that hits an enemy leaves one 표식 on it. 표식 stack up to
// "Max Stacks", and each one lasts "Mark Rounds" rounds on its own timer (the
// round it is placed in counts). Every 표식 on an enemy makes each attack from
// the owner's team deal "Bonus Per Stack" more damage to it.
// A 표식 is placed AFTER the hit, so it helps from the next attack on.
// The 표식 already placed keep working even if the owner falls (no new ones).
// The 표식 themselves are kept by BattleSystem (AddMark / MarkCount).
[CreateAssetMenu(fileName = "NewHunter", menuName = "Battle/Ability/Hunter")]
public class HunterAbility : CharacterAbility
{
	// Extra damage per 표식 on the enemy. ([FormerlySerializedAs] = "this field
	// used to be called bonusDamage", so saved assets keep their number.)
	[FormerlySerializedAs("bonusDamage")]
	public int bonusPerStack = 2;

	// How many 표식 fit on one enemy.
	public int maxStacks = 6;

	// How many rounds each 표식 lasts.
	public int markRounds = 6;

	// The constructor only sets STARTING values for a brand-new asset.
	public HunterAbility()
	{
		abilityName = "사냥꾼";
		description = "아군의 공격에 맞은 적에게 표식을 남깁니다(최대 6개, 각 6라운드). 표식 1개마다 아군의 공격 피해 +2.";
	}

	// Any hit by the owner's team on the other team leaves a 표식.
	public override void OnAnyAttackHit(Unit owner, Unit attacker, Unit target, BattleSystem battle)
	{
		bool attackerIsTeammate = battle.IsPartyMember(attacker) == battle.IsPartyMember(owner);
		bool targetIsEnemy = battle.IsPartyMember(target) != battle.IsPartyMember(owner);

		if (attackerIsTeammate && targetIsEnemy && !target.IsDead())
			battle.AddMark(target, markRounds, maxStacks);
	}

	// The owner's team (the owner included) deals more to each 표식.
	public override int BonusDamage(Unit owner, Unit attacker, Unit defender, BattleSystem battle)
	{
		bool attackerIsTeammate = battle.IsPartyMember(attacker) == battle.IsPartyMember(owner);
		bool defenderIsEnemy = battle.IsPartyMember(defender) != battle.IsPartyMember(owner);

		if (attackerIsTeammate && defenderIsEnemy)
			return battle.MarkCount(defender) * bonusPerStack;

		return 0;
	}
}
