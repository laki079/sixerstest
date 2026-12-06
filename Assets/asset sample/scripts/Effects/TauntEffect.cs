using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An effect (도발): the user taunts, starting NEXT round. Playing it does
// nothing this round. When the next round starts, the user gets a shield equal
// to the strength and a "도발" tag, and for that WHOLE round every card from
// the OTHER team aimed at the user's team (attacks and 약화) goes to the user
// instead, no matter how fast it is. Enemies already pick the user as they
// choose. It ends at the end of that round (the shield too, like any shield).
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
		// The strength is remembered and becomes the shield next round.
		battle.SetTaunt(user, strength);
		battle.AddLog("(" + user.unitName + "이(가) 다음 라운드에 적의 공격을 끌어모읍니다)");
		yield return new WaitForSeconds(1f); // a moment to read it
	}
}
