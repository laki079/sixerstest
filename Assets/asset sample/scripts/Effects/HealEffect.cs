using System.Collections;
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
}
