using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// An effect (전체 공격): attacks EVERY enemy still standing, one after another,
// each for a part of the strength ("Damage Percent", rounded up). The player
// still clicks an enemy to play it, but which one doesn't matter, and it
// still works if that enemy has already fallen.
[CreateAssetMenu(fileName = "NewAllEnemiesAttack", menuName = "Battle/Effect/All Enemies Attack")]
public class AllEnemiesAttackEffect : CardEffect
{
	// How much of the strength each enemy takes, in percent (rounded up).
	[Range(0, 100)] public int damagePercent = 50;

	// Starting values for a new asset (see HealEffect for what a constructor is).
	public AllEnemiesAttackEffect()
	{
		cardName = "전체 공격";
		description = "모든 적에게 절반의 피해를 줍니다.";
		target = EffectTarget.Enemy;
		color = new Color(1f, 0.6f, 0.4f);
	}

	// It hits everyone, so it doesn't need its clicked target (see CardEffect).
	public override bool NeedsLivingTarget
	{
		get { return false; }
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		int each = Mathf.CeilToInt(strength * damagePercent / 100f);

		// The list is taken now, so an enemy falling during the loop doesn't
		// change it while we go through it.
		List<Unit> enemies = battle.LivingEnemiesOf(user);

		foreach (Unit enemy in enemies)
		{
			// The user may be knocked out halfway (by 가시), or the enemy may
			// already be down: then skip.
			if (user.IsDead())
				yield break;
			// 매혹: someone the user may not attack this round is skipped.
			if (enemy.IsDead() || battle.IsCharmedAgainst(user, enemy))
				continue;

			yield return battle.ApplyAttack(user, enemy, each);
		}
	}
}
