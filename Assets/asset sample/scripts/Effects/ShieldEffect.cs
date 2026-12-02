using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An effect: gives a living ally (the user included) a shield equal to the
// strength. The shield soaks up damage before HP, stacks with other shields,
// and disappears at the end of the round.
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
}
