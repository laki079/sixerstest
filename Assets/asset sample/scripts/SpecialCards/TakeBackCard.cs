using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// WHAT THIS FILE IS
// A special card: the player's spent cards are shown and they click ONE to get
// back into the hand. This card itself and Refill Hand cards can't be picked.
// New assets start as FREE (Uses Turn off): it happens right away, and the
// member then picks a normal card, maybe the one that just came back.
[CreateAssetMenu(fileName = "NewTakeBack", menuName = "Battle/Special Card/Take Back")]
public class TakeBackCard : SpecialCard
{
	// Starts as a FREE card (see RefillHandCard for what a constructor is).
	public TakeBackCard()
	{
		usesTurn = false;
	}

	public override IEnumerator Play(Unit user, Card played, BattleSystem battle)
	{
		// The spent cards that may come back. "is" checks what KIND of special
		// card a frame holds.
		List<Card> choices = user.SpentCards()
			.Where(c => c.frameIndex != played.frameIndex && !(c.special is RefillHandCard))
			.ToList();

		if (choices.Count == 0)
		{
			battle.AddLogLine("되찾을 카드가 없습니다.");
			yield break;
		}

		// Wait until the player clicks one. PickCard calls the little function
		// "c => picked = c" with the clicked card, which stores it in "picked".
		Card picked = null;
		yield return battle.PickCard(user, choices, "되찾을 카드를 선택하세요:", c => picked = c);

		user.ReturnCard(picked);
		battle.AddLogLine(user.unitName + "이(가) 카드를 되찾았습니다.");
	}
}
