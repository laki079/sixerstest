using System.Collections.Generic;
using UnityEngine;

// How rare a reward is. Every Artifact and every effect has one (Rarity, in
// the Inspector). Rarer ones are offered less often (see RewardPool).
// New ones always go at the END (Unity saves an enum by its position).
public enum Rarity
{
	Common,    // 일반
	Uncommon,  // 고급
	Rare       // 희귀
}

// =====================================================================
// WHAT THIS FILE IS
// The ONE list of every reward the game can offer: all artifacts and all
// effects. After a won map battle, Battle System asks this pool for 3 random
// rewards. Each offer first rolls a rarity (by the weights below), then picks
// a random item of that rarity. Artifacts the party already owns are never
// offered; effects can be won again.
//
// HOW TO USE IT
// Right-click in the Project window > Create > Battle > Reward Pool, drag
// every artifact and effect you want to be winnable into the two lists, then
// drag the pool into Battle System's "Reward Pool" field (in the battle scene).
// With no pool set, the old way is used: each fight's own reward lists.
// =====================================================================
[CreateAssetMenu(fileName = "RewardPool", menuName = "Battle/Reward Pool")]
public class RewardPool : ScriptableObject
{
	public List<Artifact> artifacts = new List<Artifact>();
	public List<CardEffect> effects = new List<CardEffect>();

	// How many rewards are offered after each win.
	public int offerCount = 3;

	// How likely each rarity is, compared with each other. With 60 / 30 / 10,
	// a common reward is 6 times as likely as a rare one. 0 = never.
	[Header("Rarity weights")]
	public int commonWeight = 60;
	public int uncommonWeight = 30;
	public int rareWeight = 10;

	int WeightOf(Rarity rarity)
	{
		switch (rarity)
		{
			case Rarity.Uncommon: return uncommonWeight;
			case Rarity.Rare: return rareWeight;
			default: return commonWeight;
		}
	}

	// One reward and its rarity, so artifacts and effects can share one list.
	class Candidate
	{
		public ScriptableObject reward;
		public Rarity rarity;
	}

	// Picks up to offerCount different rewards. Each one: roll a rarity among
	// the rarities that still have something left (by weight), then a random
	// reward of that rarity. A picked reward can't be picked twice.
	public List<ScriptableObject> PickOffers()
	{
		List<Candidate> candidates = new List<Candidate>();

		foreach (Artifact artifact in artifacts)
		{
			if (artifact != null && !RunMemory.Owns(artifact) && !candidates.Exists(c => c.reward == artifact))
				candidates.Add(new Candidate { reward = artifact, rarity = artifact.rarity });
		}

		foreach (CardEffect effect in effects)
		{
			// A character's own card (Character Specific) is never a reward.
			if (effect != null && !effect.characterSpecific && !candidates.Exists(c => c.reward == effect))
				candidates.Add(new Candidate { reward = effect, rarity = effect.rarity });
		}

		List<ScriptableObject> offers = new List<ScriptableObject>();

		while (offers.Count < offerCount && candidates.Count > 0)
		{
			// Add up the weights of the rarities that still have candidates.
			// (A rarity with 3 items left still counts once: it's the rarity
			// that is rolled, not the items.)
			List<Rarity> present = new List<Rarity>();
			int total = 0;
			foreach (Candidate c in candidates)
			{
				if (!present.Contains(c.rarity) && WeightOf(c.rarity) > 0)
				{
					present.Add(c.rarity);
					total += WeightOf(c.rarity);
				}
			}

			if (total <= 0)
				break; // only rarities with weight 0 are left

			// Roll: a number from 0 to total - 1, then see whose "slice" it lands in.
			int roll = Random.Range(0, total);
			Rarity picked = present[0];
			foreach (Rarity rarity in present)
			{
				if (roll < WeightOf(rarity))
				{
					picked = rarity;
					break;
				}
				roll -= WeightOf(rarity);
			}

			// A random reward of that rarity.
			List<Candidate> ofRarity = candidates.FindAll(c => c.rarity == picked);
			Candidate chosen = ofRarity[Random.Range(0, ofRarity.Count)];

			offers.Add(chosen.reward);
			candidates.Remove(chosen);
		}

		return offers;
	}
}
