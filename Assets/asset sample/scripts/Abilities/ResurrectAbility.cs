using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An ability kind (위대한 어머니): once per battle, the first time one of the
// owner's TEAMMATES is knocked out, the owner brings them straight back with
// "Revive Percent" of their max HP (100 = full HP). It works even while the
// owner is knocked out herself, but she can't bring herself back.
// "Used" is remembered by BattleSystem (HasUsedAbility / MarkAbilityUsed),
// never in this asset (one asset can sit on many units).
[CreateAssetMenu(fileName = "NewResurrect", menuName = "Battle/Ability/Resurrect")]
public class ResurrectAbility : CharacterAbility
{
	// How much HP the revived unit gets back, in percent of its max HP.
	[Range(1, 100)] public int revivePercent = 100;

	// The constructor only sets STARTING values for a brand-new asset.
	public ResurrectAbility()
	{
		abilityName = "위대한 어머니";
		description = "전투마다 한 번, 처음 쓰러진 아군을 체력을 모두 회복시켜 되살립니다. 자신이 쓰러져 있어도 발동합니다.";
	}

	public override IEnumerator OnUnitKnockedOut(Unit owner, Unit fallen, BattleSystem battle)
	{
		// Not herself, only her own team, and only once per battle.
		if (fallen == owner)
			yield break;
		if (battle.IsPartyMember(fallen) != battle.IsPartyMember(owner))
			yield break;
		if (battle.HasUsedAbility(owner))
			yield break;

		battle.MarkAbilityUsed(owner);

		// Percent of max HP, rounded UP so it is never 0.
		int hp = Mathf.CeilToInt(fallen.maxHP * revivePercent / 100f);
		yield return battle.ReviveUnit(owner, fallen, hp, abilityName);
	}
}
