using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// WHAT THIS FILE IS
// Simple code-made animations so you can see who is attacking whom.
// There are no Animator controllers or animation clips: everything is done by
// moving, shaking and tinting the units over a short time.
//
// THE ANIMATIONS
//   Attack  The attacker lunges toward its target, the hit lands (the HP
//           bar drops right then), the target shakes and flashes red while the
//           attacker steps back. The attacker's HUD glows gold and the
//           target's HUD glows red until it's over.
//   Clash   Units whose cards were cancelled rush to the middle, bump (flash
//           white, shake, "충돌!") and are knocked back (PlayWhiff).
//   Shield  Like a heal: both panels light up, the shield appears next to the
//           HP, and the unit flashes blue. An attack a shield fully blocks makes
//           the target flash blue instead of red.
//   Heal    Both panels light up, the HP bar rises, and the healed unit
//           flashes green. (No lunge, since nobody is being hit.)
//   Death   A unit that is knocked out tips over, sinks a little and fades
//           away, and its info panel goes grey.
//   Revive  The death backwards: it rises, fades back in and flashes gold.
//
// HOW TO USE IT
// Add this script to any object (the Battle System object is a good spot), then
// drag it into the "Battle Animator" field on Battle System. Leave that field
// empty and the battle simply plays without animation.
//
// All the numbers below show up in the Inspector so you can tune the feel.
public class BattleAnimator : MonoBehaviour
{
    [Header("Attacker lunge")]
    // How far the attacker travels toward its target.
    // 0 = doesn't move, 0.5 = halfway there, 1 = all the way to the target.
    [Range(0f, 1f)]
    public float lungeFraction = 0.4f;
    public float lungeTime = 0.2f;   // seconds to reach the target
    public float returnTime = 0.25f; // seconds to step back

    [Header("Target reaction")]
    // How wide the shake is, as a fraction of the unit's own width.
    // (Using a fraction means it looks right however big your sprites are.)
    public float shakeFraction = 0.15f;
    public float shakeTime = 0.3f;
    public float flashTime = 0.25f;
    public Color hitFlashColor = Color.red;

    [Header("Clash (cancelled attacks)")]
    public Color clashFlashColor = Color.white;
    // The whiff: every unit whose card was cancelled rushes toward the middle
    // of the battlefield, they bump, and everyone is knocked back home.
    // Rush Fraction = how far toward the middle (0 = stays, 1 = all the way).
    public float whiffRushFraction = 0.55f;
    public float whiffRushTime = 0.22f;  // seconds to get there
    public float whiffHoldTime = 0.12f;  // the short freeze at the bump
    public float whiffReturnTime = 0.3f; // seconds to be knocked back home

    [Header("Heal")]
    public float healWindUp = 0.2f;  // short pause before the heal lands
    public Color healFlashColor = new Color(0.4f, 1f, 0.4f);

    [Header("Shield")]
    // The flash for a shield being given, and for an attack a shield fully blocked.
    public Color shieldFlashColor = new Color(0.45f, 0.7f, 1f);

    [Header("Damage Up / Down")]
    public Color damageUpFlashColor = new Color(1f, 0.6f, 0.2f);   // orange
    public Color damageDownFlashColor = new Color(0.7f, 0.4f, 1f); // purple

    [Header("Death")]
    public float deathTime = 0.8f;   // seconds the whole fall takes
    public float tipAngle = 90f;     // how far it tips over, in degrees (0 = doesn't tip)
                                     // How far it sinks, as a fraction of the unit's own width.
    public float sinkFraction = 0.25f;

    [Header("Revive")]
    public float reviveTime = 0.8f;  // seconds the whole stand-up takes
    public Color reviveFlashColor = new Color(1f, 0.95f, 0.5f); // golden

