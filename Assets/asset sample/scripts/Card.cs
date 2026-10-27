using UnityEngine;

// WHAT THIS FILE IS
// A "card" is now a real object instead of a plain number. It still has a
// number (which decides how FAST it is), but it also has an effect, so a deck
// can hold cards that do more than damage.
//
// THE CARD TYPES
//   Attack  Deals damage equal to the card's number. (This is every normal card.)
//   Heal    Restores "amount" HP to a living ally INSTEAD of dealing damage.
//           Its number still decides when it happens: a low-number heal
//           lands before the enemy's attacks, a high-number heal after them.
//
// To add another effect later (like Shield), add a name to CardEffect and
// handle it in BattleSystem.

public enum CardEffect
{
	Attack,   // deals damage equal to the number
	Heal      // restores "amount" HP to the target instead
}

// [System.Serializable] lets Unity show a Card in the Inspector, so you can
// fill in special cards by hand inside a Deck Preset.
[System.Serializable]
public class Card
{
	// The number on the card. Lower = faster. Also the damage of an Attack.
	public int number;

	// What the card does.
	public CardEffect effect = CardEffect.Heal;

	// How much a Heal restores. Ignored for Attack cards.
	public int amount = 3;

	// Unity needs a constructor with no inputs to create cards from the Inspector.
	// Note: these two defaults (Heal, 3) are what a NEW entry in a Deck Preset's
	// "Special Cards" list starts with. Change them there as you like.
	public Card() { }

	// A normal attack card, like the ones in a plain 1-6 deck.
	public Card(int number)
	{
		this.number = number;
		this.effect = CardEffect.Attack;
		this.amount = 0;
	}

	// A card with a specific effect.
	public Card(int number, CardEffect effect, int amount)
	{
		this.number = number;
		this.effect = effect;
		this.amount = amount;
	}

	// The text shown on the card's button.
	// An attack just shows its number ("3"); a heal shows "3 +5" (number, then
	// how much it heals). Edit this one property to change how every card looks.
	public string Label
	{
		get
		{
			if (effect == CardEffect.Heal)
				return number + " +" + amount;

			return number.ToString();
		}
	}
}
