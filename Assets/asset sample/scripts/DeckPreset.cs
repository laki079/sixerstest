using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// A "deck" is just a list of card numbers, like {3,3,3,3,3,3}.
// This script lets you save a deck as its own file (an "asset") in your
// Project window, so you can reuse it on many units instead of retyping it.
//
// HOW TO USE IT
// Right-click in the Project window > Create > Battle > Deck Preset,
// fill in the Cards list, then drag the asset onto a unit's "Deck Preset" field.
//
// Examples:  {3,3,3,3,3,3}  six threes
//            {6,6,6,5,5,4}  glass cannon (strong but slow)
//            {1,1,1,2,2,3}  swarm (weak but fast)
// The deck can be any length, not just 6.

// This line adds the "Battle > Deck Preset" entry to Unity's Create menu.
[CreateAssetMenu(fileName = "NewDeck", menuName = "Battle/Deck Preset")]

// A ScriptableObject is a data container that lives as a file in your project.
// Unlike a MonoBehaviour, it is NOT attached to a GameObject in a scene.
public class DeckPreset : ScriptableObject
{
    // A List<int> is a resizable list of whole numbers.
    // "public" makes it show up in the Inspector so you can edit it there.
    // The { 1, 2, 3, 4, 5, 6 } is just the starting value for a new preset.
    public List<int> cards = new List<int> { 1, 2, 3, 4, 5, 6 };
}