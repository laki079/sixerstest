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
  BattleHUD, BattleAnimator, EndScreen), `Card/` (Card, CardView, DeckPreset, HandDisplay,
  PointerInput, TargetArrow), `playerenemy/` (Unit, EnemyBehavior, EnemySetup, PartyData, StageMemory),
  `Map/` (MapData, MapScreen, RunMemory, SaveSystem), `Artifacts/`, `Effects/` and `UI/` (UIBuilder, MainMenu, OptionsScreen, GameSettings, GameQuit). Scenes: `MainMenu` (where the
  game starts), `MapScene` (the run), `SampleScene` (battle), `RestScene` (rest room), `OptionsScene` (설정), `DevOptionsScene` and `TestBattleScene` (both DEV ONLY; the latter is a copy of SampleScene). All must be in File > Build
  Profiles > Scene List, with MainMenu first. (The Loadout scene was removed.)
- Game resolution is locked to 16:9 (reference 1920x1080). Fullscreen letterboxing is postponed.
- The project's Korean font is `Assets/asset sample/Fonts/NanumSquareRoundB.ttf` (Nanum, SIL OFL).
  `Orange kid.ttf` has no Korean.
- Content folders in `Assets/asset sample/`: `Decks/` (`Deckpreset/`, and `Effects/` with the effect
  assets in `effects/` and their `icons/`), `EnemyBehavior/`, `Stages/` (Enemy Setups),
  `Articacts/` (artifact assets + icons; the folder name is spelled that way), `NewMap.asset`, `MyParty.asset`.
- SampleScene's Battle System has NO Enemy Prefabs and NO Stages, so battles only work when started
  from the map (pressing Play in SampleScene alone stops with "need at least one player and one enemy").
- TextMesh Pro's "Examples & Extras" and the template's Welcome page were deleted (unused). Keep
  `Assets/TextMesh Pro/Resources` (Unity's UI package may want its settings).

## Game rules (the source of truth)
- A card is a FRAME with a number 1-6 (decks can use other numbers). The number is both its SPEED
  (lower resolves first) and its STRENGTH.
- The frame's EFFECT (an asset, see "Effects" below) decides what the strength does. Empty frame =
  attack for damage = number. Heal restores HP = number to a living ally; Shield gives a shield = number
  to a living ally; DamageUp (강화) makes an ally's attacks deal x1.5 and DamageDown (약화) makes an
  enemy's attacks deal x0.5, each for `number` rounds (the round it is played counts). Both on one unit =
  x0.75. Damage rounds half up. Replaying keeps the longer duration (no adding). Multipliers live on
  `BattleSystem`. EVERY effect (also 리필, 도발...) is played at its number's speed and clashes on it.
- Shields soak up damage before HP, stack with each other, and STAY from round to round until damage uses them up or the
  unit is knocked out (`Unit.TakeDamage` clears it, so a revived unit has none) (they
  don't carry between battles), but at every round end each shield loses `GameSettings.ShieldDecayPercent` (default 50, kept
  = rounded down; set in the developer options, key "dev_shield_decay"; 100 = the old "all expire" rule) via `DecayAllShields`.
- Same number: if two or more cards (either team, even teammates) share a number, ALL of them whiff
  (do nothing) but are still spent.
- A card is spent the moment it is chosen. A hand is the whole deck; when it empties it refills instantly.
- Resolution: sort every chosen card by number ascending. A unit knocked out earlier in the round does not
  act. An action aimed at a unit already down fizzles.
- Party members pick CARD FIRST, then a target (click or drag): enemies for an attack or an Enemy
  effect, living allies (including self) for an Ally effect, only their own panel for a Self effect.
  Enemies choose FIRST, at the start of every round (`BattleSystem.ChooseEnemyCardsEarly`, after taunts start): card first, then
  a target. They never see the party's chosen cards (a Clasher with Can See Party Cards peeks at the party's HANDS instead).
- Effects are PLACED for good, never chosen freely. The party's Deck Presets give the starting
  effects; more come from battle rewards (and later shops/treasure nodes), placed at once into a frame
  of any member (an effect already there is destroyed). There is no loadout screen and no unequipping.
- MAP (the main game flow): the game starts on `MapScene`. A hand-made `MapData` asset holds nodes in
  rows (row 0 at the bottom). At the start any row-0 node can be entered; after that only the current
  node's `nextNodes`. Node types: `Battle` (fights its Enemy Setup; a win returns to the map),
  `Rest` (the party talks in a visual-novel box, then heals; see RestRoom) and `Empty` (placeholder, nothing happens yet; lore rooms, shops, treasure will come). A battle node with
  no next nodes is the boss: winning it clears the run. Defeat or Retry = ALL progress lost, back to the
  main menu (like stopping and pressing Play); 시작 there begins a new run. `RunMemory` holds the run.
- Party HP carries over between map battles (saved by party position on a WIN (knocked-out members get up on screen via
  `BattleAnimator.PlayRevive`), put back when the next
  map battle starts). A member knocked out in a won battle comes back with 1 HP. Battles NOT started
  from the map always start at full HP.
- Stages (older, fallback when a battle is NOT started from the map, e.g. Play in SampleScene to test):
  `BattleSystem.stages` are fought in order; a win offers "다음 전투".
- Enemies' frames come from their Deck Preset (same effect assets as the party). For enemies every
  effect is their play for the round (no free cards).

