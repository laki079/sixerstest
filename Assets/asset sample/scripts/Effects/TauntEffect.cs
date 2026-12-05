using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An effect: the user taunts. For the rest of this round, every card from the
// OTHER team that is aimed at the user's team (attacks and 약화) and has not
// happened yet goes to the user instead. The user also gets a shield equal to
// the strength, which lasts until the end of the round like any shield.
// It happens at its number's speed, so cards faster than it are not redirected.
// (As a FREE card it happens before the round, so it catches everything.)
// (The file keeps its old "Card" name so existing assets keep working.)
[CreateAssetMenu(fileName = "NewTaunt", menuName = "Battle/Effect/Taunt")]
public class TauntEffect : CardEffect
{
	// Starting values for a new asset (see HealEffect for what a constructor is).
	public TauntEffect()
	{
		target = EffectTarget.Self;
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		battle.SetTaunt(user);
		battle.AddLog("(" + user.unitName + "이(가) 적의 공격을 끌어모읍니다)");

		if (strength > 0)
			yield return battle.ApplyShield(user, user, strength);
	}
}
