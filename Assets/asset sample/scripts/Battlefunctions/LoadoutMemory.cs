using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// A tiny memory that is shared between scenes. The Loadout scene saves what the
// player chose into it, and the Battle scene reads it back out when the fight
// begins. It is kept through the next stage and the end screen's Loadout button,
// but Retry clears it (Retry starts the whole game over).
//
// "static" means there is exactly ONE of these, shared by the whole game, and it
// is NOT lost when a scene loads. It is forgotten when you stop the game.
public static class LoadoutMemory
{
	// Party slot number -> the effect chosen for each of that member's frames.
	// saved[1][3] = the effect of the second party member's 4th frame.
	private static Dictionary<int, List<CardEffect>> saved = new Dictionary<int, List<CardEffect>>();

	// Empties the memory every time the game starts (each press of Play).
	// Needed because this project has domain reload turned off in Enter Play
	// Mode Options, so static values would otherwise survive into the next Play.
	// (See StageMemory.ResetOnPlay for a longer explanation.)
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	static void ResetOnPlay()
	{
		Clear();
	}

	// Forgets every choice, so the Loadout scene starts from the Deck Presets
	// again. Used when the game starts and by the end screen's Retry.
	public static void Clear()
	{
		saved.Clear();
	}

	// Remembers everyone's choices. "allChoices" has one list per party member.
	public static void Save(List<List<CardEffect>> allChoices)
	{
		saved.Clear();

		for (int i = 0; i < allChoices.Count; i++)
			saved[i] = new List<CardEffect>(allChoices[i]);
	}

	// Looks up one party member's remembered choices. Returns false if there are none.
	// ("out" means the answer is handed back through the second input.)
	public static bool TryGet(int memberIndex, out List<CardEffect> effects)
	{
		return saved.TryGetValue(memberIndex, out effects);
	}

	// Puts the remembered choices onto the real party in the Battle scene.
	// Does nothing for anyone with no remembered choices, so they keep the
	// effects from their Deck Preset.
	public static void ApplyTo(List<Unit> party)
	{
		for (int i = 0; i < party.Count; i++)
		{
			List<CardEffect> effects;

			if (saved.TryGetValue(i, out effects))
				party[i].SetLoadout(effects);
		}
	}
}
