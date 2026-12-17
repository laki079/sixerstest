using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An effect (즉시 보충, 노인's card): the user's WHOLE deck comes back to the
// hand, this card included, ready for the next round. Unlike 리필 it is the
// user's play for the round (it uses the turn): a free card that returns
// itself could be played again and again in one round.
// Works with any number (the number is only its speed and clash).
[CreateAssetMenu(fileName = "NewFullRefill", menuName = "Battle/Effect/Full Refill")]
public class FullRefillEffect : CardEffect
{
	public FullRefillEffect()
	{
		cardName = "즉시 보충";
		description = "이 카드를 포함한 모든 카드가 손으로 돌아옵니다.";
		target = EffectTarget.Self;
		color = new Color(0.55f, 0.85f, 0.95f);
		characterSpecific = true;
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		// ResetHand = the hand becomes the full deck again.
		user.ResetHand();
		battle.AddLog("(" + user.unitName + "의 모든 카드가 손으로 돌아왔습니다)");
		yield return new WaitForSeconds(1f); // a moment to read it
	}

	// Enemies: only worth it when some card has been spent.
	public override bool IsUsefulFor(Unit user, BattleSystem battle)
	{
		return user.SpentCards().Count > 0;
	}
}
