using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// Remembers the current RUN: where the player is on the map, where they have
// been, which fight the Battle scene should start, the party's HP (it carries
// over from one map battle to the next), which member holds which artifact and
// which effects were placed into which frames. It is "static", so it survives
// scene changes (map -> battle -> map) and is forgotten when the game stops, when the party is defeated and Retry is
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

	// The party picked on the party select screen, in standing order (prefabs).
	// Empty = nobody picked yet, so the Party Data's default party is used.
	private static List<GameObject> chosenParty = new List<GameObject>();

	// Each party member's HP after the last won battle, in party order (member
	// 1, 2, 3, matching PartyData). Empty = no battle won yet, so everyone
	// starts with full HP.
	private static List<int> partyHP = new List<int>();

	// Each party member's artifacts, in party order: artifacts[0] = member 1's.
	// A "list of lists": the outer list has one inner list per member.
	private static List<List<Artifact>> artifacts = new List<List<Artifact>>();

	// Handed out when a member has no artifacts, so callers never get null.
	private static readonly List<Artifact> noArtifacts = new List<Artifact>();

	// The effects placed this run. placedEffects[member][frame] = the effect now
	// inside that frame of that member's deck.
	// A "Dictionary" looks things up by a key: here member position, then frame position.
	private static Dictionary<int, Dictionary<int, CardEffect>> placedEffects =
		new Dictionary<int, Dictionary<int, CardEffect>>();

	// Handed out when a member has no placed effects, so callers never get null.
	private static readonly Dictionary<int, CardEffect> noPlacedEffects = new Dictionary<int, CardEffect>();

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
		chosenParty.Clear();
		partyHP.Clear();
		artifacts.Clear();
		placedEffects.Clear();
		seenConversations.Clear();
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

	// ---------- WHO IS IN THE PARTY ----------

	// True once the player has picked a party this run.
	public static bool HasChosenParty => chosenParty.Count > 0;

	// Remembers the picked party (a copy of the list, in standing order).
	public static void SetParty(List<GameObject> party)
	{
		chosenParty = new List<GameObject>(party);
	}

	// The party prefabs to use: the picked party, or else the Party Data's
	// default party (Member Prefabs). Everything that counts party positions
	// (HP, artifacts, placed effects) goes by THIS list's order.
	public static List<GameObject> PartyPrefabs(PartyData data)
	{
		if (HasChosenParty)
			return chosenParty;

		return data != null ? data.memberPrefabs : new List<GameObject>();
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

	// Replaces the remembered HP of the whole party, in party order (used by
	// the rest room after healing).
	public static void SetPartyHP(List<int> hp)
	{
		partyHP = new List<int>(hp);
	}

	// ---------- REST ROOM CONVERSATIONS ----------

	// The conversations already played this run (so they aren't repeated).
	// A HashSet is a list that can't hold the same thing twice and is quick
	// to ask "is this in it?".
	private static HashSet<RestConversation> seenConversations = new HashSet<RestConversation>();

	public static bool HasSeen(RestConversation conversation)
	{
		return seenConversations.Contains(conversation);
	}

	public static void MarkSeen(RestConversation conversation)
	{
		if (conversation != null)
			seenConversations.Add(conversation);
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

	// ---------- PLACED EFFECTS ----------
	// Every run STARTS with the effects in the party's Deck Presets (Unit.BuildFrames
	// puts those in). Only the CHANGES made during the run are stored here: an
	// effect placed into a frame covers whatever was in that frame before, and
	// the old effect is gone for good. A placement is final: nothing here can
	// take an effect back out or move it.

	// One member's placed effects: frame position -> effect. Only READ it; use
	// PlaceEffect to add one.
	public static Dictionary<int, CardEffect> PlacedEffectsOf(int memberIndex)
	{
		Dictionary<int, CardEffect> effects;

		if (placedEffects.TryGetValue(memberIndex, out effects))
			return effects;

		return noPlacedEffects;
	}

	// Puts an effect into one frame of one member's deck. Whatever was in that
	// frame before (a preset effect or an earlier placed one) is destroyed.
	public static void PlaceEffect(int memberIndex, int frameIndex, CardEffect effect)
	{
		if (effect == null || memberIndex < 0 || frameIndex < 0)
			return;

		if (!placedEffects.ContainsKey(memberIndex))
			placedEffects[memberIndex] = new Dictionary<int, CardEffect>();

		placedEffects[memberIndex][frameIndex] = effect;
	}

	// Puts the placed effects into the party's decks (at the start of a map battle).
	public static void ApplyPlacedEffects(List<Unit> party)
	{
		for (int i = 0; i < party.Count; i++)
			party[i].SetPlacedEffects(PlacedEffectsOf(i));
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
