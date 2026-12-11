using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An effect (관통): an attack that goes straight through shields. It deals
// damage equal to the strength (with 강화/약화 and abilities, like any attack)
// and the target's shield is skipped and left as it is.
[CreateAssetMenu(fileName = "NewPierceAttack", menuName = "Battle/Effect/Pierce Attack")]
public class PierceAttackEffect : CardEffect
{
	// Starting values for a new asset (see HealEffect for what a constructor is).
	public PierceAttackEffect()
	{
		cardName = "관통";
		description = "방어막을 무시하고 피해를 줍니다.";
		target = EffectTarget.Enemy;
		color = new Color(0.85f, 0.75f, 0.6f);
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		yield return battle.ApplyAttack(user, target, strength, true);
	}
}
