using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An effect (표식): marks an enemy for the rest of this round (a "표식" tag
// shows on its panel). On its own a mark does nothing; an ability reads it,
// like 페르소나's 사냥꾼 (marked enemies take more damage from the party).
// The strength isn't used, so the card is usually numbered 0: the fastest
// number, so the mark is placed before anyone attacks.
[CreateAssetMenu(fileName = "NewMark", menuName = "Battle/Effect/Mark")]
public class MarkEffect : CardEffect
{
	// Starting values for a new asset (see HealEffect for what a constructor is).
	public MarkEffect()
	{
		cardName = "표식";
		description = "적에게 이번 라운드 동안 표식을 남깁니다.";
		target = EffectTarget.Enemy;
		color = new Color(1f, 0.5f, 0.45f);
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		battle.SetMark(user, target);
		battle.AddLog("(" + user.unitName + "이(가) " + target.unitName + "에게 표식을 남겼습니다)");
		yield return new WaitForSeconds(1f); // a moment to read it
	}
}
