using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// WHAT THIS FILE IS
// An "Enemy Behavior" is a personality you can give to an enemy. It decides
// two things for that enemy each round: WHO to attack and WHICH CARD to play.
// Like a Deck Preset, it is a small asset file you drag onto an enemy's prefab.
// An enemy with no behavior assigned just picks randomly, like before.
//
// HOW TO USE IT
// Right-click in the Project window > Create > Battle > Enemy Behavior,
// choose its strategies in the Inspector, then drag it onto the enemy
// prefab's "Enemy Behavior" field (on the Unit component).
//
// PERSONALITIES SO FAR
//   Bully  =  Target Strategy: Lowest HP  (always goes after the weakest party member)

// How the enemy chooses WHO to attack.
public enum TargetStrategy
{
	Random,    // any living party member, chosen by chance
	LowestHP   // "Bully": the living party member with the least HP
	// To add a new targeting style later, add a name here and a matching
	// "case" in ChooseTarget below.
}

// How the enemy chooses WHICH CARD to play.
public enum CardStrategy
{
	Random     // any card left in its hand, chosen by chance
	// To add a card personality later (for example "Berserker" = always the
	// highest card), add a name here and a matching "case" in ChooseCard below.
}

// This line adds "Battle > Enemy Behavior" to Unity's Create menu.
[CreateAssetMenu(fileName = "NewBehavior", menuName = "Battle/Enemy Behavior")]
public class EnemyBehavior : ScriptableObject
{
	// These show up as dropdown menus in the Inspector.
	public CardStrategy cardStrategy = CardStrategy.Random;
	public TargetStrategy targetStrategy = TargetStrategy.Random;

	// THE PEEKING SWITCH
	// Off  = the enemy plays fair and cannot see what the party picked this round.
	// On   = the enemy is allowed to look at the party's chosen cards.
	// (No card strategy uses this yet. A future "Clasher" that tries to match
	// your card to cancel attacks would be the first.)
	public bool canSeePartyCards = false;

	// Picks who this enemy attacks.
	//   self       = the enemy that is choosing
	//   candidates = the living party members it is allowed to attack
	public Unit ChooseTarget(Unit self, List<Unit> candidates)
	{
		// "switch" runs different code depending on the strategy chosen.
		switch (targetStrategy)
		{
			case TargetStrategy.LowestHP:
			{
				// Find the smallest HP among the candidates...
				int lowestHP = candidates.Min(u => u.currentHP);

				// ...keep everyone who has exactly that much HP...
				List<Unit> weakest = candidates.Where(u => u.currentHP == lowestHP).ToList();

				// ...and if several are tied, pick one of them by chance.
				return weakest[Random.Range(0, weakest.Count)];
			}

			case TargetStrategy.Random:
			default:
				return candidates[Random.Range(0, candidates.Count)];
		}
	}

	// Picks which card this enemy plays. It returns the card's number.
	// (The caller is the one that actually spends the card from the hand.)
	//   self       = the enemy that is choosing
	//   partyCards = the cards the party chose this round
	public int ChooseCard(Unit self, List<int> partyCards)
	{
		List<int> hand = self.GetHand();

		// Apply the peeking switch: if it's off, the party's cards stay hidden (null).
		// (Nothing uses this yet. A future strategy would read it.)
		List<int> visiblePartyCards = canSeePartyCards ? partyCards : null;

		switch (cardStrategy)
		{
			case CardStrategy.Random:
			default:
				return hand[Random.Range(0, hand.Count)];
		}
	}
}
