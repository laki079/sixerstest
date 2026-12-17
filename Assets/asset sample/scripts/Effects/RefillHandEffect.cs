using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An effect: every spent card comes back into the user's hand, EXCEPT the card
// this effect was played from. That card stays spent until the next normal
// refill (when the hand runs out). The strength is not used.
// New assets start as FREE (Uses Turn off): it happens right away, and the
// member then picks another card, maybe one that just came back.
// (The file keeps its old "Card" name so existing assets keep working.)
[CreateAssetMenu(fileName = "NewRefillHand", menuName = "Battle/Effect/Refill Hand")]
public class RefillHandEffect : CardEffect
{
	// Starting values for a new asset (see HealEffect for what a constructor is).
	public RefillHandEffect()
	{
		usesTurn = false;
		target = EffectTarget.Self;
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		// "c => ..." is a tiny function: for each spent frame c, may it come back?
		// Here: yes, unless it is the very frame this card was played from.
		int returned = user.ReturnSpentCards(c => c.frameIndex != played.frameIndex);

		battle.AddLog(user.unitName + "의 카드 " + returned + "장이 손으로 돌아왔습니다.");
		yield break;
	}

	// Enemies: only worth it when a card has been spent (to get back).
	public override bool IsUsefulFor(Unit user, BattleSystem battle)
	{
		return user.SpentCards().Count > 0;
	}
}
