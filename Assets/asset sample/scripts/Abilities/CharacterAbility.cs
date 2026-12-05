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
//   DamageDealtMultiplier  multiplies the damage the owner's attacks deal
//   DamageTakenMultiplier  multiplies the damage the owner takes from attacks
//   ShownName              a name shown instead of the owner's name on the HUD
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
}
