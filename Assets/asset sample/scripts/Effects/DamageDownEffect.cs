using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// An effect (약화): an enemy's attacks deal x0.5 damage for as many rounds as the
// strength (the round it is played counts). Playing it again keeps the longer
// duration. The multiplier itself lives on Battle System.
[CreateAssetMenu(fileName = "NewDamageDown", menuName = "Battle/Effect/Damage Down")]
public class DamageDownEffect : CardEffect
{
	// Starting values for a new asset (see HealEffect for what a constructor is).
	public DamageDownEffect()
	{
		target = EffectTarget.Enemy;
		color = new Color(0.8f, 0.68f, 1f); // purple
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		yield return battle.ApplyDamageEffect(user, target, false, strength);
	}

	// Enemies: only worth it while some foe doesn't have 약화 yet...
	public override bool IsUsefulFor(Unit user, BattleSystem battle)
	{
		return WithoutDamageDown(battle.LivingEnemiesOf(user)).Count > 0;
	}

	// ...and then it goes to the strongest of them (the most HP), so the
	// biggest threat hits softer.
	public override Unit BestTargetFor(Unit user, List<Unit> candidates, BattleSystem battle)
	{
		Unit best = null;
		foreach (Unit foe in WithoutDamageDown(candidates))
		{
			if (best == null || foe.currentHP > best.currentHP)
				best = foe;
		}
		return best;
	}

	static List<Unit> WithoutDamageDown(List<Unit> units)
	{
		return units.FindAll(u => u.DamageDownRounds <= 0);
	}
}
