using System.Collections;
using UnityEngine;

// WHAT THIS FILE IS
// An effect (도발): the user taunts, starting NEXT round. Playing it does
// nothing this round. When the next round starts, the user gets a shield equal
// to the strength and a "도발" tag, and for that WHOLE round every card from
// the OTHER team aimed at the user's team (attacks and 약화) goes to the user
// instead, no matter how fast it is. Enemies already pick the user as they
// choose. The taunt ends at the end of that round (the shield stays, like any
// shield, until damage uses it up).
// (The file keeps its old "Card" name so existing assets keep working.)
[CreateAssetMenu(fileName = "NewTaunt", menuName = "Battle/Effect/Taunt")]
public class TauntEffect : CardEffect
{
	// Starting values for a new asset (see HealEffect for what a constructor is).
	public TauntEffect()
	{
		target = EffectTarget.Self;
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		// The strength is remembered and becomes the shield next round.
		battle.SetTaunt(user, strength);

		// Said in the main box too, so it is clear WHO taunts, on either side.
		if (battle.IsPartyMember(user))
			battle.Announce(user.unitName + "의 도발! 다음 라운드 적의 공격을 모두 받아냅니다!",
				"(" + user.unitName + "이(가) 도발했습니다: 다음 라운드 적의 공격은 모두 " + user.unitName + "에게 향합니다)");
		else
			battle.Announce("적 " + user.unitName + "의 도발! 다음 라운드엔 " + user.unitName + "만 노릴 수 있습니다!",
				"(적 " + user.unitName + "이(가) 도발했습니다: 다음 라운드 파티의 공격은 " + user.unitName + "만 노릴 수 있습니다)");

		yield return new WaitForSeconds(1.5f); // a moment to read it
	}

	// Enemies: not worth it when the user's taunt for next round is already set.
	public override bool IsUsefulFor(Unit user, BattleSystem battle)
	{
		return !battle.IsTauntPending(user);
	}
}
