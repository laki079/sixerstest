using System.Collections.Generic;
using System.IO;
using UnityEngine;

// =====================================================================
// WHAT THIS FILE IS
// The SAVE FILE for the run in progress (one save, roguelike style). RunMemory
// calls Save every time the run changes (a node entered, HP saved, an artifact
// won...), so the file is always up to date and nothing has to "remember to
// save". The main menu's 이어하기 loads it. When the run ends (defeat, or the
// boss beaten) the file is deleted.
//
// WHERE IT IS
// Application.persistentDataPath + "/run_save.json". On Windows that is
// C:\Users\<you>\AppData\LocalLow\<Company Name>\<Product Name>\. It is a
// plain text file (JSON), so you can open it in a text editor to look.
// Delete it to throw the run away.
//
// HOW ASSETS ARE SAVED
// A file can't hold a prefab or an asset, only text and numbers. So the save
// holds their NAMES (the file names in the Project window), and loading looks
// each name up again in the lists the menu knows about (see SaveLookup):
// the Party Data, the Reward Pool and the Map's Enemy Setups. Renaming an
// artifact, effect or character asset breaks old saves for that item.
// =====================================================================
public static class SaveSystem
{
	// Change this when the save layout changes, so old files can be told apart.
	public const int Version = 1;

	public static string FilePath
	{
		get { return Path.Combine(Application.persistentDataPath, "run_save.json"); }
	}

	// True if there is a run to continue.
	public static bool HasSave()
	{
		return File.Exists(FilePath);
	}

	// Writes the data to the file. It writes to a second file first and then
	// copies it over, so a crash halfway never leaves a broken save behind.
	// ("try ... catch" = if anything goes wrong inside, run the catch part
	// instead of stopping the game with an error.)
	public static void Save(RunSaveData data)
	{
		try
		{
			// JsonUtility turns a [System.Serializable] class into text (JSON).
			// "true" = with line breaks, so it is readable.
			string json = JsonUtility.ToJson(data, true);
			string temp = FilePath + ".tmp";
			File.WriteAllText(temp, json);
			File.Copy(temp, FilePath, true); // true = replace the old file
			File.Delete(temp);
		}
		catch (System.Exception e)
		{
			Debug.LogWarning("SaveSystem: could not save the run. " + e.Message);
		}
	}

	// Reads the file. null if there is none or it can't be read.
	public static RunSaveData Load()
	{
		if (!HasSave())
			return null;

		try
		{
			RunSaveData data = JsonUtility.FromJson<RunSaveData>(File.ReadAllText(FilePath));
			if (data == null || data.version != Version)
			{
				Debug.LogWarning("SaveSystem: the save file is from another version of the game.");
				return null;
			}
			return data;
		}
		catch (System.Exception e)
		{
			Debug.LogWarning("SaveSystem: could not read the save file. " + e.Message);
			return null;
		}
	}

	// Throws the save away (the run is over, or a new one is starting).
	public static void Delete()
	{
		try
		{
			if (HasSave())
				File.Delete(FilePath);
		}
		catch (System.Exception e)
		{
			Debug.LogWarning("SaveSystem: could not delete the save file. " + e.Message);
		}
	}
}

// Everything in the save file. [System.Serializable] lets JsonUtility write it.
// (JsonUtility can't write a list inside a list or a Dictionary, so artifacts
// and placed effects are saved as flat lists of small entries.)
[System.Serializable]
public class RunSaveData
{
	public int version = SaveSystem.Version;

	public int currentNode = -1;
	public List<int> visited = new List<int>();

	// Where the run was: in a battle (restarted from its beginning), a battle
	// already won (back to the map), or in the rest room (it opens again).
	public bool inBattle;
	public bool battleIsFinal;
	public bool battleWon;
	public bool inRest;

	public List<string> party = new List<string>();   // character prefab names, in order
	public List<int> partyHP = new List<int>();
	public List<SavedArtifact> artifacts = new List<SavedArtifact>();
	public List<SavedEffect> placedEffects = new List<SavedEffect>();
	public List<string> seenConversations = new List<string>();

	// DEV ONLY: decks changed in the developer options, every card in deck order.
	// (An older save without this simply has an empty list.)
	public List<SavedDeckCard> deckCards = new List<SavedDeckCard>();
}

[System.Serializable]
public class SavedDeckCard
{
	public int member;
	public int number;
	public string effect; // "" = a plain attack
}

[System.Serializable]
public class SavedArtifact
{
	public int member;
	public string name;
}

[System.Serializable]
public class SavedEffect
{
	public int member;
	public int frame;
	public string name;
}

// Finds assets again by name when a save is loaded. Built from the lists the
// main menu has: every character in the Party Data, every artifact and effect
// in the Reward Pool, and the rewards of every Enemy Setup on the Map.
public class SaveLookup
{
	public Dictionary<string, GameObject> characters = new Dictionary<string, GameObject>();
	public Dictionary<string, Artifact> artifacts = new Dictionary<string, Artifact>();
	public Dictionary<string, CardEffect> effects = new Dictionary<string, CardEffect>();

	public SaveLookup(PartyData party, MapData map, RewardPool pool)
	{
		if (party != null)
		{
			foreach (GameObject p in party.roster) AddCharacter(p);
			foreach (GameObject p in party.memberPrefabs) AddCharacter(p);
		}

		if (pool != null)
		{
			foreach (Artifact a in pool.artifacts) AddArtifact(a);
			foreach (CardEffect e in pool.effects) AddEffect(e);
		}

		if (map != null)
		{
			foreach (MapNode node in map.nodes)
			{
				if (node.enemySetup == null)
					continue;
				foreach (Artifact a in node.enemySetup.rewards) AddArtifact(a);
				foreach (CardEffect e in node.enemySetup.effectRewards) AddEffect(e);

				// The enemies' own deck effects too (the developer options can put
				// them into a party member's edited deck, e.g. 꽃잎 칼날): the
				// setup's Deck Preset override, else the enemy prefab's own deck.
				foreach (EnemySetupEntry entry in node.enemySetup.enemies)
				{
					AddDeckEffects(entry.deckPreset);
					Unit enemy = entry.prefab != null ? entry.prefab.GetComponent<Unit>() : null;
					if (enemy != null)
						AddDeckEffects(enemy.deckPreset);
				}
			}
		}
	}

	void AddDeckEffects(DeckPreset deck)
	{
		if (deck == null)
			return;
		foreach (Card card in deck.effectCards)
			AddEffect(card.effect);
	}

	void AddCharacter(GameObject p)
	{
		if (p == null)
			return;
		characters[p.name] = p;

		// The effects in the character's own Deck Preset (dev-edited decks may
		// hold them, and the developer options list them).
		Unit unit = p.GetComponent<Unit>();
		if (unit != null && unit.deckPreset != null)
		{
			foreach (Card card in unit.deckPreset.effectCards)
				AddEffect(card.effect);
		}
	}
	void AddArtifact(Artifact a) { if (a != null) artifacts[a.name] = a; }
	void AddEffect(CardEffect e) { if (e != null) effects[e.name] = e; }
}
