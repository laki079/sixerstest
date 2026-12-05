using System.Collections.Generic;
using UnityEngine;

// WHAT THIS FILE IS
// A "deck" is a list of card FRAMES. This script lets you save a deck as its own
// file (an "asset") in your Project window, so you can reuse it on many units
// instead of retyping it.
//
// HOW TO USE IT
// Right-click in the Project window > Create > Battle > Deck Preset,
// fill in the lists, then drag the asset onto a unit's "Deck Preset" field.
//
// THE TWO LISTS
//   Cards          Empty frames, just numbers. {6,6,6,5,5,4} = glass cannon.
//                  An empty frame attacks for damage equal to its number.
//   Effect Cards   Frames that START with an effect inside: a Number and an
//                  Effect asset (see Effects/CardEffect.cs). Its strength is
//                  its number. An entry with no Effect is just an attack.
// A unit's deck is both lists together. The deck can be any length.
//
// FOR PARTY MEMBERS on the map, these are the effects the run STARTS with.
// Effects won later are placed into frames on top of them. For ENEMIES this is
// where you decide what is inside their frames.
//
// Example: Cards {1,2,3,4,5}  +  Effect Cards [ number 4, a Heal effect ]
//          = six frames: five empty ones, and a "4" that heals 4.

// This line adds the "Battle > Deck Preset" entry to Unity's Create menu.
[CreateAssetMenu(fileName = "NewDeck", menuName = "Battle/Deck Preset")]

// A ScriptableObject is a data container that lives as a file in your project.
// Unlike a MonoBehaviour, it is NOT attached to a GameObject in a scene.
public class DeckPreset : ScriptableObject
{
    // Empty frames. A List<int> is a resizable list of whole numbers.
    // "public" makes it show up in the Inspector so you can edit it there.
    public List<int> cards = new List<int> { 1, 2, 3, 4, 5, 6 };

    // Frames that start with an effect. Starts empty.
    // Set each entry's Number and Effect in the Inspector.
    // [FormerlySerializedAs] tells Unity this list used to be called
    // "specialCards", so presets you already filled in keep their frames.
    [UnityEngine.Serialization.FormerlySerializedAs("specialCards")]
    public List<Card> effectCards = new List<Card>();
}