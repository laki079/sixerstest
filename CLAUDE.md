# Turn-based card battle game (Unity)

A turn-based battle game: a party of 3 vs up to 3 enemies. Every unit plays one numbered card per
round, all cards are revealed together, and they resolve from the lowest number to the highest.
The developer is learning Unity and C# while building it, so this file also records HOW to work.

## How to work with me (read first)
- Go in small steps and explain what you change and why, in plain language. Ask before large refactors.
- I write in English. All text the PLAYER sees (dialogue, battle log, UI labels) is in Korean.
- You cannot run Unity or see the Editor. After any code change, list the Editor steps I must do
  (components to add, Inspector fields to fill, scene objects) and ask for Console errors or screenshots.
- Never change the Unity version, `Packages/`, `ProjectSettings/` or `Library/`. Do not run `git commit`
  or `git push` unless I ask (I use GitHub Desktop).
- Match the existing code style: tab indentation, Inspector-friendly `public` fields, and learner-friendly
  English comments (a "WHAT THIS FILE IS" header, and a short explanation the first time a Unity/C#
  idea appears). Keep comments in English only. A Korean-commented copy of the scripts was made once
  and is OUT OF DATE. Do not maintain it. It will be regenerated at the very end of the project.

## Project facts
- Unity 6000.6.0f1 (see `ProjectSettings/ProjectVersion.txt`). 2D, Universal 2D template, legacy `UnityEngine.UI`
  (`Text`, `Image`, `Button`). NOT TextMeshPro.
- Moving to the 6000.3 LTS line was discussed and postponed. Unity does not support downgrading in place.
- Scripts live in `Assets/asset sample/scripts/`, in subfolders: `Battlefunctions/` (BattleSystem,
  BattleHUD, BattleAnimator, EndScreen, LoadoutScene, LoadoutMemory), `Card/` (Card, CardView, Deck,
  DeckPreset, HandDisplay, PointerInput, TargetArrow) and `playerenemy/` (Unit, EnemyBehavior,
  EnemySetup, PartyData, StageMemory) and `Map/` (MapData, MapScreen, RunMemory). Scenes: `MapScene`
  (where the game starts), `SampleScene` (battle), `LoadoutScene`. All must be in File > Build Profiles >
  Scene List, with MapScene first.
- Game resolution is locked to 16:9 (reference 1920x1080). Fullscreen letterboxing is postponed.
- The project's Korean font is `Assets/asset sample/Fonts/NanumSquareRoundB.ttf` (Nanum, SIL OFL).
  `Orange kid.ttf` has no Korean.
- Content folders in `Assets/asset sample/`: `Decks/`, `EnemyBehavior/`, `Stages/` (Enemy Setups),
  `Articacts/` (artifact assets + icons; the folder name is spelled that way), `NewMap.asset`, `MyParty.asset`.
- SampleScene's Battle System has NO Enemy Prefabs and NO Stages, so battles only work when started
  from the map (pressing Play in SampleScene alone stops with "need at least one player and one enemy").
- `Deck.cs` is a leftover from an early attempt. Check it before relying on it.

## Game rules (the source of truth)
- A card is a FRAME with a number 1-6 (decks can use other numbers). The number is both its SPEED
  (lower resolves first) and its STRENGTH.
- The frame's effect decides what the strength does: `Attack` (empty frame) deals damage = number;
  `Heal` restores HP = number to a living ally; `Shield` gives a shield = number to a living ally;
  `DamageUp` (강화) makes an ally's attacks deal x1.5 and `DamageDown` (약화) makes an enemy's attacks
  deal x0.5, each for `number` rounds (the round it is played counts). Both on one unit = x0.75.
  Damage rounds half up. Replaying keeps the longer duration (no adding). Multipliers live on `BattleSystem`.
  New `CardEffect` values must go at the END of the enum (Unity saves enums by position).
