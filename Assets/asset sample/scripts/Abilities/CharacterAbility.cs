using System.Collections;
using UnityEngine;

// =====================================================================
// WHAT THIS FILE IS
// The BASE for every character's special ability. Unlike an artifact (won
// on the map, can change hands), an ability belongs to the character: it is
// set on the character's prefab (Unit > Ability) and is always there, in
// every battle, map or not. Enemies can have one too.
//
// It works like Artifact.cs: this class lists the "moments" an ability can
// react to, as methods that do nothing by default. Each kind of ability is
// its own small script that fills in only the moments it needs:
//   OnRoundStart           runs when each round's card picking begins
//   OnAttackHit            runs after one of the owner's attacks hits a unit
//   BonusDamage            flat extra damage for any attack (anyone's)
//   IgnoresClash           can the owner's card ignore a same-number clash?
//   DamageDealtMultiplier  multiplies the damage the owner's attacks deal
//   DamageTakenMultiplier  multiplies the damage the owner takes from attacks
//   ShownName              a name shown instead of the owner's name on the HUD
//   OnUnitKnockedOut       runs when any unit is knocked out (even if the owner is down)
//
// So far every ability is PASSIVE (always on). Active abilities (a button the
// player presses) are planned; they will get their own moment here.
//
// IMPORTANT: one ability asset can sit on several units (for example many
// enemies), so an ability must NOT remember things in its own fields during a
// battle. Work things out from what you are given (like the round number).
//
// HOW TO MAKE ONE
// Right-click in the Project window > Create > Battle > Ability > (a kind),
// fill it in, then drag it into the Ability field of a character's Unit.
// =====================================================================
public abstract class CharacterAbility : ScriptableObject
{
	// What the player sees (Korean).
	public string abilityName = "새 능력";

	[TextArea]
	public string description = "";

	// ---------- THE MOMENTS ----------
	// Only called while the owner is still standing.

	// Runs at the start of every round, before anyone picks a card.
	//   owner = the unit with this ability
	//   round = 1 for the first round of the battle, then 2, 3...
	public virtual void OnRoundStart(Unit owner, int round, BattleSystem battle)
	{
	}

	// Runs right after one of the owner's ATTACK cards hits a unit (even if a
	// shield blocked all of it). A clashed (whiffed) card never hits.
	//   target = the unit that was hit (it may have just been knocked out)
	public virtual void OnAttackHit(Unit owner, Unit target, BattleSystem battle)
	{
	}

	// Extra damage (a flat number, added after 강화/약화 and the multipliers
	// below) when "attacker" hits "defender". Asked of EVERY unit's ability for
	// every attack, so it can also help the owner's teammates (사냥꾼).
	public virtual int BonusDamage(Unit owner, Unit attacker, Unit defender, BattleSystem battle)
	{
		return 0;
	}

	// Asked when the owner's card has the same number as another card (a
	// clash). Return true and the owner's card is NOT cancelled by it (the
	// other card still is). Checked just before that number's cards play, so
	// HP lost earlier in the same round counts.
	//   other = the unit that played the other card
	public virtual bool IgnoresClash(Unit owner, Unit other, BattleSystem battle)
	{
		return false;
	}

	// The owner's attacks deal this many times their damage (1 = unchanged).
	public virtual float DamageDealtMultiplier(Unit owner, int round)
	{
		return 1f;
	}

	// The owner takes this many times the damage of attacks (1 = unchanged).
	public virtual float DamageTakenMultiplier(Unit owner, int round)
	{
		return 1f;
	}

	// A name shown INSTEAD of the owner's name on their HUD (for example the
	// current form), already colored with rich-text tags if you like.
	// "" = keep the normal name.
	public virtual string ShownName(Unit owner, int round)
	{
		return "";
	}

	// Runs right after ANY unit is knocked out (after its fall is shown), and
	// unlike the other moments ALSO while the owner is down. It is a coroutine
	// (IEnumerator, see Artifact.cs) so it can play animations. It may bring
	// "fallen" back (see ResurrectAbility); the battle only checks for a win or
	// a loss after this has run.
	//   fallen = the unit that was just knocked out (it may be the owner)
	public virtual IEnumerator OnUnitKnockedOut(Unit owner, Unit fallen, BattleSystem battle)
	{
		yield break; // "do nothing" for a coroutine
	}
}