## Scripts
- `BattleSystem` - the battle state machine (START/SELECTION/RESOLVE/WON/LOST), spawning into slots,
  selection flow, `ResolveRound`, Apply* methods (all use `AnimateOrApply` + `ReadingPause`),
  `DecayAllShields`, `EndBattle`. `showQuitButton` makes a "게임 종료" top-right corner button (`CreateQuitButton`,
  `GameQuit.Quit`) and `showMenuButton` a "메인 메뉴" one under it (`GoToMainMenu` loads `menuSceneName`; the run
  stays saved, so 이어하기 restarts the battle; after a defeat or boss win it resets the run first); ALL corner buttons live in
  one code-made group (`CornerButtonsRoot`, "Corner Buttons") shown only while `showCornerButtonsWith` (drag BattleLogpanel) is
  open, checked in `Update` (empty = always shown), so they don't cover the enemies; the dev buttons
  stack under them via `DevButtonsTop`). Small helpers: `AddLog` (public), `Announce` (main box + log),
  `AllUnits`, `RefreshHUD`. DEV ONLY (remove before release): `showDevWinButton` makes a
  "[개발] 즉시 승리" corner button (`CreateDevWinButton`/`DevWin`), usable only in SELECTION; it knocks
  out every enemy and calls the normal `EndBattle(true)` (rewards, HP saving and end screen still run).
  Also DEV ONLY: `showDevSkipButton` makes "[개발] 턴 넘기기" under it (`DevSkipRound`, SELECTION only): gives back
  every card chosen this round (like Undo) and resolves the round with ONLY enemy cards (`devSkipRound` ->
  `partySkips` in `ResolveRound`), for testing abilities. Already-played free cards stay played.
  Also DEV ONLY: `showDevRefillButton` makes "[개발] 패 채우기" (`DevRefillHands`, SELECTION only): every living member gets
  all spent cards back except a card chosen THIS round (`chosenThisRound`; `ChosenCard` keeps last round's card).
  Each dev button needs its Inspector tick AND its `GameSettings.DevWinButton`/`DevSkipButton`/`DevRefillButton`
  (set in the developer options); they stack under the quit/menu buttons, skipping hidden ones.
- `Unit` - stats (no levels: `unitLevel`/`levelText` were removed; any leftover "LevelText" objects in the scenes can be
  deleted), deck/hand (`BuildFrames`, `SetPlacedEffects`, `ChooseCard`, `ResetHand`), shield, `TakeDamage`, `Heal`.
- `Card` - number + `effect` (a `CardEffect` asset; null = attack), `frameIndex`, helpers `IsAttack`,
  `TargetsAllies`, `IsSelf`, `IsFree`, `EffectName`. To add an effect: write a new `CardEffect` kind (see Effects).
- `DeckPreset` (ScriptableObject) - `cards` (empty frames) and `effectCards` (number + effect asset;
  `[FormerlySerializedAs("specialCards")]` keeps saved presets loading).
- `UIBuilder` (static) - shared pieces for code-built screens: `CreateText`, `CreateImage`,
  `CreateButton`, `Stretch`/`Fill`/`PlaceAt`/`SetAnchors`, `FontOrDefault`, `FindCanvasRoot`. Used by
  MapScreen, RewardScreen, HandDisplay, ArtifactIcon, ArtifactTooltip, TargetArrow. Use it for new UI.
- `PartyData` (ScriptableObject) - `roster` (every pickable character) and `memberPrefabs` (the DEFAULT
  party, used when none was picked, e.g. Play in SampleScene). Shared by the Battle and Map scenes.
- `PartySelectScreen` (in `Map/`, on the Map scene's Canvas, set in `MapScreen.partySelect`) - code-built
  screen at the start of every run: a card per roster character (picture from the prefab's
  SpriteRenderer, name, max HP, deck line, `Unit.description`). Click order = slot order, click again to
  remove, "출발" only when `partySize` (3) are picked. Result goes to `RunMemory.SetParty`; everything
  then reads `RunMemory.PartyPrefabs(partyData)` (picked party, else default). Retry/defeat = pick again.
- Characters: six player prefabs in `playerenemy/Playercharacter/` (Jungian archetypes: 페르소나, 그림자,
  애니마, 트릭스터, 노인, 어머니). All art is placeholder and will be replaced by the developer's own.
  Each has its own Deck Preset named after them in `Decks/Deckpreset/주인공 덱 프리셋/` (tune freely; plain numbers = attacks):
  페르소나 HP22 defender 1 3 4 5 + 2방어 + 6도발 + 3연타; 그림자 HP16 hitter 1 2 4 + 5약화 + 6도발 + 3피의 대가; 애니마 HP16
  buffer 1 3 4 + 5강화 + 6치료 + 2유혹; 트릭스터 HP16 tricks 2 3 5 + 4약화 + 6서치 + 1속임수; 노인 HP14 slow/strong
  2 7 8 9 + 5강화 + 1즉시 보충; 어머니 HP18 healer 1 2 3 + 4치료 + 5방어 + 6전체회복.
  SIGNATURE CARDS (one per character, `CardEffect.characterSpecific` ticked = never offered as a reward): 페르소나 연타,
  그림자 피의 대가, 애니마 유혹, 트릭스터 속임수, 노인 즉시 보충, 어머니 전체회복 (still listed in the Reward Pool, but skipped).
- Special abilities (in progress, one character at a time): `CharacterAbility` (abstract ScriptableObject in
  `scripts/Abilities/`, menu Create > Battle > Ability > ...) set in `Unit.ability` on the prefab; always on,
  every battle, enemies may have one. Moments: `OnRoundStart`, `DamageDealtMultiplier(owner, battle)`,
  `DamageTakenMultiplier(owner, battle)`, `ShownName(owner, battle)` (shown INSTEAD of the unit's name on the HUD,
  "" = normal name; also used in log notes), `HudNote` (extra text after the HUD name only), `OnCardPlayed` (end of
  `PlayCard`, so whiffed cards don't count; free cards do), `OnUnitKnockedOut`. Abilities must keep NO per-battle
  state in their fields (one asset may sit on many units); use `BattleSystem.RoundNumber` (1 = first round),
  `HasUsedAbility`/`MarkAbilityUsed` (once per battle) or `AbilityCounter`/`AddAbilityCounter` (a number per unit).
  `RefreshDamageEffectHUD` is public for mid-round name changes. Ability multipliers join
  강화/약화 in `ModifiedDamage`, rounded once. Active abilities (a button) are planned: the user wants both
  kinds. Assets live in `Assets/asset sample/Abilities/`. Done: 애니마 `FormChangeAbility`: starts in forms[0]
  every battle; the printed numbers of the cards she plays are summed (`AddAbilityCounter`) and when the total
  reaches `cardTotalToChange` (30) she switches to forms[1] AT ONCE, for the rest of the battle (once, via
  `MarkAbilityUsed`); HUD shows "(17/30)" via `HudNote` until then. 애니마 form is normal (x1/x1), 애니무스
  form deals x3 damage (takes x1); numbers live in the asset's Forms list. Her HUD name becomes the form name in the form's color (blue 애니마 / red 애니무스). Form pictures: a prefab CHILD
  named exactly like a form is switched on in that form and off in the others (애니마 prefab has children
  "애니마" and "애니무스"; 애니무스 starts inactive so round 1 / the party select show 애니마).
  트릭스터 `CharmAbility` "매혹" (`Abilities/트릭스터 매혹.asset`): an enemy whose attack hits her (`OnAnyAttackHit`) is charmed via
  `BattleSystem.Charm(attacker, charmer, name)` for the NEXT round (`charmedBy`/`charmRound`; `IsCharmedAgainst`): `ChooseTargetFor`
  leaves her out (unless she is the only one standing), `TaunterAgainst` ignores a taunt by her (매혹 beats 도발), 전체 공격 skips her,
  and party targeting (`ShowTargetsFor`) does the same if an enemy ever has it. Status icon 매혹 (see-through "매혹 예정" until it
  starts; `charmIcon`). She also has the 1 속임수 card (`BoostCardEffect`, see Effects). The old 간파 asset was renamed
  `Abilities/(미사용) 간파.asset` (kept, unused; `RevealCardAbility` still works for anyone who gets it).
  Was: 트릭스터 `RevealCardAbility` "간파": an enemy hit by her attack card (moment `OnAttackHit`, called in
  `ApplyAttack`; whiffed cards never hit) is marked via `BattleSystem.RevealNextRound`. At the start of the
  NEXT round only, its early choice (every enemy chooses at round start in `ChooseEnemyCardsEarly`, stored
  in `earlyEnemyChoices`, used by `ResolveRound`) is logged and shown as a `MiniCard` (static, `Card/`) above the
  enemy's HUD (`revealedCardSize`/`revealedCardOffset`). Cleared next round start and in `EndBattle`.
  ENEMY INTENT: with `GameSettings.ShowEnemyIntent` (dev option "적 의도 표시", key "dev_enemy_intent", default ON) `ChooseEnemyCardsEarly`
  SHOWS every living enemy's choice every round (it only changes what is shown), and `ShowRevealedCard(enemy, card,
  target)` adds a dark "→ 이름" strip ABOVE the mini card (red = a party member, green = an ally/self "자신"); log "X의 의도: ...".
  (간파/예지 add nothing while it is on.) PARTY PICKS: with `BattleSystem.showPartyPicks` (on) every member who has picked shows the same mini card + "→ 이름" strip over their HUD (`RefreshPartyPicks` from `chosenThisRound`, called on pick, Undo, 턴 넘기기, round start and `EndBattle`; built by the shared `CreateMiniCardOver`; strip red = aimed at the other team, green = own team/self). Shown until the next round starts. DevOptionsScreen: the toggle sits under 방어막 감소; the 유물 section moved to y -70, max 4 shown.
  Done: 페르소나 `HunterAbility` "사냥꾼": while she stands, EVERY attack by her team that hits an enemy leaves one
  표식 (new moment `OnAnyAttackHit(owner, attacker, target)`, asked of every standing unit's ability in `ApplyAttack`
  after the hit, so a 표식 helps from the NEXT attack). 표식 live in `BattleSystem.markStacks` (unit -> list of rounds
  left per 표식): `AddMark(target, rounds, maxStacks)` (full = renew the shortest), `MarkCount`, `TickMarks` at round
  end (the placing round counts). Asset: `bonusPerStack` 2 (`[FormerlySerializedAs("bonusDamage")]`), `maxStacks`
  6, `markRounds` 6. Status icon 표식 with the count. Existing 표식 keep working if she falls. The old 0 표식 card
  is gone from her deck; `MarkEffect` now adds one 표식 (kept for a future reward). Ability moment
  `BonusDamage(owner, attacker, defender)` is asked of EVERY unit's ability for every attack; 사냥꾼 returns
  `MarkCount * bonusPerStack` when the owner's team hits a marked enemy. Flat bonuses are
  added after the multipliers and rounding in `ModifiedDamage` (log note names the ability, e.g. "사냥꾼 +2").
  Done: 그림자 `BerserkerAbility` "광전사": +`bonusPerStep` (2) own attack damage per full `stepPercent` (20%) of max HP
  missing (via `BonusDamage`); at `immuneAtHP` (3) or less his cards ignore clashes (ability moment `IgnoresClash`,
  checked in `BattleSystem.IgnoresClash` with the artifacts; other cards still whiff). `ShownName` = name + red "+N"
  and "불굴"; `RefreshHUD` now also redraws the name line for units with an ability (HP-based names).
  Done (untested): 어머니 `ResurrectAbility` "위대한 어머니": once per battle, the first TEAMMATE knocked out (not
  herself) comes straight back with `revivePercent` (100) of max HP, even while she is down. Moment
  `OnUnitKnockedOut(owner, fallen, battle)` (coroutine, asked of EVERY unit, dead owners too) runs at the end of
  `ShowFallIfDown`, before the win/loss check. Once-per-battle state lives in `BattleSystem` (`HasUsedAbility`,
  `MarkAbilityUsed`); `ReviveUnit` heals from 0 and plays `BattleAnimator.PlayRevive` (undoes `PlayDeath` from
  its saved look). A revived unit whose card hasn't resolved yet still plays it this round.
  Done: layer 1 boss `PetalAbility` "꽃잎" (asset on `playerenemy/Enemys/Boss/Layer1Boss.prefab`, HP 72): list `petals` (name,
  color, `PetalEffect`, amount) in order. The TOP petal is the CURRENT one (its "form") and its effect is ON for as long as it is
  on top: petal 1 from battle start, then each 1/N of max HP lost drops the top petal (count in `AbilityCounter`; the last never
  falls; heals don't restore), the picture child (first child SpriteRenderer, or `pictureName`) turns by `degreesPerPetal`
  (-60 = clockwise) and the next petal wakes (floating name + description). HUD `ShownName` = name + current petal in its color.
  Effects (new kinds go at the END of the enum): BossDamageUp (boss attacks x`damageUpMultiplier`), PartyDamageDown (other team's
  attacks x`damageDownMultiplier`) both via `AnyDamageMultiplier`; BossShield (shield = amount every `OnRoundStart`, and at once
  when it wakes mid-round); BossHeal / PartyDamage (amount at every `OnRoundEnd`); BossBonusDamage (+amount); BossNoWhiff
  (`IgnoresClash`). New ability moments: `OnDamaged(owner, battle)` (coroutine, `BattleSystem.AfterDamage`, after ApplyAttack
  and ApplyDirectDamage, owner standing), `OnBattleStart(owner, battle)` (coroutine, end of `SetupBattle` before round 1),
  `OnRoundEnd(owner, battle)` (coroutine, end of `ResolveRound` before shields clear, then a win/loss check) and
  `AnyDamageMultiplier(owner, attacker, defender, battle)` (asked of EVERY unit in `ModifiedDamage`; log note = ability name).
  `AnimationsOn` is now public.
  노인 `DenyClashImmunityAbility` "통찰" (`Abilities/노인 통찰.asset`): new moment `DeniesClashImmunity(owner, other, battle)`;
  `BattleSystem.IgnoresClash(unit, other)` returns false when OTHER's ability denies it, so a card that would ignore a clash
  (불굴, 보라 petal, 충돌 무시 artifact = `HasClashImmunity`) still whiffs against any 노인 card of the same number (log via
  `ImmunityDenied`). `affectsTeammates` off = enemies only. The old 예지 asset was renamed `Abilities/(미사용) 예지.asset` (kept, unused).
  Was: 노인 `ForesightAbility` "예지": every round start (`OnRoundStart`, party owner only, while standing)
  `revealCount` (1) random living enemies not already pending (`BattleSystem.IsRevealPending`) are added with
  `RevealNextRound`; this works for the SAME round because `ChooseEnemyCardsEarly` runs right after `OnRoundStart`.
- `EnemyBehavior` (ScriptableObject) - enemy personalities: card strategy (Random, Highest, LowWhenHurt,
  MatchPartyCard) and target strategy (Random, LowestHP), plus a `canSeePartyCards` switch and `avoidAllyClash` (default ON: skip numbers teammates already picked this round via
  `AvoidNumbers`, unless every card clashes; OFF is for future behaviors that clash on purpose; enemies with no behavior avoid
  too; `BattleSystem.ChooseCardFor` builds the list from `earlyEnemyChoices`). `ChooseCard(self, party, battle, allyNumbers)`
  picks among `UsefulCards` (static; also used for enemies with no behavior: attacks + effects whose `IsUsefulFor` is true, or the
  whole hand if none). MatchPartyCard (Clasher, needs `canSeePartyCards`; the Clasher asset has it ON) plays the number held by
  the most living party members' hands (ties: highest). Effects teach enemies through two `CardEffect` virtuals: `IsUsefulFor(user,
  battle)` (Heal/PartyCare-heal: someone hurt; 강화/약화: someone without it; 도발: no taunt pending; 리필/되찾기: a card spent)
  and `BestTargetFor(user, candidates, battle)` (null = the behavior's Target Strategy; Heal: most HP missing; Shield: least
  HP+shield; 강화: random ally without it; 약화: the foe with most HP without it), asked first in `ChooseTargetFor` (taunt still wins).
- `BattleHUD` - per-unit panel (name or ability `ShownName`, HP, shield text, highlight colors, target
  picking). It no longer shows 강화/약화/표식/도발 tags in the name line.
- Status icons now sit after each unit's NAME on its HUD (after the artifact icons): `BattleHUD.SetStatuses` (`statusIconSize`
  28, rebuilt only when changed, hidden while defeated; `PlaceNameIcons` lines up artifacts then statuses). `BattleSystem.statusIconsOverHead`
  (off) brings back the old over-the-head row:
- `StatusIconRow` (`Battlefunctions/`) - code-built row of status icons over each unit's HEAD (follows the unit's
  enabled SpriteRenderers each `LateUpdate`, world -> screen -> Canvas; hidden while knocked out). One per unit,
  made by `BattleSystem.StatusRowFor`; `RefreshDamageEffectHUD` -> `StatusesOf(unit)` lists 강화/약화 (rounds in
  the corner), 표식 (count in the corner, each 사냥꾼's bonus in the tooltip), 도발 / 도발 예정. Icons are `ArtifactIcon.CreateCustom` (hover tooltip; no
  picture = colored square with a letter). Pictures/size/offset: `BattleSystem` "Status icons" header. A new
  status = add it in `StatusesOf`.
- `FloatingNumber` (`Battlefunctions/`) - a code-built number that pops up over a unit (middle of its visible sprites, via
  `StatusIconRow.VisibleBounds`), floats up, fades and deletes itself (scaled time, so battle speed applies). Made by
  `BattleSystem.ShowFloatingNumber` (public; "Floating numbers" header: on/off, size, rise, time, offset, colors) and its
  helpers `ShowHitNumber` ("-N", or "막음" when fully shielded), `ShowHealNumber` ("+N" HP really gained),
  `ShowShieldNumber` ("방어막 +N"). Called at the moment of impact in ApplyAttack, ApplyDirectDamage, ApplyHeal,
  ApplyShield, ReviveUnit, the taunt shield and StartShieldArtifact. A new HP/shield change should call one too.
- `TimingCard` (`Battlefunctions/`) - code-built card at the top-middle (under `BattleSystem.timingCardBelow`, the LogButton; empty =
  top of screen) showing the card NUMBER playing now during `ResolveRound` (`ShowTiming` after the actor-down check, pops on a new
  number; `HideTiming` after the loop and in `EndBattle`; hidden during selection). "Timing card" header: on/off, size, gap, color, caption "순서".
- `HandDisplay`, `CardView`, `TargetArrow`, `PointerInput` - the fanned hand (`HandDisplay.sortByNumber`, on: shown lowest number
  first, a sorted COPY, the unit's hand list keeps deck order), hover/click/drag play,
  and the curved target arrow.
- `BattleAnimator` - code-made animations: attack lunge, heal, shield, clash, death, revive. A whiff plays `PlayWhiff`: the clashing
  units rush `whiffRushFraction` (0.55) toward `BattleSystem.BattlefieldCenter` (midway between the two teams' middles), bump
  (white flash + shake + "충돌!" floating text, `whiffFloatingText`/`whiffTextColor`), then are knocked back. `PlayClash` (shake
  + flash only) is still used for `ApplyDirectDamage`.
- `EndScreen` - victory/defeat panel with Retry (resets the run, loads `menuSceneName` "MainMenu"; "" = old
  `restartSceneName`), a "지도로" button after a won map battle, an optional
  "다음 전투" (next stage) button shown after a win when another stage is left, and an optional
  `exitButton` ("게임 종료", always shown).
- `MainMenu` (`UI/`, on the Canvas of its OWN scene `MainMenu`, the first scene) - code-built menu: title text
  `gameTitle` (or `logoPicture` instead), optional `backgroundPicture`, buttons 시작 (`RunMemory.Reset` +
  `StageMemory.Reset` + `SaveSystem.Delete`, load `mapSceneName`; with a run saved a 예/아니요 box asks first),
  이어하기 (only while a save or a run in memory exists; loads the save, then opens the battle / rest / map scene
  it was in), 설정 (loads `optionsSceneName` "OptionsScene"), 게임 종료. Needs `partyData`, `map`, `rewardPool` for loading.
  The map has a "메인 메뉴" corner button under 게임 종료 (`MapScreen.menuSceneName`, keeps the run).
- `GameSettings` (static, `UI/`) - the player's options in `PlayerPrefs` (NOT the save file; read fresh every time,
  so no static state): `Fullscreen`, `ResolutionIndex` (16:9 list filtered by `AvailableResolutions`), `VSync`,
  `FpsIndex` (`FpsChoices` 30/60/120/144/무제한), `MasterVolume` (= `AudioListener.volume`), `MusicVolume`/`SfxVolume`
  (stored only: future AudioSources should multiply by them), `BattleSpeedIndex`/`BattleSpeed` (`SpeedChoices` x1/1.5/2/3),
  `SkipAnimations`, `ShowFps`, `CardSizeIndex`/`CardSize` (작게 0.85 / 보통 1 / 크게 1.15, multiplied into
  `HandDisplay.handScale` in its `Awake`), `ScreenShake` (off = `BattleAnimator.Shake` just waits), `BattleLogOpen`
  (`PanelToggle.useLogOption`), `MessageTimeIndex`/`MessageTime` (짧게 0.5 / 보통 1 / 길게 1.5, multiplies `ReadingPause`),
  DEV ONLY `DevWinButton`/`DevSkipButton`/`DevRefillButton` and balance `ShieldDecayPercent` (keys "dev_...", set in DevOptionsScreen, NOT in `allKeys`,
  so 기본값으로 leaves them), `ResetToDefaults` (deletes every key in `allKeys`).
  Setters apply and `Store()` at once, EXCEPT the volumes (sliders): `OptionsScreen.OnDestroy` stores them.
  `ApplyOnStart` (AfterSceneLoad) applies them at launch (screen only if the player changed it before) and makes
  the `FpsCounter`. Screen mode/resolution do nothing in the Editor.
  Battle use: `BattleSystem.Start` sets `Time.timeScale = BattleSpeed` (`OnDestroy` puts it back to 1), and
  `AnimationsOn` (animator present AND not skipping) gates attack/heal/shield/damage-effect/clash animations;
  death and revive always play. A new option = a property (+ its key in `allKeys`) here + a row in `OptionsScreen`.
- `EditorPlayReset` (static, `UI/`, EDITOR ONLY via `#if UNITY_EDITOR`) - on every Play press (SubsystemRegistration) runs
  `PlayerPrefs.DeleteAll` + `SaveSystem.Delete`, so all settings (dev ones too) and the save start fresh. Switch: Unity menu
  Tools > 플레이 시 초기화 (EditorPrefs "sixers_reset_on_play", default ON); turn it off to test 이어하기 across Play sessions.
- `FpsCounter` (`UI/`) - one `DontDestroyOnLoad` object made by `GameSettings`, draws "NN FPS" top-left with `OnGUI`
  while `ShowFps` is on (uses `unscaledDeltaTime`, so battle speed doesn't skew it).
- `OptionsScreen` (`UI/`, on the Canvas of its OWN scene `OptionsScene`, opened from the main menu only) - code-built,
  rebuilt after every < > click: three columns (화면 / 소리 + 표시 / 전투) of rows "name  <  value  >"; volumes are
  code-built `Slider`s (`AddSlider`, rounded to whole %, only their own % text updates, no rebuild while dragging).
  Names and values shrink to fit (`FitText`). Bottom buttons 기본값으로, 저장 데이터 삭제 (예/아니요 box,
  `SaveSystem.Delete` + `RunMemory.Reset`) and 뒤로 (`menuSceneName`). The column width is clamped to fit the Canvas.
- `DevOptionsScreen` (`UI/`, DEV ONLY, OWN scene `DevOptionsScene`, opened by the main menu's top-right
  "[개발] 개발자 옵션" corner button (`MainMenu.showDevOptionsButton`/`devOptionsSceneName`)) - code-built, separate
  from 설정. Left: on/off for the three battle dev buttons, then "방어막 감소 < 50% >" (10% steps). Right: card editor for the run's party (needs
  `partyData`, `map`, `rewardPool`; loads the saved run first if none is in memory): member tabs, "+ 카드 추가"
  (up to `maxCards` 10), "덱 되돌리기", and per card "< number >" (`minNumber` 0..`maxNumber` 20), an effect BUTTON
  in the effect's color that opens `ShowPicker` (a cover box with one button per choice, 4 per row, + 취소):
  "공격" = none, then every effect from `SaveLookup`, sorted by name; and 삭제 (min 1 card). Every change ->
  `RunMemory.SetDeckOverride` (whole run, saved). Left, under the battle toggles: 유물 for the selected member:
  "+ 유물 추가" (picker of artifacts nobody owns -> `RunMemory.GiveArtifact`) and each held one as a "(삭제)" button
  (`RunMemory.RemoveArtifact`, DEV ONLY, takes its max HP bonus back off the saved HP, min 1; up to 5 shown).
  Avoid symbols like ▼ ✕ in labels: the Korean font may not have them.
  Page tabs "카드 · 유물" / "테스트 전투" (`page`; coming back from a test battle opens the test page). Test page: 3
  columns (one per `TestBattleMemory.slots` entry): enemy button (picker of `enemyChoices` = Map Enemy Setup prefabs +
  `testEnemyPrefabs`, "(없음)" = empty), 최대 HP << < > >> (0 = prefab's), 행동 button (picker of `behaviorChoices`;
  "기본" = prefab's), deck editor (`maxEnemyCards` 8; enemy deck effects join the effect list). "전투 시작" sets
  `TestBattleMemory.Active` and loads `testBattleSceneName`.
- Dev-edited decks: `RunMemory.deckOverrides` (member -> full card list; `DeckOverrideOf`, `SetDeckOverride`,
  `ClearDeckOverride`, `CurrentDeckOf(member, prefabUnit)`), saved as `RunSaveData.deckCards` (`SavedDeckCard`
  member/number/effect name, "" = attack). `ApplyPlacedEffects` also calls `Unit.SetDeckOverride`; `Unit.BuildFrames`
  uses the override INSTEAD of preset + placed effects. `PlaceEffect` writes placed effects AND the override, so
  덱 되돌리기 keeps rewards. `SaveLookup` now also collects the roster's own Deck Preset effects.
- `TestBattleMemory` (static, `Battlefunctions/`, DEV ONLY) - `Active` + `slots` (`TestEnemy`: prefab, maxHP, deck, behavior);
  reset on Play; `Active` is cleared by DevOptionsScreen.Start and MainMenu.Start. `BattleSystem.IsTest` spawns them
  (`ApplyTestEnemy`), gives the party the run's decks/artifacts at FULL HP, and `MapBattle` (= `RunMemory.InMapBattle &&
  !IsTest`) replaces every InMapBattle check in BattleSystem, so a test saves nothing and gives no rewards. EndScreen in
  a test: Retry = "다시 하기" (reload scene), map button = "개발자 옵션으로" (`devOptionsSceneName`).
- `PanelToggle` (`UI/`) - on a Button: click opens/closes `panel` (`startOpen`, or the 전투 로그 열기 option while
  `useLogOption` is ticked (default), optional `label` swaps 로그/닫기). The battle log is hidden behind one.
- Battle layout (SampleScene, set by hand in the Editor, Slay-the-Spire style): party on the LEFT, enemies on the RIGHT,
  member/enemy 1 at the front (nearest the middle), staggered (slot 2 raised); each HUD panel sits under its unit.
- `GameQuit` (static, `UI/`) - `Quit()`: `Application.Quit` in a build, stops Play mode in the Editor.
  Used by "게임 종료" on the main menu, the map, the battle scene, the party select screen (top-right, `UIBuilder.CreateCornerButton`)
  and EndScreen.
- `EnemySetup` (ScriptableObject) - one stage's enemies: per entry a prefab plus optional Deck Preset and
  Enemy Behavior overrides. `BattleSystem.stages` lists them in order (used instead of `enemyPrefabs`).
- `StageMemory` - static current stage number for the Stages fallback.
- `MapData` (ScriptableObject) - the hand-made map: `MapNodeType` (Battle = 0, Empty = 1, Rest = 2 (reused the
  removed Loadout number); add new types at the END), `MapNode` (type, enemySetup, row,
  column, nextNodes by list index).
- `MapScreen` - the Map scene UI (built by code): nodes, lines, clicking (the map is a vertical ScrollRect
  between the margins: rows `rowSpacing` apart, `mapPadding` top/bottom, short maps centred, opens with the
  current node in view, scroll kept on rebuild), and the party's HP, artifact
  and placed-effect icons in the top-left (needs `partyData`; names/max HP from the prefabs, HP from RunMemory).
- `RestRoom` (in `Map/`, on the Canvas of its OWN scene `RestScene`, loaded by a Rest node via
  `MapScreen.restSceneName`; starts itself in `Start`, loads `mapSceneName` at the end; needs `partyData`) - code-built rest screen:
  picks a random `RestConversation` (asset, Create > Battle > Rest Conversation; `speakers` = prefabs, an EMPTY
  entry = any other member; `lines` with `speaker` 1-based, 0 = narrator; `{1}` `{2}` = speaker names) whose
  speakers are all in the party, unseen this run first (`RunMemory.HasSeen`/`MarkSeen`). Pictures of the cast in
  a row (speaker lit, others dimmed), click the box to advance, then heals every member `healPercent` (30) of
  max HP (incl. artifact bonus, rounded up), shows "이름 a → b", click returns to the map. Samples in
  `Assets/asset sample/Conversations/`. No conversation fits = just heal.
- `RunMemory` - static run state: current node, visited nodes, the battle to start (`BattleSetup`,
  `BattleIsFinal`, `InMapBattle`), the picked party (`HasChosenParty`, `SetParty`, `PartyPrefabs`),
  party HP (`SavePartyHP`, `ApplyPartyHP`, `SetPartyHP`), artifacts, placed effects and seen rest conversations
  (by NAME). EndScreen's "지도로" button returns to the map. Every change calls `Changed()`, which writes the save
  file (only once a party is picked). Also `BattleWon` (`MarkBattleWon`), `InRest` (`EnterRest`/`LeaveRest`),
  `EndRun` (defeat or boss beaten: deletes the save, saves nothing more until `Reset`), `ToSaveData`/`Restore`.
- `SaveSystem` (static, `Map/`) - ONE save file, `Application.persistentDataPath/run_save.json` (JSON via
  `JsonUtility`; `HasSave`, `Save`, `Load`, `Delete`; `Version` 1). `RunSaveData` holds asset NAMES; `SaveLookup`
  finds them again in PartyData (roster + memberPrefabs, with their Deck Preset effects), the RewardPool, the map's Enemy
  Setup rewards and the effects in those setups' enemy decks (entry Deck Preset + prefab's own), so
  renaming an asset breaks old saves for it. Closed mid-battle = 이어하기 restarts that battle from its start (HP as
  saved before it); closed after a win (reward/end screen) = back to the map; closed in the rest room = it opens again,
  but only BEFORE the heal (`RestRoom.Heal` calls `LeaveRest` at once, so no double heal).

## Gotchas learned the hard way
- Never name your own method like a Unity message (`Awake`, `Start`, `Update`, `OnEnable`, `OnDestroy`...) in a MonoBehaviour
  OR ScriptableObject: Unity calls it itself and errors if it takes parameters ("Awake() can not take parameters").
- A MonoBehaviour field whose "unset" meaning is `null` (like `Unit.deckOverride`) must be `[System.NonSerialized]`:
  when Unity reloads scripts in the Editor it can rebuild an unset List as an EMPTY list, even on prefabs. Also treat
  an empty list as "none" in code.
- Read the mouse ONLY through `PointerInput`. It works with the old Input Manager and the new Input
  System. Calling `UnityEngine.Input` directly can throw errors.
- Use current Unity 6 APIs (for example `FindAnyObjectByType`, not `FindObjectOfType` or
  `FindFirstObjectByType`). The built-in font (`UIBuilder.FontOrDefault` falls back to it) has NO
  Korean glyphs, so pass in the project's Korean font.
- In `ResolveRound` the order per card is: actor down -> clash (whiff) -> taunt redirect -> target down
  -> play. The clash comes before the target check so a clash is always announced. Clashes are decided
  per number by `MarkClashes` just before that number's FIRST card plays (not at round start), so HP
  changes earlier in the round count (그림자 reaching 불굴 mid-round). A knocked-out unit's card still clashes.
- The main Canvas is probably Screen Space - Camera, so sprites can draw OVER UI unless the Canvas's
  Order in Layer is higher than the sprites'.
- `HandDisplay` moves its container to the bottom-centre of the root Canvas at runtime and disables
  any Layout Group on it. Hover and lift distances are RATIOS of the card size, scaled by `handScale`.
- Components already in a scene keep their saved Inspector values. A changed code default does not
  update them. Tell me which numbers to type.
- Party order matters: `RunMemory` saves HP, artifacts and placed effects by position (member 1, 2, 3),
  matching `PartyData` order.
- `LoadScene` by name only works for scenes in the Build Profiles list.
- `MapScreen` places nodes/lines in PIXELS from the Canvas size, so it rebuilds itself in `Update` when the
  Canvas size changes (builds can change window size in the first frames). Code-built screens that place
  things by pixel size need the same care.
- Enter Play Mode Options are ON with domain reload OFF, so `static` values survive between Play
  sessions in the Editor. Every static memory (`RunMemory`, `StageMemory`) must reset itself in a
  `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` method.

## Artifacts (agreed design)
- Passive items, each held by ONE party member, kept for the run, lost on defeat/Retry (`RunMemory`).
  They keep working while the holder is knocked out. Only map battles use them.
- Built to grow: `Artifact` (abstract ScriptableObject in `scripts/Artifacts/`) has "moment" methods
  (`MaxHPBonus`, `OnBattleStart`, `IgnoresClash`, `OnBattleWon`, `ModifyCardStrength`); each kind is one subclass script with
  its own Create menu entry (Battle > Artifact > ...). A new kind = a new script; add a moment to
  `Artifact` only if no existing one fits. Moments also: `OnDealtDamage` / `OnHitByAttack` (coroutines, run in `ApplyAttack` after the hit; hpDamage = past the shield). Kinds so far: HealAfterWin, MaxHP, NoEnemyWhiff, StartShield (shield at battle start, round 1 only), Lifesteal 흡혈 (heal % of HP damage dealt), Thorns 가시 (attacker takes fixed damage back via `ApplyDirectDamage`, which never sets off moments), CardStrength (whose cards: Holder/Allies/Enemies; numbers: All/Even/Odd; amount +/-). CardStrength changes only a card's STRENGTH (`BattleSystem.CardStrength`, every holder's artifacts are asked, min 0); speed and the clash check keep the printed number.
- After a won map battle: knocked-out members get up with 1 HP, THEN `OnBattleWon` runs, THEN HP is saved.
- Steps: 1 (DONE) system + 3 kinds. 2 (DONE): `RewardScreen` (code-built panel, in the battle scene)
  after a won map battle, before the end screen: up to 3 random from `EnemySetup.rewards` (not already
  owned), pick 1, choose which member gets it (뒤로 to go back), or 건너뛰기. The boss gives no reward.
  3 (DONE): `ArtifactIcon` (icon, or gold square with the name's first letter; hover shows
  `ArtifactTooltip` with name, holder, description) shown ONLY on the map (after each member's HP line)
  and in battle right after each party member's NAME on their HUD (`BattleHUD.SetArtifacts`; icons are
  children of the name Text and move when 강화/약화 tags change it; assumes a left-aligned name).
  Hover uses EventSystem pointer events, not `PointerInput`.

## Rewards
- Every `Artifact` and `CardEffect` has `rarity` (`Rarity` Common/Uncommon/Rare = 일반/고급/희귀, enum in `RewardPool.cs`).
  A `CardEffect` with `characterSpecific` ticked is skipped by `PickOffers` and the per-fight `effectRewards` (signature cards).
  `RewardPool` asset (`Assets/asset sample/RewardPool.asset`, set in `BattleSystem.rewardPool`) lists every
  winnable artifact and effect; after a won map battle `PickOffers` gives `offerCount` (3) distinct offers: roll a
  rarity by weight (60/30/10) among rarities still present, then a random item of it (owned artifacts excluded).
  No pool set = the old per-fight `EnemySetup.rewards`/`effectRewards`. RewardScreen shows "유물 · 희귀" in the rarity color.
  `BattleSystem.ApplyAttack` is public with `ignoreShield` and an `onDealt` callback for attack effects.

## Effects (agreed design; replaces the old "special cards" and loadout effects)
- ONE kind of thing: an effect asset. `CardEffect` (abstract ScriptableObject in `scripts/Effects/`) with
  `cardName` (read `DisplayName`: Card Name, or the file name if empty/old default "특수 카드"),
  `description`, `icon`, `color`, `target` (`EffectTarget` Enemy/Ally/Self), `usesTurn`, and ONE moment:
  `Play(user, target, strength, played, battle)` (abstract coroutine). One script per kind, menu
  Create > Battle > Effect > ...; a kind's constructor only sets STARTING Inspector values.
- Kinds: HealEffect, ShieldEffect, DamageUpEffect, DamageDownEffect (basic), DoubleAttackEffect 연타 (페르소나: `hits` (2) separate
  attacks of the full strength, so 표식 from hit 1 helps hit 2), BloodPriceEffect 피의 대가 (그림자: `BattleSystem.LoseHP` strength x
  `hpCostMultiplier` (2) past the shield, never below 1 HP, then attack strength x `damageMultiplier` (3)), FullRefillEffect 즉시 보충
  (노인, Self, USES the turn: `ResetHand`, the whole deck incl. itself is back), PetalStageAttackEffect 꽃잎 칼날 (boss: attack for
  strength x `PetalAbility.Stage` (1 + fallen petals; no 꽃잎 ability = 1)), BoostCardEffect 속임수 (트릭스터, Ally incl. self, uses her turn: `BattleSystem.BoostNextCard`
  gives the target's card still to play this round +`boost` (1) on its NUMBER = strength +1 but later, swapping in a copy (`BoostedCopy`)
  and re-sorting the rest (`roundActions`/`roundIndex`, the play-out loop is a `for` now); already played or self = waits in
  `pendingCardBoosts` for that unit's card next round, applied before sorting), PierceAttackEffect 관통 (ignores shields), DrainAttackEffect 흡혈 공격 (heals the HP damage dealt), AllEnemiesAttackEffect 전체 공격 (every living enemy, damagePercent 50; `NeedsLivingTarget` false so a fallen clicked target doesn't cancel it), RefillHandEffect [free]
  (all spent cards back except the played frame), TakeBackEffect [free] (player picks ONE spent card, not
  the played frame and not a RefillHand one; enemies get a random one), PartyCareEffect (Heal or Shield
  every living ally of the user by the strength), TauntEffect 도발 (does nothing the round it is played:
  `SetTaunt(user, strength)` schedules it; at the start of the NEXT round `StartPendingTaunts` (in
  `BeginSelectionPhase`, before `ChooseEnemyCardsEarly`) gives shield = strength and a "도발" HUD tag, and for
  that WHOLE round every card from the other team aimed at that side goes to the taunter, whatever its speed).
  (The last four were "...Card"; renamed with their .meta files kept, so assets stay linked.)
- Every card: number = speed, strength (via `BattleSystem.CardStrength`, artifacts) and clash, for ALL
  effects. `BattleSystem.PlayCard` plays any card (attack, or `effect.Play`; Self effects get a
  "X이(가) 이름 사용!" log line). FREE (party only, `usesTurn` off): `PlayEffectNow` runs it right away
  on the chosen target during selection, then the member still picks a card (undo blocked meanwhile;
  the free card can't be undone). Enemies always treat effects as their play.
- 유혹 (애니마) is a second TauntEffect asset: `shieldMultiplier` 2 and `forcesHighestAttack` on (`SetTaunt(unit, shield, forcesHighest)`,
  `pending...TauntForces` -> `partyTauntForces`/`enemyTauntForces`, cleared at round end). While it is on, `ChooseCardFor` makes every
  enemy play `ForcedHighestCard` (its highest attack or Enemy-effect card; the taunt sends it to her). The player is never forced.
- Taunt: `pendingPartyTaunter` / `pendingEnemyTaunter` (+ shield) wait one round, then become
  `partyTaunter` / `enemyTaunter` (active), applied in the play-out loop and in `ChooseTargetFor`,
  cleared at round end. `IsTaunting` / `IsTauntPending` give the 도발 status icon
  during the taunt round and a see-through "도발 예정" one from playing it until then. While an ENEMY taunts, `ShowTargetsFor`
  lights up only that enemy for party attacks/Enemy effects. Taunt messages name the side (`Announce` is public),
  and each redirected card is logged ("도발: X의 공격이 Y에게 향합니다"). Public helpers for kinds: `ApplyHeal`, `ApplyShield`, `ApplyAttack`, `ApplyDirectDamage`, `LoseHP`,
  `ApplyDamageEffect(giver, target, isUp, rounds)`, `LivingAlliesOf`, `IsPartyMember`, `SetTaunt`,
  `AddLog`, `PickCard`. Unit helpers: `SpendCard`, `SpentCards`, `ReturnCard`, `ReturnSpentCards`.
- Hand: caption = effect name (or `HandDisplay.attackCaption`), color = effect color. An effect icon
  shows in the middle and the number moves to the top-left corner (`CardView`).
- Run: a run starts with the Deck Presets' effects (`Unit.BuildFrames`); `RunMemory` stores only the
  CHANGES (`PlacedEffectsOf`, `PlaceEffect`, `ApplyPlacedEffects` -> `Unit.SetPlacedEffects`). A placed
  effect overwrites its frame for good (log names the destroyed one). `EnemySetup.effectRewards`
  (formerly `specialCardRewards`) is offered with the artifacts; effects may be won more than once.
  The map shows icons only for PLACED effects, not preset ones.
- Steps: 1 (DONE). 2 (DONE). 3 (DONE, untested): removed the Loadout node type (the map's Loadout
  node became Empty), the Loadout scene, `LoadoutScene`/`LoadoutMemory` and the end screen's loadout button.

## Map: agreed next steps (in this order)
- Step 2 (DONE): party HP carries over; knocked-out members come back with 1 HP.
- Step 3 (a Loadout node type) was built and later REMOVED with the effects redesign.
- Later: lore room, shop and treasure node types (shops/treasure will place effects; they will replace or join `Empty`).

## Ideas not built yet (ask me before starting any)
- Card reveal before attacks play out (style not chosen: all at once, each before its attack, or all with order shown).
- Limits on how many effects per deck.
- Keyboard shortcuts for the hand; fullscreen letterboxing.
- Regenerate the Korean-commented scripts at the end of the project.