- Shields soak up damage before HP, stack with each other, and ALL expire at the end of every round.
- Same number: if two or more cards (either team, even teammates) share a number, ALL of them whiff
  (do nothing) but are still spent.
- A card is spent the moment it is chosen. A hand is the whole deck; when it empties it refills instantly.
- Resolution: sort every chosen card by number ascending. A unit knocked out earlier in the round does not
  act. An action aimed at a unit already down fizzles.
- Party members pick CARD FIRST, then a target (click or drag): enemies for Attack, allies (including
  self) for Heal/Shield. Enemies choose after the party has committed: card first, then a target.
- Before a fight the player sets each frame's effect on the Loadout scene. Choices persist through
  scene changes via `LoadoutMemory` (in memory only, forgotten when the game stops).
- MAP (the main game flow): the game starts on `MapScene`. A hand-made `MapData` asset holds nodes in
  rows (row 0 at the bottom). At the start any row-0 node can be entered; after that only the current
  node's `nextNodes`. Node types: `Battle` (fights its Enemy Setup; a win returns to the map), `Empty`
  (placeholder, nothing happens yet; lore rooms and card upgrades will come) and `Loadout` (정비: opens
  the Loadout scene, whose button then says "지도로" and returns to the map). On the map, the loadout can
  ONLY be changed at Loadout nodes. A battle node with no
  next nodes is the boss: winning it clears the run. Defeat or Retry = ALL progress lost, back to the
  start of the map (like stopping and pressing Play). `RunMemory` holds the run.
- Party HP carries over between map battles (saved by party position on a WIN, put back when the next
  map battle starts). A member knocked out in a won battle comes back with 1 HP. Battles NOT started
  from the map always start at full HP.
- Stages (older, fallback when a battle is NOT started from the map, e.g. Play in SampleScene to test):
  `BattleSystem.stages` are fought in order; a win offers "다음 전투".
- Enemies have no loadout. Their frames come from their Deck Preset.

## Scripts
- `BattleSystem` - the battle state machine (START/SELECTION/RESOLVE/WON/LOST), spawning into slots,
  selection flow, `ResolveRound`, Apply* methods, `ClearAllShields`, `EndBattle`.
- `Unit` - stats, deck/hand (`BuildFrames`, `SetLoadout`, `ChooseCard`), shield, `TakeDamage`, `Heal`.
- `Card` - `CardEffect` enum (Attack, Heal, Shield), the `Card` class, `CardEffectInfo` (names and colors).
  To add an effect: extend the enum and `CardEffectInfo`, handle it in `BattleSystem`, add a hand
  caption/color in `HandDisplay`, and add animation/HUD pieces if it needs them.
- `DeckPreset` (ScriptableObject) - `cards` (empty frames) and `specialCards` (frames starting with an effect).
- `PartyData` (ScriptableObject) - the party's prefabs, shared by the Battle and Loadout scenes.
- `LoadoutScene` / `LoadoutMemory` - the Loadout scene UI (built by code) and the cross-scene memory.
- `EnemyBehavior` (ScriptableObject) - enemy personalities: card strategy (Random, Highest, LowWhenHurt,
  MatchPartyCard) and target strategy (Random, LowestHP), plus a `canSeePartyCards` switch.
- `BattleHUD` - per-unit panel (name, level, HP, shield text, highlight colors, target picking).
- `HandDisplay`, `CardView`, `TargetArrow`, `PointerInput` - the fanned hand, hover/click/drag play,
  and the curved target arrow.
- `BattleAnimator` - code-made animations: attack lunge, heal, shield, clash, death.
- `EndScreen` - victory/defeat panel with Retry, an optional "change loadout" button, and an optional
  "다음 전투" (next stage) button shown after a win when another stage is left.
- `EnemySetup` (ScriptableObject) - one stage's enemies: per entry a prefab plus optional Deck Preset and
  Enemy Behavior overrides. `BattleSystem.stages` lists them in order (used instead of `enemyPrefabs`).
