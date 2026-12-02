using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// WHAT THIS FILE IS
// An effect: the player's spent cards are shown and they click ONE to get back
// into the hand. The card this effect was played from, and cards holding a
// Refill Hand effect, can't be picked. The strength is not used.
// (An enemy that plays it gets a random one back instead of choosing.)
// New assets start as FREE (Uses Turn off): it happens right away, and the
// member then picks another card, maybe the one that just came back.
// (The file keeps its old "Card" name so existing assets keep working.)
[CreateAssetMenu(fileName = "NewTakeBack", menuName = "Battle/Effect/Take Back")]
public class TakeBackCard : CardEffect
{
	// Starting values for a new asset (see HealEffect for what a constructor is).
	public TakeBackCard()
	{
		usesTurn = false;
		target = EffectTarget.Self;
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		// The spent cards that may come back. "is" checks what KIND of effect
		// a frame holds.
		List<Card> choices = user.SpentCards()
			.Where(c => c.frameIndex != played.frameIndex && !(c.effect is RefillHandCard))
			.ToList();

		if (choices.Count == 0)
		{
			battle.AddLogLine("되찾을 카드가 없습니다.");
			yield break;
		}

		Card picked = null;

		if (battle.IsPartyMember(user))
		{
			// Wait until the player clicks one. PickCard calls the little function
			// "c => picked = c" with the clicked card, which stores it in "picked".
			yield return battle.PickCard(user, choices, "되찾을 카드를 선택하세요:", c => picked = c);
		}
		else
		{
			// An enemy: just a random one.
			picked = choices[Random.Range(0, choices.Count)];
		}

		user.ReturnCard(picked);
		battle.AddLogLine(user.unitName + "이(가) 카드를 되찾았습니다.");
	}
}
