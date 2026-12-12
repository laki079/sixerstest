using System.Collections.Generic;
using UnityEngine;

// =====================================================================
// WHAT THIS FILE IS
// DEV ONLY (remove before release). Remembers the TEST BATTLE set up in the
// developer options (see DevOptionsScreen): up to 3 enemies, each with an
// optional max HP, deck and behavior. While Active is true, the battle scene
// fights these enemies instead of a map fight (see BattleSystem.IsTest):
//   - the party is the run's party (edited decks and artifacts included), or
//     the default party with no run, always at FULL HP;
//   - nothing is saved, no rewards, and the run is never touched;
//   - the end screen offers 다시 하기 and 개발자 옵션으로.
// It is "static", like RunMemory, so it survives the scene change; the setup
// is kept until Play stops (or the game closes).
// =====================================================================

// One test enemy slot.
public class TestEnemy
{
	public GameObject prefab;       // which enemy
	public int maxHP;               // 0 = the prefab's own max HP
	public List<Card> deck;         // null = the prefab's own deck
	public EnemyBehavior behavior;  // null = the prefab's own behavior
}

public static class TestBattleMemory
{
	public const int MaxEnemies = 3;

	// True while a test battle is being fought (set by the developer options,
	// cleared when the developer options or the main menu open again).
	public static bool Active;

	// The enemy slots, in order. null = an empty slot.
	public static TestEnemy[] slots = new TestEnemy[MaxEnemies];

	// Runs every time Play is pressed (domain reload is off, see StageMemory).
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	static void ResetOnPlay()
	{
		Active = false;
		slots = new TestEnemy[MaxEnemies];
	}

	// The filled slots, in order (empty slots skipped).
	public static List<TestEnemy> Enemies()
	{
		List<TestEnemy> list = new List<TestEnemy>();
		foreach (TestEnemy enemy in slots)
		{
			if (enemy != null && enemy.prefab != null)
				list.Add(enemy);
		}
		return list;
	}
}