    // What each fallen unit looked like BEFORE it fell, so PlayRevive can put
    // it back exactly. Filled in by PlayDeath.
    private class FallenLook
    {
        public Vector3 position;
        public Quaternion rotation;
        public SpriteRenderer[] sprites;
        public Color[] spriteColors;
        public Graphic[] graphics;
        public Color[] graphicColors;
    }
    private Dictionary<Unit, FallenLook> fallenLooks = new Dictionary<Unit, FallenLook>();

    // ---------- THE ATTACK ----------

    // Plays the whole attack.
    //   attacker / defender       = the two units
    //   attackerHUD / defenderHUD = their info panels (may be null)
    //   onImpact                  = a function to run at the exact moment the hit
    //                               lands, so the damage and HP bar change then
    public IEnumerator PlayAttack(Unit attacker, Unit defender,
        BattleHUD attackerHUD, BattleHUD defenderHUD, System.Action onImpact,
        bool fullyBlocked = false)
    {
        // Light up both panels so it's clear who is involved.
        if (attackerHUD != null) attackerHUD.SetActiveTurn(true);
        // A fully blocked attack glows blue (the shield held) instead of red.
        if (defenderHUD != null)
        {
            if (fullyBlocked)
                defenderHUD.SetShielded(true);
            else
                defenderHUD.SetHit(true);
        }

        Transform body = attacker.transform;
        Vector3 start = body.position;

        // The point the attacker lunges to: part of the way toward the target.
        Vector3 impactPoint = Vector3.Lerp(start, defender.transform.position, lungeFraction);

        // 1) The attacker lunges forward.
        yield return MoveTo(body, start, impactPoint, lungeTime);

        // 2) IMPACT: the hit lands, so apply the damage now.
        if (onImpact != null)
            onImpact();

        // Start the target's reaction. Starting a coroutine lets two animations
        // run at the same time (the shake, the flash, and the attacker stepping back).
        Coroutine shake = StartCoroutine(Shake(defender.transform, GetWidth(defender) * shakeFraction, shakeTime));
        // Red for a hit, blue when the shield took all of it.
        Color reactionColor = fullyBlocked ? shieldFlashColor : hitFlashColor;
        Coroutine flash = StartCoroutine(Flash(defender, reactionColor, flashTime));

        // 3) The attacker steps back while the target reacts.
        yield return MoveTo(body, impactPoint, start, returnTime);

        // Wait for the reactions to finish too (they may take longer than the step back).
        yield return shake;
        yield return flash;

        // Turn the panel glows off again.
        if (attackerHUD != null) attackerHUD.SetActiveTurn(false);
        if (defenderHUD != null)
        {
            defenderHUD.SetHit(false);
            defenderHUD.SetShielded(false);
        }
    }

    // ---------- THE HEAL ----------

    // Plays a heal. There's no lunge: the healer's panel and the target's
    // panel light up, the heal lands (the HP bar rises right then), and the
    // target flashes green.
    //   target                    = the unit being healed
    //   healerHUD / targetHUD     = their info panels (may be null)
    //   onImpact                  = a function to run at the moment the heal lands
    public IEnumerator PlayHeal(Unit target, BattleHUD healerHUD,
        BattleHUD targetHUD, System.Action onImpact)
    {
        if (healerHUD != null) healerHUD.SetActiveTurn(true);
        if (targetHUD != null) targetHUD.SetHealed(true);

        // A short beat so you can see who is healing whom.
        yield return new WaitForSeconds(healWindUp);

        // The heal lands: restore the HP now.
        if (onImpact != null)
            onImpact();

        // Green flash on the healed unit. (This runs the Flash coroutine and waits for it.)
        yield return Flash(target, healFlashColor, flashTime);

        if (healerHUD != null) healerHUD.SetActiveTurn(false);
        if (targetHUD != null) targetHUD.SetHealed(false);
    }

    // ---------- THE SHIELD ----------

