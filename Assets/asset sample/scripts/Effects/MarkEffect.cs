using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An effect (표식): puts one 표식 on an enemy without attacking it, using the
// same 표식 as 페르소나's 사냥꾼 (see BattleSystem.AddMark). On its own a 표식
// does nothing; an ability reads it (사냥꾼: +damage per 표식).
// No deck uses it right now (사냥꾼 places 표식 by itself); it is kept so it
// can be a reward later.
[CreateAssetMenu(fileName = "NewMark", menuName = "Battle/Effect/Mark")]
public class MarkEffect : CardEffect
{
	// How long the 표식 lasts, and how many fit on one enemy.
	public int markRounds = 6;
	public int maxStacks = 6;

	// Starting values for a new asset (see HealEffect for what a constructor is).
	public MarkEffect()
	{
		cardName = "표식";
		description = "적에게 표식을 하나 남깁니다.";
		target = EffectTarget.Enemy;
		color = new Color(1f, 0.5f, 0.45f);
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		battle.AddMark(target, markRounds, maxStacks);
		battle.AddLog("(" + user.unitName + "이(가) " + target.unitName + "에게 표식을 남겼습니다)");
		yield return new WaitForSeconds(1f); // a moment to read it
	}
}
