using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// =====================================================================
// WHAT THIS FILE IS
// The BASE for every card EFFECT. A card is a FRAME with a number, plus an
// optional effect inside it:
//   no effect (empty frame) = an attack that deals damage equal to the number.
//   an effect               = the effect happens instead, using the number as
//                             its STRENGTH (how much it heals, shields, how many
//                             rounds 강화 lasts, and so on).
// Either way the number is also the card's SPEED (lower goes first) and it
// clashes with other cards of the same number.
//
// Every effect is an ASSET made from one of the "kinds" (scripts) that inherit
// from this one: Heal, Shield, Damage Up, Damage Down, Refill Hand, Take Back,
// Party Heal or Shield, Taunt... A new kind = one new script file.
//
// SETTINGS EVERY EFFECT HAS (in the Inspector)
//   Card Name    shown on the card (Korean). Empty = the asset's file name.
//   Description  shown on rewards and tooltips.
//   Icon         optional picture on the card.
//   Color        the card's color in the hand.
//   Target       who the player aims it at: Enemy, Ally (any living ally,
//                yourself included) or Self (only yourself).
//   Uses Turn    ON  = it is the unit's one play for the round and happens at
//                      its number's speed, like any card.
//                OFF = a FREE card (party only): it happens RIGHT AWAY while the
//                      player is choosing, and the member still picks another
//                      card. Its number only sets the strength. Enemies always
//                      treat effects as ON.
//
// HOW TO MAKE ONE
// Right-click in the Project window > Create > Battle > Effect > (a kind),
// then fill in the settings above.
// =====================================================================

// Who an effect is aimed at. (An enum: a fixed list of choices, shown as a
// drop-down in the Inspector.)
public enum EffectTarget { Enemy, Ally, Self }

public abstract class CardEffect : ScriptableObject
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

	// The card's color in the hand and on the reward screen.
	public Color color = new Color(1f, 0.85f, 0.3f); // gold

	// Who the player aims it at (see the top of this file).
	public EffectTarget target = EffectTarget.Self;

	// Is it the unit's play for the round (on), or a free card (off)?
	public bool usesTurn = true;

	// How rare it is as a reward (see RewardPool): rarer = offered less often.
	public Rarity rarity = Rarity.Common;

	// A character's own signature card (연타, 피의 대가, 유혹, 즉시 보충, 속임수...):
	// it lives in that character's Deck Preset and is NEVER offered as a
	// battle reward, even if it is put in the Reward Pool or a fight's rewards.
	public bool characterSpecific = false;

	// Must the target still be standing when the card plays? Most effects:
	// yes (aimed at a fallen unit = it fails). An effect that hits everyone,
	// like 전체 공격, says no, so it still works if its clicked target fell.
	public virtual bool NeedsLivingTarget
	{
		get { return true; }
	}

	// True if the card is aimed at the user's OWN side (Ally or Self).
	public bool TargetsAllies
	{
		get { return target != EffectTarget.Enemy; }
	}

	// ---------- THE MOMENT ----------

	// What the effect does. A coroutine (IEnumerator), so it can wait for an
	// animation or for the player to click something.
	//   user     = who played the card
	//   target   = who it was aimed at (the user itself for Self effects)
	//   strength = how strong it is: the card's number, changed by artifacts
	//   played   = the card object that was played (so a kind can tell which
	//              frame of the deck it came from)
	//   battle   = the battle, for animations, the log and so on
	// "abstract" = every kind MUST write its own Play (there is no default).
	public abstract IEnumerator Play(Unit user, Unit target, int strength, Card played, BattleSystem battle);

	// ---------- HOW ENEMIES USE IT ----------
	// Enemies ask these two questions when they choose (see EnemyBehavior and
	// BattleSystem.ChooseTargetFor). A kind can answer them itself ("override");
	// the answers below are the defaults.

	// Is playing this effect worth it right now? (A Heal is not, when nobody on
	// the user's side is hurt.) Enemies skip cards that aren't, unless every
	// card they hold is useless. "virtual" = a kind MAY write its own.
	public virtual bool IsUsefulFor(Unit user, BattleSystem battle)
	{
		return true;
	}

	// Who an enemy should aim this effect at, out of "candidates" (the units it
	// is allowed to pick). null = no preference: the enemy's own Target
	// Strategy picks (see EnemyBehavior).
	public virtual Unit BestTargetFor(Unit user, List<Unit> candidates, BattleSystem battle)
	{
		return null;
	}
}
