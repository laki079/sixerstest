using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// A special card: every spent card comes back into the user's hand, EXCEPT
// this card itself. It stays spent until the next normal refill (when the hand
// runs out). New assets start as FREE (Uses Turn off): it happens right away,
// and the member then picks a normal card, maybe one that just came back.
[CreateAssetMenu(fileName = "NewRefillHand", menuName = "Battle/Special Card/Refill Hand")]
public class RefillHandCard : SpecialCard
{
	// A "constructor": runs when the object is first made, before Unity loads
	// the saved Inspector values on top. So this only sets the STARTING value.
	public RefillHandCard()
	{
		usesTurn = false;
	}

	public override IEnumerator Play(Unit user, Card played, BattleSystem battle)
	{
		// "c => ..." is a tiny function: for each spent frame c, may it come back?
		// Here: yes, unless it is the very frame this card was played from.
		int returned = user.ReturnSpentCards(c => c.frameIndex != played.frameIndex);

		battle.AddLogLine(user.unitName + "의 카드 " + returned + "장이 손으로 돌아왔습니다.");
		yield break;
	}
}
