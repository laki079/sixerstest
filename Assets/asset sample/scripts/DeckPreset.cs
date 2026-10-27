using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// A "deck" is a list of cards. This script lets you save a deck as its own
// file (an "asset") in your Project window, so you can reuse it on many units
// instead of retyping it.
//
// HOW TO USE IT
// Right-click in the Project window > Create > Battle > Deck Preset,
// fill in the lists, then drag the asset onto a unit's "Deck Preset" field.
//
// THE TWO LISTS
//   Cards          Plain attack cards, just numbers.  {6,6,6,5,5,4} = glass cannon
//   Special Cards  Cards with an effect: a number, an Effect (Attack or Heal)
//                  and, for a Heal, how much it restores (Amount).
// A unit's deck is both lists together. The deck can be any length.
//
// Example: Cards {1,2,3,4,5}  +  Special Cards [ number 4, Heal, amount 6 ]
//          = six cards, five attacks and one "4" that heals 6.

// This line adds the "Battle > Deck Preset" entry to Unity's Create menu.
[CreateAssetMenu(fileName = "NewDeck", menuName = "Battle/Deck Preset")]

// A ScriptableObject is a data container that lives as a file in your project.
// Unlike a MonoBehaviour, it is NOT attached to a GameObject in a scene.
public class DeckPreset : ScriptableObject
{
    // Plain attack cards. A List<int> is a resizable list of whole numbers.
    // "public" makes it show up in the Inspector so you can edit it there.
    public List<int> cards = new List<int> { 1, 2, 3, 4, 5, 6 };

    // Cards with effects. Starts empty, so existing presets behave exactly as before.
    // Set each entry's Effect to Heal (or Attack) and its Amount in the Inspector.
    public List<Card> specialCards = new List<Card>();
}