using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// An effect: heals or shields EVERY living ally of the user (the user
// included) by the strength. A plain Heal or Shield only helps one ally.
// Make one asset set to Heal and another set to Shield to get both.
// (A shield stays until damage uses it up, like any shield.)
// (The file keeps its old "Card" name so existing assets keep working.)
[CreateAssetMenu(fileName = "NewPartyCare", menuName = "Battle/Effect/Party Heal or Shield")]
public class PartyCareEffect : CardEffect
{
	// Which of the two this effect does. An enum inside the class shows as a
	// drop-down in the Inspector.
	public enum Kind { Heal, Shield }

	public Kind kind = Kind.Heal;

	// Starting values for a new asset (see HealEffect for what a constructor is).
	public PartyCareEffect()
	{
		target = EffectTarget.Self;
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		// The list is taken now, so nothing changes while we loop.
		List<Unit> allies = battle.LivingAlliesOf(user);

		// One ally at a time, each with its own animation and log line.
		foreach (Unit ally in allies)
		{
			if (kind == Kind.Heal)
				yield return battle.ApplyHeal(user, ally, strength);
			else
				yield return battle.ApplyShield(user, ally, strength);
		}
	}

	// Enemies: the heal version is only worth it when someone on the user's
	// side is hurt. (The shield version always helps.)
	public override bool IsUsefulFor(Unit user, BattleSystem battle)
	{
		if (kind == Kind.Shield)
			return true;

		foreach (Unit ally in battle.LivingAlliesOf(user))
		{
			if (ally.currentHP < ally.maxHP)
				return true;
		}
		return false;
	}
}
