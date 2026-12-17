using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// An effect: gives a living ally (the user included) a shield equal to the
// strength. The shield soaks up damage before HP, stacks with other shields,
// and stays from round to round, shrinking at every round end (see
// BattleSystem.DecayAllShields).
[CreateAssetMenu(fileName = "NewShield", menuName = "Battle/Effect/Shield")]
public class ShieldEffect : CardEffect
{
	// Starting values for a new asset (see HealEffect for what a constructor is).
	public ShieldEffect()
	{
		target = EffectTarget.Ally;
		color = new Color(0.65f, 0.82f, 1f); // light blue
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		yield return battle.ApplyShield(user, target, strength);
	}

	// Enemies: shield the weakest ally (the least HP + shield together).
	public override Unit BestTargetFor(Unit user, List<Unit> candidates, BattleSystem battle)
	{
		Unit best = null;
		foreach (Unit ally in candidates)
		{
			if (best == null || ally.currentHP + ally.Shield < best.currentHP + best.Shield)
				best = ally;
		}
		return best;
	}
}
