using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An effect for the layer 1 boss (꽃잎 칼날): an attack whose damage is the
// card's strength TIMES the user's petal stage (see PetalAbility.Stage):
// stage 1 while petal 1 is on top, 2 after the first petal fell, ... 6 with
// the last petal. So the same card hits harder the more the boss is hurt.
// Example: a 3 card at stage 4 = 12 damage (then 강화/약화, abilities and
// shields work as for any attack).
// A user without the 꽃잎 ability counts as stage 1 (a normal attack).
[CreateAssetMenu(fileName = "NewPetalStageAttack", menuName = "Battle/Effect/Petal Stage Attack")]
public class PetalStageAttackEffect : CardEffect
{
	// Starting values for a new asset (see HealEffect for what a constructor is).
	public PetalStageAttackEffect()
	{
		cardName = "꽃잎 칼날";
		description = "숫자 x 꽃잎 단계만큼 피해를 줍니다.";
		target = EffectTarget.Enemy;
		color = new Color(0.9f, 0.5f, 0.85f);
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		// "as" tries to treat the ability as a PetalAbility; null if it is not one.
		PetalAbility petals = user.ability as PetalAbility;
		int stage = petals != null ? petals.Stage(user, battle) : 1;

		battle.AddLog("(" + DisplayName + ": " + strength + " x 꽃잎 " + stage + "단계 = " + (strength * stage) + ")");
		yield return battle.ApplyAttack(user, target, strength * stage);
	}
}
