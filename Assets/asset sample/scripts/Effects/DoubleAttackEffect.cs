using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An effect (연타, 페르소나's card): attacks the target several times, each
// hit dealing the full strength (a 3 = 3 + 3). Every hit is its own attack,
// so a shield soaks each one, and 페르소나's 사냥꾼 표식 from the first hit
// already makes the second hit stronger. Stops early if the target or the
// user falls.
[CreateAssetMenu(fileName = "NewDoubleAttack", menuName = "Battle/Effect/Double Attack")]
public class DoubleAttackEffect : CardEffect
{
	// How many times it hits.
	[Range(1, 5)] public int hits = 2;

	public DoubleAttackEffect()
	{
		cardName = "연타";
		description = "같은 적을 두 번 공격합니다 (숫자만큼씩).";
		target = EffectTarget.Enemy;
		color = new Color(1f, 0.7f, 0.45f);
		characterSpecific = true;
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		for (int i = 0; i < hits; i++)
		{
			if (user.IsDead() || target.IsDead())
				yield break;

			yield return battle.ApplyAttack(user, target, strength);
		}
	}
}
