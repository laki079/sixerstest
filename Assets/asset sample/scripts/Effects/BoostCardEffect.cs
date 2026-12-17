using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An effect (트릭스터's 속임수): a living ally (the user included) gets +1 on the
// NUMBER of its next card that hasn't played yet. A higher number means the
// effect is 1 stronger (damage, heal, shield, rounds of 강화...) but the card
// plays a little LATER, and it clashes on its new number.
//   - The ally's card this round hasn't played yet: that card is boosted now.
//   - It already played (or it is the user's own card, which is this one):
//     the boost waits for that unit's card NEXT round.
// It is the user's play for the round (uses its turn), at its own speed.
// The work is done by BattleSystem.BoostNextCard.
[CreateAssetMenu(fileName = "NewBoostCard", menuName = "Battle/Effect/Boost Card")]
public class BoostCardEffect : CardEffect
{
	// How much the number goes up.
	public int boost = 1;

	public BoostCardEffect()
	{
		cardName = "속임수";
		description = "아군 하나가 아직 내지 않은 카드의 숫자를 1 올립니다 (효과 +1, 대신 1 늦게 냅니다). 이미 냈다면 다음 라운드 카드에 적용됩니다.";
		target = EffectTarget.Ally;
		color = new Color(0.75f, 0.6f, 1f);
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		yield return battle.BoostNextCard(user, target, boost);
	}
}
