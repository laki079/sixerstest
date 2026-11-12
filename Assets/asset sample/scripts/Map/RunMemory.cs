using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// Remembers the current RUN: where the player is on the map, where they have
// been, and which fight the Battle scene should start. Like LoadoutMemory it is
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
}
