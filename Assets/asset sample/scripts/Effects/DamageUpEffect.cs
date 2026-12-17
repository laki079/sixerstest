using System.Collections;
using System.Collections.Generic;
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

	// Enemies: only worth it while some ally doesn't have 강화 yet...
	public override bool IsUsefulFor(Unit user, BattleSystem battle)
	{
		return WithoutDamageUp(battle.LivingAlliesOf(user)).Count > 0;
	}

	// ...and then it goes to one of them (by chance).
	public override Unit BestTargetFor(Unit user, List<Unit> candidates, BattleSystem battle)
	{
		List<Unit> choices = WithoutDamageUp(candidates);
		return choices.Count > 0 ? choices[Random.Range(0, choices.Count)] : null;
	}

	static List<Unit> WithoutDamageUp(List<Unit> units)
	{
		return units.FindAll(u => u.DamageUpRounds <= 0);
	}
}
