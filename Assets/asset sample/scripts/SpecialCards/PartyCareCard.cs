using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// A special card (Uses Turn starts ON for new assets): it heals or
// shields EVERY living ally (the user included) by "amount". Normal cards can
// only help one ally at a time.
// Make one asset set to Heal and another set to Shield to get both cards.
// (A shield from this card lasts until the end of the round, like any shield.)
[CreateAssetMenu(fileName = "NewPartyCare", menuName = "Battle/Special Card/Party Heal or Shield")]
public class PartyCareCard : SpecialCard
{
	// Which of the two this card does. An enum inside the class shows as a
	// drop-down in the Inspector.
	public enum Kind { Heal, Shield }

	public Kind kind = Kind.Heal;
	public int amount = 2;

	// Uses Turn starts ON (the default) for new assets.

	public override IEnumerator Play(Unit user, Card played, BattleSystem battle)
	{
		// A copy of the list, taken now, so nothing changes while we loop.
		List<Unit> allies = battle.LivingAlliesOf(user);

		// One ally at a time, each with its own animation and log line.
		foreach (Unit ally in allies)
		{
			if (kind == Kind.Heal)
				yield return battle.ApplyHeal(user, ally, amount);
			else
				yield return battle.ApplyShield(user, ally, amount);
		}
	}
}