    // Plays a shield being given. Like a heal there is no lunge: both panels
    // light up (blue for the one receiving), the shield lands (the number next to
    // the HP appears right then), and the target flashes blue.
    //   target                    = the unit receiving the shield
    //   giverHUD / targetHUD      = their info panels (may be null)
    //   onImpact                  = a function to run at the moment the shield lands
    public IEnumerator PlayShield(Unit target, BattleHUD giverHUD,
        BattleHUD targetHUD, System.Action onImpact)
    {
        if (giverHUD != null) giverHUD.SetActiveTurn(true);
        if (targetHUD != null) targetHUD.SetShielded(true);

        // A short beat so you can see who is shielding whom.
        yield return new WaitForSeconds(healWindUp);

        // The shield lands now.
        if (onImpact != null)
            onImpact();

        yield return Flash(target, shieldFlashColor, flashTime);

        if (giverHUD != null) giverHUD.SetActiveTurn(false);
        if (targetHUD != null) targetHUD.SetShielded(false);
    }

    // ---------- DAMAGE UP / DOWN ----------

    // Plays a Damage Up or Damage Down being given. It works like the shield:
    // both panels light up, the effect lands, and the target flashes orange
    // (up) or purple (down).
    //   target               = the unit receiving the effect
    //   giverHUD / targetHUD = their info panels (may be null)
    //   isUp                 = true for Damage Up, false for Damage Down
    //   onImpact             = a function to run at the moment the effect lands
    public IEnumerator PlayDamageEffect(Unit target, BattleHUD giverHUD,
        BattleHUD targetHUD, bool isUp, System.Action onImpact)
    {
        if (giverHUD != null) giverHUD.SetActiveTurn(true);
        if (targetHUD != null) targetHUD.SetDamageEffectGlow(true, isUp);

        // A short beat so you can see who is affecting whom.
        yield return new WaitForSeconds(healWindUp);

        if (onImpact != null)
            onImpact();

        yield return Flash(target, isUp ? damageUpFlashColor : damageDownFlashColor, flashTime);

        if (giverHUD != null) giverHUD.SetActiveTurn(false);
        if (targetHUD != null) targetHUD.SetDamageEffectGlow(false, isUp);
    }

    // ---------- THE CLASH ----------

    // Every unit in the list shakes and flashes at once.
    public IEnumerator PlayClash(List<Unit> units)
    {
        List<Coroutine> running = new List<Coroutine>();

        foreach (Unit unit in units)
        {
            running.Add(StartCoroutine(Shake(unit.transform, GetWidth(unit) * shakeFraction, shakeTime)));
            running.Add(StartCoroutine(Flash(unit, clashFlashColor, flashTime)));
        }

        // Wait until every one of them has finished.
        foreach (Coroutine c in running)
            yield return c;
    }

    // The whiff (cards cancelled by a same-number clash): every unit in the
    // list rushes toward "center" at the same time, they bump (flash white,
    // shake, and onImpact runs, e.g. a "충돌!" pop-up), then they are knocked
    // back to where they started.
    //   units    = the units whose cards were cancelled
    //   center   = the middle of the battlefield, in the world
    //   onImpact = optional: run once at the moment of the bump
    public IEnumerator PlayWhiff(List<Unit> units, Vector3 center, System.Action onImpact)
    {
        // Each unit's start and the point it rushes to (its own depth "z" is
        // kept, so it never moves in front of or behind other things).
        List<Vector3> starts = new List<Vector3>();
        List<Vector3> targets = new List<Vector3>();
        foreach (Unit unit in units)
        {
            Vector3 start = unit.transform.position;
            Vector3 middle = new Vector3(center.x, center.y, start.z);
            starts.Add(start);
            targets.Add(Vector3.Lerp(start, middle, whiffRushFraction));
        }

        // 1) Everyone rushes in together. (StartCoroutine runs them side by
        //    side; then we wait for each one.)
        List<Coroutine> running = new List<Coroutine>();
        for (int i = 0; i < units.Count; i++)
            running.Add(StartCoroutine(MoveTo(units[i].transform, starts[i], targets[i], whiffRushTime)));
        foreach (Coroutine c in running)
            yield return c;

        // 2) The bump: flash white and shake, all at once.
        if (onImpact != null)
            onImpact();

        running.Clear();
        foreach (Unit unit in units)
        {
            running.Add(StartCoroutine(Shake(unit.transform, GetWidth(unit) * shakeFraction, shakeTime)));
            running.Add(StartCoroutine(Flash(unit, clashFlashColor, flashTime)));
        }
        yield return new WaitForSeconds(whiffHoldTime);
        foreach (Coroutine c in running)
            yield return c;

        // 3) Knocked back home.
        running.Clear();
        for (int i = 0; i < units.Count; i++)
            running.Add(StartCoroutine(MoveTo(units[i].transform, targets[i], starts[i], whiffReturnTime)));
        foreach (Coroutine c in running)
            yield return c;
    }

