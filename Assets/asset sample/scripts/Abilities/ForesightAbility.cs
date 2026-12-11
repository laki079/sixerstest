using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// An ability kind (예지): at the start of EVERY round, while the owner is
// standing, "Reveal Count" random living enemies show their card early, the
// same way 간파 does it (the enemy picks its card and target before the party,
// and a small card appears by its panel). No hit needed.
// Enemies that 간파 is already revealing this round are skipped, so the two
// abilities together show different enemies when they can.
// Only works for a PARTY member (the player picks the party's cards anyway).
[CreateAssetMenu(fileName = "NewForesight", menuName = "Battle/Ability/Foresight")]
public class ForesightAbility : CharacterAbility
{
	// How many enemies show their card each round.
	public int revealCount = 1;

	// The constructor only sets STARTING values for a brand-new asset.
	public ForesightAbility()
	{
		abilityName = "예지";
		description = "매 라운드 시작에 무작위 적 하나가 낼 카드를 미리 보여줍니다.";
	}

	public override void OnRoundStart(Unit owner, int round, BattleSystem battle)
	{
		if (!battle.IsPartyMember(owner))
			return;

		// Living enemies that aren't being revealed already.
		List<Unit> choices = new List<Unit>();
		foreach (Unit enemy in battle.LivingEnemiesOf(owner))
		{
			if (!battle.IsRevealPending(enemy))
				choices.Add(enemy);
		}

		for (int i = 0; i < revealCount && choices.Count > 0; i++)
		{
			// Random.Range(0, n) gives a whole number from 0 to n-1.
			Unit picked = choices[Random.Range(0, choices.Count)];
			choices.Remove(picked);

			battle.RevealNextRound(picked);
			battle.AddLog("(" + owner.unitName + "의 " + abilityName + ": " + picked.unitName + "의 카드를 내다봅니다)");
		}
	}
}
