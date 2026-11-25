using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// Remembers the current RUN: where the player is on the map, where they have
// been, which fight the Battle scene should start, the party's HP (it carries
// over from one map battle to the next) and which member holds which artifact. Like LoadoutMemory it is
// "static", so it survives scene changes (map -> battle -> map) and is
// forgotten when the game stops, when the party is defeated and Retry is
// pressed, or when Retry is pressed after clearing the map.
public static class RunMemory
{
	// The node the player is standing on, as its position in the Map's node
	// list. -1 = not on the map yet (standing below the bottom row).
	public static int CurrentNode { get; private set; }

	// Every node the player has stepped on, in order.
	private static List<int> visited = new List<int>();

	// The fight the Battle scene should start. null = the battle was NOT started
	// from the map (for example you pressed Play in the Battle scene to test).
	public static EnemySetup BattleSetup { get; private set; }

	// True if BattleSetup is the map's last fight (winning it clears the run).
	public static bool BattleIsFinal { get; private set; }

	// True while a battle started from the map is being fought.
	public static bool InMapBattle => BattleSetup != null;

	// True while the Loadout scene was opened from a Loadout node, so its
	// button should go back to the map instead of starting a battle.
	public static bool AtLoadoutNode { get; private set; }

	// Each party member's HP after the last won battle, in party order (member
	// 1, 2, 3, matching PartyData). Empty = no battle won yet, so everyone
	// starts with full HP.
	private static List<int> partyHP = new List<int>();

	// Each party member's artifacts, in party order: artifacts[0] = member 1's.
	// A "list of lists": the outer list has one inner list per member.
	private static List<List<Artifact>> artifacts = new List<List<Artifact>>();

	// Handed out when a member has no artifacts, so callers never get null.
	private static readonly List<Artifact> noArtifacts = new List<Artifact>();

	// The special cards won this run. specialCards[member][frame] = the special
	// card that replaces that frame of that member's deck.
	// A "Dictionary" looks things up by a key: here member position, then frame position.
	private static Dictionary<int, Dictionary<int, SpecialCard>> specialCards =
		new Dictionary<int, Dictionary<int, SpecialCard>>();

	// Handed out when a member has no special cards, so callers never get null.
	private static readonly Dictionary<int, SpecialCard> noSpecialCards = new Dictionary<int, SpecialCard>();

	// Runs automatically every time the game starts (each press of Play), because
	// domain reload is off in this project (see StageMemory for the details).
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	static void ResetOnPlay()
	{
		Reset();
	}

	// Forgets the whole run: back below the bottom of the map.
	public static void Reset()
	{
		CurrentNode = -1;
		visited.Clear();
		BattleSetup = null;
		BattleIsFinal = false;
		AtLoadoutNode = false;
		partyHP.Clear();
		artifacts.Clear();
		specialCards.Clear();
	}

	// The map opens the Loadout scene from a Loadout node.
	public static void OpenLoadout()
	{
		AtLoadoutNode = true;
	}

	// The Loadout scene is done and the player goes back to the map.
	public static void CloseLoadout()
	{
		AtLoadoutNode = false;
	}

	// Steps onto a node.
	public static void MoveTo(int nodeIndex)
	{
		CurrentNode = nodeIndex;
		visited.Add(nodeIndex);
	}

	// True if the player has already stepped on this node.
	public static bool HasVisited(int nodeIndex)
	{
		return visited.Contains(nodeIndex);
	}

	// Tells the Battle scene which fight to start.
	public static void StartBattle(EnemySetup setup, bool isFinal)
	{
		BattleSetup = setup;
		BattleIsFinal = isFinal;
	}

	// The fight is over and the player goes back to the map.
	public static void FinishBattle()
	{
		BattleSetup = null;
		BattleIsFinal = false;
	}

	// ---------- PARTY HP ----------

	// Remembers the party's HP after a WON battle. A member who was knocked out
	// gets back up with 1 HP, so they can still fight in the next battle.
	public static void SavePartyHP(List<Unit> party)
	{
		partyHP.Clear();

		foreach (Unit member in party)
			partyHP.Add(member.IsDead() ? 1 : member.currentHP);
	}