- `StageMemory` - static current stage number for the Stages fallback.
- `MapData` (ScriptableObject) - the hand-made map: `MapNodeType` (Battle, Empty, Loadout; add new types
  at the END), `MapNode` (type, enemySetup, row, column, nextNodes by list index).
- `MapScreen` - the Map scene UI (built by code like LoadoutScene): nodes, lines, clicking, and the
  party's HP in the top-left (needs `partyData`; reads names/max HP from the prefabs, HP from RunMemory).
- `RunMemory` - static run state: current node, visited nodes, the battle to start (`BattleSetup`,
  `BattleIsFinal`, `InMapBattle`), party HP (`SavePartyHP`, `ApplyPartyHP`), and `AtLoadoutNode`
  (Loadout scene opened from the map). EndScreen's "지도로" button returns to the map.

## Gotchas learned the hard way
- Read the mouse ONLY through `PointerInput`. It works with the old Input Manager and the new Input
  System. Calling `UnityEngine.Input` directly can throw errors.
- Use current Unity 6 APIs (for example `FindAnyObjectByType`, not `FindObjectOfType` or
  `FindFirstObjectByType`). The built-in font is `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")`
  and it has NO Korean glyphs, so pass in the project's Korean font.
- The main Canvas is probably Screen Space - Camera, so sprites can draw OVER UI unless the Canvas's
  Order in Layer is higher than the sprites'.
- `HandDisplay` moves its container to the bottom-centre of the root Canvas at runtime and disables
  any Layout Group on it. Hover and lift distances are RATIOS of the card size, scaled by `handScale`.
- Components already in a scene keep their saved Inspector values. A changed code default does not
  update them. Tell me which numbers to type.
- Party order matters: `LoadoutMemory` saves by position (member 1, 2, 3), matching `PartyData` order.
- `LoadScene` by name only works for scenes in the Build Profiles list.
- Enter Play Mode Options are ON with domain reload OFF, so `static` values survive between Play
  sessions in the Editor. Every static memory (`LoadoutMemory`, `StageMemory`) must reset itself in a
  `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` method.

## Artifacts (agreed design)
- Passive items, each held by ONE party member, kept for the run, lost on defeat/Retry (`RunMemory`).
  They keep working while the holder is knocked out. Only map battles use them.
- Built to grow: `Artifact` (abstract ScriptableObject in `scripts/Artifacts/`) has "moment" methods
  (`MaxHPBonus`, `OnBattleStart`, `IgnoresClash`, `OnBattleWon`, `ModifyCardStrength`); each kind is one subclass script with
  its own Create menu entry (Battle > Artifact > ...). A new kind = a new script; add a moment to
  `Artifact` only if no existing one fits. Kinds so far: HealAfterWin, MaxHP, NoEnemyWhiff, CardStrength (whose cards: Holder/Allies/Enemies; numbers: All/Even/Odd; amount +/-). CardStrength changes only a card's STRENGTH (`BattleSystem.CardStrength`, every holder's artifacts are asked, min 0); speed and the clash check keep the printed number.
- After a won map battle: knocked-out members get up with 1 HP, THEN `OnBattleWon` runs, THEN HP is saved.
- Steps: 1 (DONE) system + 3 kinds. 2 (DONE): `RewardScreen` (code-built panel, in the battle scene)
  after a won map battle, before the end screen: up to 3 random from `EnemySetup.rewards` (not already
  owned), pick 1, choose which member gets it (뒤로 to go back), or 건너뛰기. The boss gives no reward.
  3 (DONE): `ArtifactIcon` (icon, or gold square with the name's first letter; hover shows
  `ArtifactTooltip` with name, holder, description) shown ONLY on the map (after each member's HP line)
  and in battle right after each party member's NAME on their HUD (`BattleHUD.SetArtifacts`; icons are
  children of the name Text and move when 강화/약화 tags change it; assumes a left-aligned name).
  Hover uses EventSystem pointer events, not `PointerInput`.

