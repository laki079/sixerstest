using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An effect (피의 대가, 그림자's card): the user first loses HP (strength x
// "HP Cost Multiplier", never below 1 HP and not stopped by a shield), then
// attacks for strength x "Damage Multiplier". A 3 = lose 6 HP, deal 9.
// Losing HP also makes 그림자's 광전사 stronger (it counts missing HP).
// Everything scales with the card's strength, so any number works.
[CreateAssetMenu(fileName = "NewBloodPrice", menuName = "Battle/Effect/Blood Price")]
public class BloodPriceEffect : CardEffect
{
	public int hpCostMultiplier = 2;
	public int damageMultiplier = 3;

	public BloodPriceEffect()
	{
		cardName = "피의 대가";
		description = "숫자의 2배만큼 체력을 잃고(최소 1 남음), 숫자의 3배로 공격합니다.";
		target = EffectTarget.Enemy;
		color = new Color(0.85f, 0.3f, 0.35f);
		characterSpecific = true;
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		// The price first. (LoseHP never takes the last point of HP.)
		yield return battle.LoseHP(user, strength * hpCostMultiplier, DisplayName);

		yield return battle.ApplyAttack(user, target, strength * damageMultiplier);
	}

	// Enemies: skip it at 1 HP (it could pay no price at all).
	public override bool IsUsefulFor(Unit user, BattleSystem battle)
	{
		return user.currentHP > 1;
	}
}
