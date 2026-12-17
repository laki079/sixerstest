using UnityEngine;

// WHAT THIS FILE IS
// An ability kind (통찰, 노인): some cards ignore same-number clashes (그림자's
// 불굴, the boss's 보라 petal, the 충돌 무시 artifact...). Against ANY card of
// the owner, that doesn't work: if their card shares a number with the
// owner's card, both whiff as usual. (The owner's own card whiffs too, as in
// any clash.) The check itself is in BattleSystem.IgnoresClash, which asks
// every card's owner through DeniesClashImmunity.
[CreateAssetMenu(fileName = "NewDenyClashImmunity", menuName = "Battle/Ability/Deny Clash Immunity")]
public class DenyClashImmunityAbility : CharacterAbility
{
	// Off = only enemies lose their immunity against the owner's cards.
	// On  = teammates too.
	public bool affectsTeammates = false;

	// The constructor only sets STARTING values for a brand-new asset.
	public DenyClashImmunityAbility()
	{
		abilityName = "통찰";
		description = "자신의 카드와 같은 숫자를 낸 적은 충돌 무시 효과가 있어도 충돌을 피할 수 없습니다.";
	}

	public override bool DeniesClashImmunity(Unit owner, Unit other, BattleSystem battle)
	{
		bool otherIsEnemy = battle.IsPartyMember(other) != battle.IsPartyMember(owner);
		return otherIsEnemy || affectsTeammates;
	}
}
