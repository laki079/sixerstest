using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// Remembers the current RUN: where the player is on the map, where they have
// been, which fight the Battle scene should start, the party's HP (it carries
// over from one map battle to the next), which member holds which artifact and
// which effects were placed into which frames. It is "static", so it survives
// scene changes (map -> battle -> map).
//
// SAVING: every change below ends with Changed(), which writes the whole run to
// the save file (see SaveSystem), so 이어하기 on the main menu can bring it back
// after the game was closed (ToSaveData / Restore). EndRun deletes the save when
// the run is over (defeat, or the boss beaten).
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

	// True once the current map battle is won (its reward and end screen may
	// still be showing). A save loaded now goes back to the map, not the fight.
	public static bool BattleWon { get; private set; }

	// True while the party is in the rest room (a save loaded now opens it again).
	public static bool InRest { get; private set; }

	// True once the run has ended (defeat or the boss beaten): nothing is saved
	// any more, so the deleted save doesn't come back. Reset clears it.
	private static bool runOver;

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

	// The NAMES of the rest conversations already played this run (so they
	// aren't repeated). Names, so they can go into the save file as text.
	// A HashSet is a list that can't hold the same thing twice and is quick
	// to ask "is this in it?".
	private static HashSet<string> seenConversations = new HashSet<string>();

	// Runs automatically every time the game starts (each press of Play), because
	// domain reload is off in this project (see StageMemory for the details).
	// (The save FILE is kept: the main menu's 이어하기 loads it.)
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	static void ResetOnPlay()
	{
		Reset();
	}

	// Forgets the whole run in memory: back below the bottom of the map.
	// (It does NOT delete the save file; see SaveSystem.Delete for that.)
	public static void Reset()
	{
		CurrentNode = -1;
		visited.Clear();
		BattleSetup = null;
		BattleIsFinal = false;
		BattleWon = false;
		InRest = false;
		runOver = false;
		chosenParty.Clear();
		partyHP.Clear();
		artifacts.Clear();
		placedEffects.Clear();
		seenConversations.Clear();
		deckOverrides.Clear();
	}

	// ---------- SAVING ----------

	// Called after every change: writes the run to the save file. Only a real
	// run is saved (a party was picked), so testing a battle on its own doesn't.
	static void Changed()
	{
		if (HasChosenParty && !runOver)
			SaveSystem.Save(ToSaveData());
	}

	// The run is over (defeat, or the boss beaten): delete the save, and save
	// nothing more until the next run starts.
	public static void EndRun()
	{
		runOver = true;
		SaveSystem.Delete();
	}

	// The whole run as save data (names instead of assets).
	public static RunSaveData ToSaveData()
	{
		RunSaveData data = new RunSaveData();
		data.currentNode = CurrentNode;
		data.visited = new List<int>(visited);
		data.inBattle = InMapBattle;
		data.battleIsFinal = BattleIsFinal;
		data.battleWon = BattleWon;
		data.inRest = InRest;

		foreach (GameObject prefab in chosenParty)
			data.party.Add(prefab != null ? prefab.name : "");

		data.partyHP = new List<int>(partyHP);

		for (int member = 0; member < artifacts.Count; member++)
		{
			foreach (Artifact artifact in artifacts[member])
				data.artifacts.Add(new SavedArtifact { member = member, name = artifact.name });
		}

		// "KeyValuePair" = one entry of a Dictionary: its Key and its Value.
		foreach (KeyValuePair<int, Dictionary<int, CardEffect>> member in placedEffects)
		{
			foreach (KeyValuePair<int, CardEffect> frame in member.Value)
				data.placedEffects.Add(new SavedEffect { member = member.Key, frame = frame.Key, name = frame.Value.name });
		}

		data.seenConversations = new List<string>(seenConversations);

		foreach (KeyValuePair<int, List<Card>> member in deckOverrides)
		{
			foreach (Card card in member.Value)
				data.deckCards.Add(new SavedDeckCard
				{
					member = member.Key,
					number = card.number,
					effect = card.effect != null ? card.effect.name : "",
				});
		}
		return data;
	}

	// Puts a loaded save back into memory. Names are turned back into assets
	// with "lookup"; the map gives the battle's Enemy Setup. Returns false if the
	// save can't be used (for example its characters no longer exist).
	public static bool Restore(RunSaveData data, MapData map, SaveLookup lookup)
	{
		Reset();

		foreach (string name in data.party)
		{
			GameObject prefab;
			if (lookup.characters.TryGetValue(name, out prefab))
				chosenParty.Add(prefab);
			else
				Debug.LogWarning("RunMemory: the saved character '" + name + "' wasn't found (is it in Party Data?).");
		}

		if (chosenParty.Count == 0 || chosenParty.Count != data.party.Count)
		{
			Reset();
			return false;
		}

		CurrentNode = (map != null && map.IsValidIndex(data.currentNode)) ? data.currentNode : -1;
		visited = new List<int>(data.visited);
		partyHP = new List<int>(data.partyHP);
		InRest = data.inRest;

		// The battle: the Enemy Setup of the node the party stands on. A battle
		// that was already WON is not loaded: the party is back on the map.
		if (data.inBattle && !data.battleWon && CurrentNode >= 0)
		{
			BattleSetup = map.nodes[CurrentNode].enemySetup;
			BattleIsFinal = data.battleIsFinal;
		}

		foreach (SavedArtifact saved in data.artifacts)
		{
			Artifact artifact;
			if (lookup.artifacts.TryGetValue(saved.name, out artifact))
			{
				while (artifacts.Count <= saved.member)
					artifacts.Add(new List<Artifact>());
				artifacts[saved.member].Add(artifact);
			}
			else
			{
				Debug.LogWarning("RunMemory: the saved artifact '" + saved.name + "' wasn't found (is it in the Reward Pool?).");
			}
		}

		foreach (SavedEffect saved in data.placedEffects)
		{
			CardEffect effect;
			if (lookup.effects.TryGetValue(saved.name, out effect))
			{
				if (!placedEffects.ContainsKey(saved.member))
					placedEffects[saved.member] = new Dictionary<int, CardEffect>();
				placedEffects[saved.member][saved.frame] = effect;
			}
			else
			{
				Debug.LogWarning("RunMemory: the saved effect '" + saved.name + "' wasn't found (is it in the Reward Pool?).");
			}
		}

		seenConversations = new HashSet<string>(data.seenConversations);

		// Dev-edited decks: the cards in deck order. An effect name that can't
		// be found becomes a plain attack (with a warning).
		foreach (SavedDeckCard saved in data.deckCards)
		{
			CardEffect effect = null;
			if (!string.IsNullOrEmpty(saved.effect) && !lookup.effects.TryGetValue(saved.effect, out effect))
				Debug.LogWarning("RunMemory: the saved effect '" + saved.effect + "' wasn't found, the card became an attack.");

			if (!deckOverrides.ContainsKey(saved.member))
				deckOverrides[saved.member] = new List<Card>();
			deckOverrides[saved.member].Add(new Card(saved.number, effect));
		}
		return true;
	}

	// ---------- THE MAP ----------

	// Steps onto a node.
	public static void MoveTo(int nodeIndex)
	{
		CurrentNode = nodeIndex;
		visited.Add(nodeIndex);
		Changed();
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
		BattleWon = false;
		Changed();
	}

	// The current map battle was just won.
	public static void MarkBattleWon()
	{
		BattleWon = true;
		Changed();
	}

	// The fight is over and the player goes back to the map.
	public static void FinishBattle()
	{
		BattleSetup = null;
		BattleIsFinal = false;
		BattleWon = false;
		Changed();
	}

	// The party walks into / out of the rest room.
	public static void EnterRest()
	{
		InRest = true;
		Changed();
	}

	public static void LeaveRest()
	{
		InRest = false;
		Changed();
	}

	// ---------- WHO IS IN THE PARTY ----------

	// True once the player has picked a party this run.
	public static bool HasChosenParty => chosenParty.Count > 0;

	// Remembers the picked party (a copy of the list, in standing order).
	public static void SetParty(List<GameObject> party)
	{
		chosenParty = new List<GameObject>(party);
		Changed();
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

		Changed();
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
		Changed();
	}

	// ---------- REST ROOM CONVERSATIONS ----------

	public static bool HasSeen(RestConversation conversation)
	{
		return conversation != null && seenConversations.Contains(conversation.name);
	}

	public static void MarkSeen(RestConversation conversation)
	{
		if (conversation != null)
		{
			seenConversations.Add(conversation.name);
			Changed();
		}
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

		Changed();
	}

	// DEV ONLY: takes an artifact away from one member (the developer options).
	// A max HP bonus is taken off their remembered HP again (never below 1).
	public static void RemoveArtifact(int memberIndex, Artifact artifact)
	{
		if (artifact == null || memberIndex < 0 || memberIndex >= artifacts.Count)
			return;

		if (!artifacts[memberIndex].Remove(artifact))
			return;

		int bonus = artifact.MaxHPBonus();
		if (bonus > 0 && memberIndex < partyHP.Count)
			partyHP[memberIndex] = Mathf.Max(1, partyHP[memberIndex] - bonus);

		Changed();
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

		// A member with a dev-edited deck gets it in that deck too (see below).
		List<Card> edited;
		if (deckOverrides.TryGetValue(memberIndex, out edited) && frameIndex < edited.Count)
			edited[frameIndex].effect = effect;

		Changed();
	}

	// Puts the placed effects (and any dev-edited deck) into the party's decks
	// (at the start of a map battle).
	public static void ApplyPlacedEffects(List<Unit> party)
	{
		for (int i = 0; i < party.Count; i++)
		{
			party[i].SetPlacedEffects(PlacedEffectsOf(i));
			party[i].SetDeckOverride(DeckOverrideOf(i));
		}
	}

	// ---------- DEV-EDITED DECKS (DEV ONLY) ----------
	// The developer options' card editor (see DevOptionsScreen) can change a
	// member's whole deck: numbers, effects, more or fewer cards. Such a member's
	// deck is kept here IN FULL, and it is used INSTEAD of their Deck Preset and
	// placed effects. The placed effects are still remembered, so "덱 되돌리기"
	// (ClearDeckOverride) goes back to the preset with the rewards in it.

	private static Dictionary<int, List<Card>> deckOverrides = new Dictionary<int, List<Card>>();

	// One member's edited deck, or null if it was never edited. Only READ it.
	public static List<Card> DeckOverrideOf(int memberIndex)
	{
		List<Card> deck;
		return deckOverrides.TryGetValue(memberIndex, out deck) ? deck : null;
	}

	// Replaces one member's deck (a copy is kept, at least one card).
	public static void SetDeckOverride(int memberIndex, List<Card> deck)
	{
		if (memberIndex < 0 || deck == null || deck.Count == 0)
			return;

		deckOverrides[memberIndex] = CopyDeck(deck);
		Changed();
	}

	// Forgets one member's edited deck: back to their preset + placed effects.
	public static void ClearDeckOverride(int memberIndex)
	{
		if (deckOverrides.Remove(memberIndex))
			Changed();
	}

	// One member's deck as it is right now, as fresh cards: the edited deck if
	// there is one, else the prefab's preset with the placed effects in it.
	public static List<Card> CurrentDeckOf(int memberIndex, Unit prefabUnit)
	{
		List<Card> edited = DeckOverrideOf(memberIndex);
		if (edited != null)
			return CopyDeck(edited);

		// BuildFrames only READS the prefab here; placed effects go in after.
		List<Card> frames = prefabUnit.BuildFrames();
		foreach (KeyValuePair<int, CardEffect> pair in PlacedEffectsOf(memberIndex))
		{
			if (pair.Key < frames.Count)
				frames[pair.Key].effect = pair.Value;
		}
		return frames;
	}

	static List<Card> CopyDeck(List<Card> deck)
	{
		List<Card> copy = new List<Card>();
		foreach (Card card in deck)
			copy.Add(new Card(card.number, card.effect));
		return copy;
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
