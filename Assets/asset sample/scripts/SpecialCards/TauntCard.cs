using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// A special card: the user taunts.
// For the rest of this round, every enemy card aimed at the party (attacks and
// 약화) must target the user. The user also gets a shield of "shieldAmount"
// (0 = none), which lasts until the end of the round like any shield.
// New assets start with Uses Turn ON. It works either way, because both free
// cards and turn-using ones happen BEFORE the enemies choose.
[CreateAssetMenu(fileName = "NewTaunt", menuName = "Battle/Special Card/Taunt")]
public class TauntCard : SpecialCard
{
	public int shieldAmount = 2;

	public override IEnumerator Play(Unit user, Card played, BattleSystem battle)
	{
		battle.SetTaunt(user);
		battle.AddLogLine("(" + user.unitName + "이(가) 적의 공격을 끌어모읍니다)");

		if (shieldAmount > 0)
			yield return battle.ApplyShield(user, user, shieldAmount);
	}
}
