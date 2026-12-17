using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// An effect: restores HP equal to the strength to a living ally (the user
// included). Never goes above max HP. (See CardEffect for the shared settings.)
[CreateAssetMenu(fileName = "NewHeal", menuName = "Battle/Effect/Heal")]
public class HealEffect : CardEffect
{
	// A "constructor": runs when the object is first made, before Unity loads
	// the saved Inspector values on top. So these are only STARTING values for
	// a new asset; each asset can change them in the Inspector.
	public HealEffect()
	{
		target = EffectTarget.Ally;
		color = new Color(0.6f, 1f, 0.7f); // green
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		yield return battle.ApplyHeal(user, target, strength);
	}

	// Enemies: only worth it when someone on the user's side is hurt...
	public override bool IsUsefulFor(Unit user, BattleSystem battle)
	{
		foreach (Unit ally in battle.LivingAlliesOf(user))
		{
			if (ally.currentHP < ally.maxHP)
				return true;
		}
		return false;
	}

	// ...and then it goes to the one missing the most HP.
	public override Unit BestTargetFor(Unit user, List<Unit> candidates, BattleSystem battle)
	{
		Unit best = null;
		foreach (Unit ally in candidates)
		{
			if (best == null || ally.maxHP - ally.currentHP > best.maxHP - best.currentHP)
				best = ally;
		}
		return best;
	}
}
