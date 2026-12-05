using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An effect (강화): an ally's attacks deal x1.5 damage for as many rounds as the
// strength (the round it is played counts). Playing it again keeps the longer
// duration. The multiplier itself lives on Battle System.
[CreateAssetMenu(fileName = "NewDamageUp", menuName = "Battle/Effect/Damage Up")]
public class DamageUpEffect : CardEffect
{
	// Starting values for a new asset (see HealEffect for what a constructor is).
	public DamageUpEffect()
	{
		target = EffectTarget.Ally;
		color = new Color(1f, 0.75f, 0.5f); // orange
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		yield return battle.ApplyDamageEffect(user, target, true, strength);
	}
}