    // ---------- THE DEATH ----------

    // The unit tips over, sinks and fades out. Afterward it stays invisible.
    //   unit = the unit that was knocked out
    //   hud  = its info panel, which goes grey (may be null)
    public IEnumerator PlayDeath(Unit unit, BattleHUD hud)
    {
        // Grey out the info panel right away.
        if (hud != null)
            hud.SetDefeated(true);

        Transform body = unit.transform;
        Vector3 startPosition = body.position;
        Quaternion startRotation = body.rotation;
        float sinkDistance = GetWidth(unit) * sinkFraction;

        // Remember every color so we can fade each one from where it started.
        SpriteRenderer[] sprites = unit.GetComponentsInChildren<SpriteRenderer>();
        Graphic[] graphics = unit.GetComponentsInChildren<Graphic>();
        Color[] spriteColors = sprites.Select(s => s.color).ToArray();
        Color[] graphicColors = graphics.Select(g => g.color).ToArray();

        // Remember how it looked, in case it is revived later.
        fallenLooks[unit] = new FallenLook
        {
            position = startPosition,
            rotation = startRotation,
            sprites = sprites,
            spriteColors = spriteColors,
            graphics = graphics,
            graphicColors = graphicColors
        };

        float elapsed = 0f;

        while (elapsed < deathTime)
        {
            elapsed += Time.deltaTime;

            // progress goes from 0 (just started) to 1 (finished), easing in and out.
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / deathTime));

            // Tip over: turn around the z axis (the one pointing at the camera in 2D).
            body.rotation = startRotation * Quaternion.Euler(0f, 0f, tipAngle * progress);

            // Sink downward.
            body.position = startPosition + new Vector3(0f, -sinkDistance * progress, 0f);

            // Fade: the closer to the end, the more see-through (alpha goes to 0).
            SetAlpha(sprites, spriteColors, graphics, graphicColors, 1f - progress);

