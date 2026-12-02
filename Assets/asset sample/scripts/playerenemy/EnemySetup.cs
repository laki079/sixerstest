using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// An "enemy setup" is one stage's group of enemies, saved as its own file (an
// asset) like a Deck Preset. Battle System fights the setups in its Stages list
// one after another: win a stage and the victory screen offers the next one.
//
// HOW TO USE IT
// Right-click in the Project window > Create > Battle > Enemy Setup, give it a
// name, and add up to 3 enemies. For each enemy:
//   Prefab          which enemy prefab to spawn (its HP, name, sprite...)
//   Deck Preset     OPTIONAL. Gives this enemy a different deck in THIS setup
//                   only, for example {2,4,6,8}. Empty = the prefab's own deck.
//   Enemy Behavior  OPTIONAL. A different personality in this setup only.
//                   Empty = the prefab's own behavior.
// So the same prefab can show up in many setups with different card numbers.
// Then drag the setups, in order, into Battle System's "Stages" list.

// One enemy inside a setup.
// [System.Serializable] lets Unity show this small class in the Inspector.
[System.Serializable]
public class EnemySetupEntry
{
	public GameObject prefab;
	public DeckPreset deckPreset;
	public EnemyBehavior enemyBehavior;
}

// This line adds the "Battle > Enemy Setup" entry to Unity's Create menu.
[CreateAssetMenu(fileName = "NewEnemySetup", menuName = "Battle/Enemy Setup")]
public class EnemySetup : ScriptableObject
{
	// The stage's name, shown to the player at the start of the battle (Korean).
	public string setupName = "새 전투";

	// The enemies, in slot order: the first one goes in the first enemy slot.
	public List<EnemySetupEntry> enemies = new List<EnemySetupEntry>();

	// The artifacts this fight can give. After winning it on the map, up to 3
	// of these (that the party doesn't own yet) are offered, and the player
	// picks one. Empty = no reward. (The boss fight never gives one: the run ends.)
	public List<Artifact> rewards = new List<Artifact>();

	// Effects this fight can give (any kind: 치료, 방어, 리필, 도발...). They are
	// offered TOGETHER with the artifacts above: up to 3 rewards in total, picked
	// at random from both lists. A won effect is placed at once into one frame of
	// any party member, destroying the effect that was there. Unlike artifacts,
	// the party can win the same effect more than once (one frame per copy).
	// [FormerlySerializedAs] tells Unity this field used to be called
	// "specialCardRewards", so the lists you already filled in are kept.
	[UnityEngine.Serialization.FormerlySerializedAs("specialCardRewards")]
	public List<CardEffect> effectRewards = new List<CardEffect>();
}