## Special cards (agreed design)
- A special card takes a place in a party member's deck but has NO number. It is played by clicking/
  dragging onto the member's own panel. It never clashes and is never sorted. Party only.
- Each ASSET has a `usesTurn` checkbox (Inspector "Uses Turn"); a kind only sets the starting value in
  its constructor (RefillHand/TakeBack start off). Every kind has ONE moment, `Play` (abstract coroutine),
  and must work both ways. FREE (off): `BattleSystem.PlaySpecialNow` runs it right away during
  selection, then the member still picks a normal card (undo is blocked meanwhile; the free card itself
  can't be undone). Turn-using (on): it is the member's play; `Play` runs at round start in party
  order, BEFORE the enemies choose their cards/targets and before card 1. `PickCard` also works then
  (OnCardSelected checks the pick callback before the state). Public battle helpers for kinds:
  `ApplyHeal`, `ApplyShield`, `LivingAlliesOf`, `SetTaunt`, `AddLogLine`, `PickCard`.
- Built like artifacts: `SpecialCard` (abstract ScriptableObject in `scripts/SpecialCards/`, name,
  description, icon, usesTurn) with the moment `Play`. One script per kind
  (Create > Battle > Special Card > ...). `Card.special` holds it (null = normal frame); `Card.frameIndex`
  is the deck position. Unit helpers: `SpendCard`, `SpentCards`, `ReturnCard`, `ReturnSpentCards(allowed)`.
  `BattleSystem.PickCard` shows a list of cards in the hand and waits for a click.
- Read a special card's name through `SpecialCard.DisplayName` (Card Name, or the asset's file name when
  Card Name is empty or the old default "특수 카드"). In the hand, its Icon replaces the number
  (`CardView.iconImage`); no icon = ★.
- Kinds (starting Uses Turn in brackets): RefillHand [off] (all spent cards back except itself),
  TakeBack [off] (the player picks ONE spent card to get back; not itself and not a RefillHand card),
  PartyCare [on] (Heal or Shield
  every living ally by `amount`), Taunt [on] (this round every enemy card aimed at the party targets the
  user, who also gets `shieldAmount` shield; `BattleSystem.tauntingUnit`, cleared at round end).
- Steps: 1 (DONE): system + 2 kinds, testable by setting `Special` on a Deck Preset's Special Cards entry.
  2 (DONE): `EnemySetup.specialCardRewards` is offered TOGETHER with `rewards` (artifacts): up to 3 total,
  random, not already owned. `RewardScreen` takes `List<ScriptableObject>` (part 3 for special cards:
  pick the frame to replace, 뒤로 back). `RunMemory` keeps member -> frame -> SpecialCard
  (`GiveSpecialCard`, `SpecialCardsOf`, `ApplySpecialCards`); map battles apply it via `Unit.SetSpecialCards`.
  3 (DONE): `LoadoutScene` shows special card frames (Deck Preset or won) as gold "★ name", locked
  (button not interactable). The map shows won special cards after the artifact icons
  (`ArtifactIcon.CreateForSpecialCard`: icon, or gold square with ★; tooltip says 특수 카드).
  Not shown on the battle HUD (they are in the hand already).

## Map: agreed next steps (in this order)
- Step 2 (DONE): party HP carries over; knocked-out members come back with 1 HP.
- Step 3 (DONE): a Loadout node type; the loadout can ONLY be changed at Loadout nodes on the map.
- Later: lore room and card upgrade node types (they will replace or join `Empty`).

## Ideas not built yet (ask me before starting any)
- Card reveal before attacks play out (style not chosen: all at once, each before its attack, or all with order shown).
- Show enemy intent. Make enemy behaviors understand effects (heal when hurt, shield the weakest).
- Floating damage numbers.
- Locked special frames the player can't change in the loadout; limits on how many effects per deck.
- Keyboard shortcuts for the hand; fullscreen letterboxing.
- Regenerate the Korean-commented scripts at the end of the project.