            yield return null;
        }

        // Finish completely invisible, whatever the last frame did.
        SetAlpha(sprites, spriteColors, graphics, graphicColors, 0f);
    }

    // ---------- THE REVIVE ----------

    // The death played backwards: the unit rises, stands up straight and fades
    // back in, then flashes gold, and its info panel stops being grey.
    //   unit = the unit coming back
    //   hud  = its info panel (may be null)
    public IEnumerator PlayRevive(Unit unit, BattleHUD hud)
    {
        if (hud != null)
            hud.SetDefeated(false);

        FallenLook look;
        if (!fallenLooks.TryGetValue(unit, out look))
            yield break; // it never played a death here, so nothing to undo
        fallenLooks.Remove(unit);

        Transform body = unit.transform;
        Vector3 fallenPosition = body.position;
        Quaternion fallenRotation = body.rotation;

        float elapsed = 0f;

        while (elapsed < reviveTime)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / reviveTime));

            // Lerp = "blend between two values": 0 = the first, 1 = the second.
            body.position = Vector3.Lerp(fallenPosition, look.position, progress);
            body.rotation = Quaternion.Lerp(fallenRotation, look.rotation, progress);
            SetAlpha(look.sprites, look.spriteColors, look.graphics, look.graphicColors, progress);

            yield return null;
        }

        // Finish exactly as it was before the fall.
        body.position = look.position;
        body.rotation = look.rotation;
        SetAlpha(look.sprites, look.spriteColors, look.graphics, look.graphicColors, 1f);

        yield return Flash(unit, reviveFlashColor, flashTime);
    }

    // ---------- BUILDING BLOCKS ----------

    // Sets every sprite and UI image to a fraction of its ORIGINAL opacity.
    // 1 = unchanged, 0.5 = half see-through, 0 = invisible.
    void SetAlpha(SpriteRenderer[] sprites, Color[] spriteColors,
        Graphic[] graphics, Color[] graphicColors, float factor)
    {
        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] == null) continue;

            Color c = spriteColors[i];
            c.a = spriteColors[i].a * factor;
            sprites[i].color = c;
        }

        for (int i = 0; i < graphics.Length; i++)
        {
            if (graphics[i] == null) continue;

            Color c = graphicColors[i];
            c.a = graphicColors[i].a * factor;
            graphics[i].color = c;
        }
    }

    // Slides a Transform from one position to another over "duration" seconds.
    IEnumerator MoveTo(Transform t, Vector3 from, Vector3 to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            // Time.deltaTime = how many seconds passed since the last frame.
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration); // 0 at the start, 1 at the end

            // SmoothStep eases the motion: gentle start, gentle stop.
            t.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, progress));

            yield return null; // wait one frame, then continue the loop
        }

        t.position = to; // land exactly on the end point
    }

    // Wobbles a Transform left and right, fading out, then puts it back.
    IEnumerator Shake(Transform t, float amount, float duration)
    {
        // The 화면 흔들림 option is off: stand still for the same time instead,
        // so the flash and everything else keep their timing.
        if (!GameSettings.ScreenShake)
        {
            yield return new WaitForSeconds(duration);
            yield break; // "yield break" = this coroutine ends here
        }

        Vector3 start = t.position;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            // The shake gets weaker as time passes (1 at the start, 0 at the end).
            float strength = 1f - elapsed / duration;

            // Mathf.Sin makes a smooth back-and-forth wave. The 60 is the speed.
            float offset = Mathf.Sin(elapsed * 60f) * amount * strength;

            t.position = start + new Vector3(offset, 0f, 0f);
            yield return null;
        }

        t.position = start; // always finish exactly where it began
    }

    // Briefly tints a unit a color, then restores its original colors.
    // Works for units drawn with SpriteRenderers or with UI Images.
    IEnumerator Flash(Unit unit, Color flashColor, float duration)
    {
        SpriteRenderer[] sprites = unit.GetComponentsInChildren<SpriteRenderer>();
        Graphic[] graphics = unit.GetComponentsInChildren<Graphic>();

        // Remember the original colors so we can put them back.
        Color[] spriteColors = sprites.Select(s => s.color).ToArray();
        Color[] graphicColors = graphics.Select(g => g.color).ToArray();

        foreach (SpriteRenderer s in sprites) s.color = flashColor;
        foreach (Graphic g in graphics) g.color = flashColor;

        yield return new WaitForSeconds(duration);

        // Restore. (The "!= null" check protects against objects destroyed meanwhile.)
        for (int i = 0; i < sprites.Length; i++)
            if (sprites[i] != null) sprites[i].color = spriteColors[i];

        for (int i = 0; i < graphics.Length; i++)
            if (graphics[i] != null) graphics[i].color = graphicColors[i];
    }

    // How wide a unit looks on screen, used to size the shake.
    float GetWidth(Unit unit)
    {
        // A Renderer (like a SpriteRenderer) knows its size in the world.
        Renderer r = unit.GetComponentInChildren<Renderer>();
        if (r != null)
            return r.bounds.size.x;

        // A UI element has a RectTransform with its own width.
        RectTransform rt = unit.GetComponentInChildren<RectTransform>();
        if (rt != null)
            return rt.rect.width * rt.lossyScale.x;

        return 1f; // fallback if we can't tell
    }
}