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
// 유혹 (애니마) is a second asset of this kind: shield x2, and enemies must
// attack with their highest card (Shield Multiplier, Forces Highest Attack).
// (The file keeps its old "Card" name so existing assets keep working.)
[CreateAssetMenu(fileName = "NewTaunt", menuName = "Battle/Effect/Taunt")]
public class TauntEffect : CardEffect
{
	// 유혹 settings (a second Taunt asset can use them; plain 도발 keeps 1 / off):
	//   Shield Multiplier    = the shield next round is strength x this (유혹: 2)
	//   Forces Highest Attack = while the taunt is on, every ENEMY must play its
	//                          highest card aimed at the party (it goes to the
	//                          taunter). The player is never forced.
	public int shieldMultiplier = 1;
	public bool forcesHighestAttack = false;

	// Starting values for a new asset (see HealEffect for what a constructor is).
	public TauntEffect()
	{
		target = EffectTarget.Self;
	}

	public override IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle)
	{
		// The strength (x the multiplier) is remembered and becomes the shield next round.
		battle.SetTaunt(user, strength * shieldMultiplier, forcesHighestAttack);

		string name = DisplayName;
		string forceNote = forcesHighestAttack ? " 가장 강한 카드로!" : "";

		// Said in the main box too, so it is clear WHO taunts, on either side.
		if (battle.IsPartyMember(user))
			battle.Announce(user.unitName + "의 " + name + "! 다음 라운드 적의 공격을 모두 받아냅니다!" + forceNote,
				"(" + user.unitName + "의 " + name + ": 다음 라운드 적의 공격은 모두 " + user.unitName + "에게 향합니다" +
				(forcesHighestAttack ? ", 적은 가장 높은 공격 카드를 내야 합니다" : "") + ")");
		else
			battle.Announce("적 " + user.unitName + "의 " + name + "! 다음 라운드엔 " + user.unitName + "만 노릴 수 있습니다!",
				"(적 " + user.unitName + "의 " + name + ": 다음 라운드 파티의 공격은 " + user.unitName + "만 노릴 수 있습니다)");

		yield return new WaitForSeconds(1.5f); // a moment to read it
	}

	// Enemies: not worth it when the user's taunt for next round is already set.
	public override bool IsUsefulFor(Unit user, BattleSystem battle)
	{
		return !battle.IsTauntPending(user);
	}
}
