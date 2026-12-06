using UnityEngine;

// WHAT THIS FILE IS
// An ability kind (광전사): the lower the owner's HP, the harder they hit.
// For every full "Step Percent" of max HP they are missing, their attacks
// deal "Bonus Per Step" more damage (a flat bonus, like 사냥꾼's). With 16
// max HP and 20% steps: 12 HP or less = +2, 9 or less = +4, 6 or less = +6,
// 3 or less = +8.
// At "Immune At HP" or less their cards also ignore clashes (the other cards
// with that number are still cancelled, as usual).
// The current bonus shows on their panel, like "그림자 +4" (and "불굴" when
// immune).
[CreateAssetMenu(fileName = "NewBerserker", menuName = "Battle/Ability/Berserker")]
public class BerserkerAbility : CharacterAbility
{
	[Range(1, 100)] public int stepPercent = 20;
	public int bonusPerStep = 2;

	// At this HP or less, clashes can't cancel the owner's card. 0 = never.
	public int immuneAtHP = 3;

	// What the panel shows (rich-text hex colors).
	public string bonusColor = "#FF4433";
	public string immuneText = "불굴";
	public string immuneColor = "#CC2222";

	// The constructor only sets STARTING values for a brand-new asset.
	public BerserkerAbility()
	{
		abilityName = "광전사";
		description = "잃은 체력 20%마다 공격 피해 +2. 체력이 3 이하면 카드가 충돌하지 않습니다.";
	}

	// The flat bonus right now: one "step" per full Step Percent of max HP missing.
	public int CurrentBonus(Unit owner)
	{
		if (owner.maxHP <= 0)
			return 0;

		int missing = owner.maxHP - owner.currentHP;
		// Whole-number division drops the remainder: 3 missing of 16 at 20% =
		// 300 / 320 = 0 steps; 4 missing = 400 / 320 = 1 step.
		int steps = (missing * 100) / (owner.maxHP * stepPercent);
		return steps * bonusPerStep;
	}

	bool IsImmune(Unit owner)
	{
		return immuneAtHP > 0 && !owner.IsDead() && owner.currentHP <= immuneAtHP;
	}

	// Only the owner's OWN attacks get the bonus.
	public override int BonusDamage(Unit owner, Unit attacker, Unit defender, BattleSystem battle)
	{
		return attacker == owner ? CurrentBonus(owner) : 0;
	}

	public override bool IgnoresClash(Unit owner, Unit other, BattleSystem battle)
	{
		return IsImmune(owner);
	}

	// The panel: the normal name, plus "+4" and "불굴" when they apply.
	public override string ShownName(Unit owner, BattleSystem battle)
	{
		// Knocked out (0 HP): no "+10" on a grey panel, just the name.
		if (owner.IsDead())
			return "";

		int bonus = CurrentBonus(owner);
		bool immune = IsImmune(owner);

		if (bonus <= 0 && !immune)
			return ""; // "" = just the normal name

		string text = owner.unitName;
		if (bonus > 0)
			text += " <color=" + bonusColor + ">+" + bonus + "</color>";
		if (immune)
			text += " <color=" + immuneColor + ">" + immuneText + "</color>";
		return text;
	}
}
