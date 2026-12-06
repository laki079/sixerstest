using UnityEngine;

// WHAT THIS FILE IS
// An ability kind (사냥꾼): the enemy the owner MARKED this round (with a
// Mark card, 표식) takes extra damage from every attack by the owner's team,
// the owner included. The mark only lasts the round it is played in, so a
// low-numbered (fast) Mark card helps the most: 0 resolves before anything.
// It keeps working for the rest of the round even if the owner falls.
[CreateAssetMenu(fileName = "NewHunter", menuName = "Battle/Ability/Hunter")]
public class HunterAbility : CharacterAbility
{
	// How much extra damage each hit on the marked enemy deals.
	public int bonusDamage = 2;

	// The constructor only sets STARTING values for a brand-new asset.
	public HunterAbility()
	{
		abilityName = "사냥꾼";
		description = "표식을 남긴 적은 이번 라운드 동안 아군의 공격에 2의 피해를 더 받습니다.";
	}

	public override int BonusDamage(Unit owner, Unit attacker, Unit defender, BattleSystem battle)
	{
		// Only the owner's own team gets the bonus, and only on the owner's mark.
		bool sameTeam = battle.IsPartyMember(attacker) == battle.IsPartyMember(owner);
		if (sameTeam && battle.MarkedBy(owner) == defender)
			return bonusDamage;

		return 0;
	}
}
