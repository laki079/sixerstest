using System.Collections;
using UnityEngine;

// =====================================================================
// WHAT THIS FILE IS
// The BASE for every special card. A special card takes one of the places in
// a party member's deck, like a normal frame, but it has NO number. It never
// clashes with other cards (it has no number to clash with), and it is spent
// when played and comes back when the hand refills, like any card.
// Its effect is something a normal card can't do.
// Only party members use special cards (the enemy AI doesn't know them).
//
// TWO WAYS A SPECIAL CARD CAN WORK (the "Uses Turn" checkbox on each asset):
//   off  A FREE card. It happens RIGHT AWAY while the player is choosing,
//        and then the member still picks a normal card.
//   on   It IS the member's play for the round. It happens when the round
//        starts, in party order: before the enemies choose their cards, and
//        before card 1.
// Either way the card does the same thing (its Play method); the checkbox
// only decides WHEN, and whether the member still gets a normal card.
//
// HOW SPECIAL CARDS ARE BUILT (the same idea as Artifact)
// Each kind of special card is its own small script that inherits from this
// one and fills in Play. A new kind = one new script file.
// A kind can pick its own starting value for Uses Turn in a "constructor" (a
// method with the class's own name, see RefillHandCard). That is only the
// value a NEW asset starts with; each asset can then be changed in the Inspector.
//
// HOW TO MAKE ONE
// Right-click in the Project window > Create > Battle > Special Card > (a kind),
// then fill in the name and description.
// =====================================================================
public abstract class SpecialCard : ScriptableObject
{
	// What the player sees (Korean). Leave it empty to use the asset's file
	// name instead. Other scripts should read DisplayName, not this.
	public string cardName = "";

	// The name to show: Card Name, or the asset's file name ("name") if Card
	// Name is empty or still the old default "특수 카드".
	public string DisplayName
	{
		get
		{
			if (string.IsNullOrEmpty(cardName) || cardName == "특수 카드")
				return name;
			return cardName;
		}
	}

	// [TextArea] gives a bigger, multi-line box in the Inspector.
	[TextArea]
	public string description = "";

	// Optional picture, shown on the card in the hand and on the map.
	public Sprite icon;

	// Does playing this card use up the member's play for the round?
	// Off = a free card that happens right away. (See the top of this file.)
	public bool usesTurn = true;

	// ---------- THE MOMENT ----------

	// What the card does. Runs right away (Uses Turn off) or when the round
	// starts (Uses Turn on). It is a coroutine (IEnumerator), so it can wait,
	// for example for an animation or for the player to click something.
	//   user   = the party member who played it
	//   played = the card object that was played (so a kind can tell which
	//            frame of the deck it came from)
	//   battle = the battle, for things like writing to the log
	// "abstract" = every kind MUST write its own Play (there is no default).
	public abstract IEnumerator Play(Unit user, Card played, BattleSystem battle);
}
