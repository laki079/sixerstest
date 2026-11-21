using UnityEngine;

// WHAT THIS FILE IS
// An artifact kind that makes some cards stronger or weaker. Three settings
// decide which cards and by how much:
//   Whose Cards   Holder  = only the holder's own cards
//                 Allies  = every party member's cards (the holder too)
//                 Enemies = every enemy's cards
//   Numbers       All, Even (2, 4, 6...) or Odd (1, 3, 5...)
//   Amount        added to the card's strength; negative = weaker
// "Strength" is what the card does: damage for an attack, HP for a heal,
// shield for a shield, rounds for 강화/약화. The card's SPEED (its place in the
// order) and the same-number clash check are NOT changed.
// A card's strength never goes below 0.
//
// Examples:
//   "My even cards +1":       Holder,  Even, +1
//   "Enemy even cards -1":    Enemies, Even, -1
[CreateAssetMenu(fileName = "NewCardStrength", menuName = "Battle/Artifact/Card Strength")]
public class CardStrengthArtifact : Artifact
{
	// The choices for "Whose Cards". An enum inside the class: it shows as a
	// drop-down in the Inspector.
	public enum Owner { Holder, Allies, Enemies }

	// The choices for "Numbers".
	public enum NumberKind { All, Even, Odd }

	public Owner whoseCards = Owner.Holder;
	public NumberKind numbers = NumberKind.Even;
	public int amount = 1;

	public override int ModifyCardStrength(Unit holder, Unit cardOwner, bool ownerIsEnemy, Card card, int strength)
	{
		if (!OwnerMatches(holder, cardOwner, ownerIsEnemy))
			return strength;

		if (!NumberMatches(card.number))
			return strength;

		return strength + amount;
	}

	// Is this card played by someone the artifact cares about?
	bool OwnerMatches(Unit holder, Unit cardOwner, bool ownerIsEnemy)
	{
		switch (whoseCards)
		{
			case Owner.Holder:
				return cardOwner == holder;

			case Owner.Allies:
				return !ownerIsEnemy;

			case Owner.Enemies:
			default:
				return ownerIsEnemy;
		}
	}

	// Does the card's number fit? "%" is the remainder after dividing:
	// number % 2 is 0 for even numbers and 1 for odd ones.
	bool NumberMatches(int number)
	{
		switch (numbers)
		{
			case NumberKind.Even:
				return number % 2 == 0;

			case NumberKind.Odd:
				return number % 2 != 0;

			case NumberKind.All:
			default:
				return true;
		}
	}
}
