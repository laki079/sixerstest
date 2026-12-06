using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An effect (흡혈 공격): an attack, and the user heals by the damage that got
// past the target's shield (times "Heal Percent").
[CreateAssetMenu(fileName = "NewDrainAttack", menuName = "Battle/Effect/Drain Attack")]
public class DrainAttackEffect : CardEffect
{
	// How much of the HP damage the user gets back, in percent (rounded up).
	// 100 = all of it.
	[Range(0, 100)] public int healPercent = 100;

	// Starting values for a new asset (see HealEffect for what a constructor is).
	public DrainAttackEffect()
	{
		cardName = "흡혈 공격";
		description = "공격하고, 입힌 피해만큼 회복합니다.";
		target = EffectTarget.Enemy;
		color = new Color(0.9f, 0.55f, 0.6f);
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		int dealt = 0;

		// "dealt = d" runs inside ApplyAttack and hands us the number.
		yield return battle.ApplyAttack(user, target, strength, false, d => dealt = d);

		int amount = Mathf.CeilToInt(dealt * healPercent / 100f);
		if (amount > 0 && !user.IsDead() && user.currentHP < user.maxHP)
			yield return battle.ApplyHeal(user, user, amount);
	}
}