	// Looks up one member's remembered HP. Returns false if there is none yet
	// (no battle won), which means that member has full HP.
	// ("out" means the answer is handed back through the second input.)
	public static bool TryGetPartyHP(int memberIndex, out int hp)
	{
		if (memberIndex >= 0 && memberIndex < partyHP.Count)
		{
			hp = partyHP[memberIndex];
			return true;
		}

		hp = 0;
		return false;
	}

	// ---------- ARTIFACTS ----------

	// One member's artifacts (an empty list if they have none). Only READ this
	// list; use GiveArtifact to add to it.
	public static List<Artifact> ArtifactsOf(int memberIndex)
	{
		if (memberIndex >= 0 && memberIndex < artifacts.Count)
			return artifacts[memberIndex];

		return noArtifacts;
	}

	// True if anyone in the party already has this artifact.
	public static bool Owns(Artifact artifact)
	{
		foreach (List<Artifact> memberArtifacts in artifacts)
		{
			if (memberArtifacts.Contains(artifact))
				return true;
		}
		return false;
	}

	// Gives an artifact to one party member.
	public static void GiveArtifact(int memberIndex, Artifact artifact)
	{
		if (artifact == null || memberIndex < 0)
			return;

		// Make sure there is an inner list for this member (and everyone before).
		while (artifacts.Count <= memberIndex)
			artifacts.Add(new List<Artifact>());

		artifacts[memberIndex].Add(artifact);

		// A max HP bonus also raises their remembered HP by the same amount, so
		// they don't start the next battle "missing" the new HP.
		int bonus = artifact.MaxHPBonus();
		if (bonus > 0 && memberIndex < partyHP.Count)
			partyHP[memberIndex] += bonus;
	}

	// The total extra max HP one member gets from all their artifacts.
	public static int MaxHPBonus(int memberIndex)
	{
		int total = 0;
		foreach (Artifact artifact in ArtifactsOf(memberIndex))
			total += artifact.MaxHPBonus();
		return total;
	}

	// ---------- SPECIAL CARDS ----------

	// One member's won special cards: frame position -> special card. Only READ
	// it; use GiveSpecialCard to add one.
	public static Dictionary<int, SpecialCard> SpecialCardsOf(int memberIndex)
	{
		Dictionary<int, SpecialCard> cards;

		if (specialCards.TryGetValue(memberIndex, out cards))
			return cards;

		return noSpecialCards;
	}

	// True if anyone in the party already has this special card.
	public static bool OwnsSpecialCard(SpecialCard card)
	{
		foreach (Dictionary<int, SpecialCard> memberCards in specialCards.Values)
		{
			if (memberCards.ContainsValue(card))
				return true;
		}
		return false;
	}

	// Puts a special card into one frame of one member's deck (replacing what
	// was there, even an earlier special card).
	public static void GiveSpecialCard(int memberIndex, int frameIndex, SpecialCard card)
	{
		if (card == null || memberIndex < 0 || frameIndex < 0)
			return;

		if (!specialCards.ContainsKey(memberIndex))
			specialCards[memberIndex] = new Dictionary<int, SpecialCard>();

		specialCards[memberIndex][frameIndex] = card;
	}

	// Puts the won special cards into the party's decks (at the start of a map battle).
	public static void ApplySpecialCards(List<Unit> party)
	{
		for (int i = 0; i < party.Count; i++)
			party[i].SetSpecialCards(SpecialCardsOf(i));
	}

	// Puts the remembered HP back onto the party at the start of a battle.
	// Does nothing if no battle has been won yet (everyone keeps full HP).
	public static void ApplyPartyHP(List<Unit> party)
	{
		// "i < party.Count && i < partyHP.Count" stops at whichever list is
		// shorter, in case the party size changed.
		for (int i = 0; i < party.Count && i < partyHP.Count; i++)
		{
			// Mathf.Clamp keeps the number between 1 and the member's max HP.
			party[i].currentHP = Mathf.Clamp(partyHP[i], 1, party[i].maxHP);
		}
	}
}
