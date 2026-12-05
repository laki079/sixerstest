using UnityEngine;

// WHAT THIS FILE IS
// An ability kind: an enemy hit by the owner's attack card has to show its
// card NEXT round. At the start of that round the enemy picks its card (and
// target) early, before the party, and a small card appears by its panel so
// the player can plan around it. It only lasts that one round: hit it again
// to keep seeing its cards.
//
// Example (트릭스터, "간파"): hit 적1 in round 2, and in round 3 the player sees
// which card 적1 will play.
[CreateAssetMenu(fileName = "NewRevealCard", menuName = "Battle/Ability/Reveal Card")]
public class RevealCardAbility : CharacterAbility
{
	// The constructor only sets STARTING values for a brand-new asset.
	public RevealCardAbility()
	{
		abilityName = "간파";
		description = "공격으로 맞힌 적은 다음 라운드에 낼 카드를 미리 보여줍니다.";
	}

	public override void OnAttackHit(Unit owner, Unit target, BattleSystem battle)
	{
		// Only the other team's cards are revealed (a party member's card is
		// chosen by the player anyway), and a knocked-out unit plays nothing.
		if (battle.IsPartyMember(owner) == battle.IsPartyMember(target) || target.IsDead())
			return;

		battle.RevealNextRound(target);
	}
}
