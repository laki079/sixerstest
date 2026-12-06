using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// WHAT THIS FILE IS
// One BattleHUD is the information panel for ONE unit: its name, level,
// and HP bar. It can also glow gold ("it's this unit's turn") or green
// ("you can click me to attack me"). It only displays things. All the
// battle decisions are made in BattleSystem.
public class BattleHUD : MonoBehaviour
{
    // ---------- THINGS TO DRAG IN (Inspector) ----------
    public Text nameText;
    public Text levelText;
    public Slider hpSlider;
    public Text hpText; // shows "25/25" next to the slider

    // ---------- HIGHLIGHT COLORS ----------
    // Color(red, green, blue) uses numbers from 0 to 1.
    // Color used while it's this unit's turn to pick a card.
    public Color activeTurnColor = new Color(1f, 0.85f, 0.4f);

    // Color used while this panel can be clicked as an attack target.
    public Color targetableColor = new Color(0.6f, 1f, 0.6f);

    // Color used while this unit is being hit by an attack (a soft red).
    public Color hitColor = new Color(1f, 0.55f, 0.55f);

    // Color used while this unit is being healed (a soft green).
    public Color healColor = new Color(0.55f, 0.95f, 0.7f);

    // Color used while this unit is being given a shield (a soft blue).
    public Color shieldColor = new Color(0.6f, 0.8f, 1f);

    // Color of the HP text while this unit has a shield.
    public Color shieldTextColor = new Color(0.2f, 0.45f, 1f);

    // Color used while this unit is receiving Damage Up / Damage Down.
    public Color damageUpColor = new Color(1f, 0.75f, 0.45f);
    public Color damageDownColor = new Color(0.8f, 0.65f, 1f);

    // Colors of the "강화2" / "약화1" tags shown after the unit's name, written
    // as hex codes (#RRGGBB) because they go inside rich-text tags.
    public string damageUpTagColor = "#FF9933";
    public string damageDownTagColor = "#B27FFF";

    // The "표식" tag shown while this unit is marked (see MarkEffect).
    public string markTagText = "표식";
    public string markTagColor = "#FF4433";

    // The "도발" tag shown during the round this unit is taunting.
    public string tauntTagText = "도발";
    public string tauntTagColor = "#3399FF";

    // How big the artifact icons after the name are (party members only).
    public float artifactIconSize = 28f;

    // Color the panel stays once this unit has been knocked out (grey).
    public Color defeatedColor = new Color(0.5f, 0.5f, 0.5f);

    // A Button on this same panel, so clicking the panel counts as a click.
    // Only enemy HUDs need this (party HUDs are never clicked).
    public Button selfButton;

    // ---------- PRIVATE (remembered by the script) ----------
    private Image panelBackground; // the panel's background picture
    private Color normalColor;     // its original color, so we can restore it
    private bool defeated;         // true once this unit has been knocked out
    private bool isTargetable;     // true while this panel can be picked as a target
    private System.Action onTargetSelected; // what to do when it is picked

    // What the HP text shows. Kept here so the HP and the shield can each
    // update on their own and the text is always rebuilt correctly.
    private int shownHP;
    private int shownMax;
    private int shownShield;
    private Color hpTextNormalColor;

    // The unit's plain name, so the Damage Up / Down tags can be added and
    // removed without losing it.
    private string baseName;

    // What the name line shows: a name given by the ability (like a form,
    // "" = the normal name) and the Damage Up / Down rounds. Kept so either can
    // change without losing the other.
    private string abilityName = "";
    private int shownUpRounds;
    private int shownDownRounds;
    private bool marked;
    private bool taunting;

    // The artifact icons shown after the name, so they can be moved when the
    // name text changes (for example when a "강화2" tag is added).
    private List<ArtifactIcon> artifactIcons = new List<ArtifactIcon>();

    // Awake() runs once when the HUD first loads.
    void Awake()
    {
        // GetComponent finds another component on the SAME object.
        panelBackground = GetComponent<Image>();

        // Remember the starting color, so "turn the highlight off"
        // can put it back exactly how it was.
        if (panelBackground != null)
            normalColor = panelBackground.color;

        // Remember the HP text's color too, so it can return from blue.
        if (hpText != null)
            hpTextNormalColor = hpText.color;
    }

    // The ONE place the panel's color is set. A defeated unit's panel stays grey
    // no matter which highlight is asked for, so later highlights (like the
    // "turn every gold glow off" reset each round) can't undo the grey.
    void SetPanelColor(Color color)
    {
        if (panelBackground == null)
            return;

        panelBackground.color = defeated ? defeatedColor : color;
    }

    // Greys the panel out for good once the unit has been knocked out.
    public void SetDefeated(bool isDefeated)
    {
        defeated = isDefeated;
        SetPanelColor(normalColor);
    }

    // Turns the gold "your turn" highlight on or off.
    public void SetActiveTurn(bool isActive)
    {
        // "a ? b : c" means "if a then b, else c".
        SetPanelColor(isActive ? activeTurnColor : normalColor);
    }

    // Turns the red "being hit" highlight on or off.
    public void SetHit(bool isHit)
    {
        SetPanelColor(isHit ? hitColor : normalColor);
    }

    // Turns the green "being healed" highlight on or off.
    public void SetHealed(bool isHealed)
    {
        SetPanelColor(isHealed ? healColor : normalColor);
    }

    // Turns the blue "being given a shield" highlight on or off.
    public void SetShielded(bool isShielded)
    {
        SetPanelColor(isShielded ? shieldColor : normalColor);
    }

    // Turns the orange (Damage Up) or purple (Damage Down) highlight on or off.
    public void SetDamageEffectGlow(bool isOn, bool isUp)
    {
        SetPanelColor(isOn ? (isUp ? damageUpColor : damageDownColor) : normalColor);
    }

    // Shows a party member's artifacts as small icons right after their name
    // (hover one to read it). Called by BattleSystem; an empty list removes them.
    public void SetArtifacts(List<Artifact> artifacts)
    {
        // Remove the old icons.
        foreach (ArtifactIcon icon in artifactIcons)
        {
            if (icon != null)
                Destroy(icon.gameObject);
        }
        artifactIcons.Clear();

        if (nameText == null)
            return;

        // The icons are children of the name text, so they move with it.
        RectTransform nameRect = nameText.rectTransform;

        foreach (Artifact artifact in artifacts)
        {
            ArtifactIcon icon = ArtifactIcon.Create(nameRect, artifact, baseName, nameText.font,
                artifactIconSize, Vector2.zero);
            artifactIcons.Add(icon);
        }

        PlaceArtifactIcons();
    }

    // Lines the artifact icons up just after the end of the name, centred on it.
    // (This assumes the name text is left-aligned, as it is now.)
    void PlaceArtifactIcons()
    {
        if (nameText == null)
            return;

        // preferredWidth = how wide the words really are (the box can be wider).
        float x = nameText.preferredWidth + 8f;
        float y = -(nameText.rectTransform.rect.height - artifactIconSize) / 2f;

        foreach (ArtifactIcon icon in artifactIcons)
        {
            if (icon == null)
                continue;

            ((RectTransform)icon.transform).anchoredPosition = new Vector2(x, y);
            x += artifactIconSize + 4f;
        }
    }

    // Shows how many rounds of Damage Up / Down are left, after the unit's name,
    // like "대충돌 강화2". 0 = not shown.
    // The <color=...> tags are "rich text": legacy Text can color part of a
    // line this way, as long as Rich Text is ticked on the Text (it is by default).
    // An ability can replace the name itself (see SetShownName).
    public void SetDamageEffects(int upRounds, int downRounds)
    {
        if (nameText == null)
            return;

        shownUpRounds = upRounds;
        shownDownRounds = downRounds;

        string text = string.IsNullOrEmpty(abilityName) ? baseName : abilityName;

        if (upRounds > 0)
            text += " <color=" + damageUpTagColor + ">강화" + upRounds + "</color>";

        if (downRounds > 0)
            text += " <color=" + damageDownTagColor + ">약화" + downRounds + "</color>";

        if (marked)
            text += " <color=" + markTagColor + ">" + markTagText + "</color>";

        if (taunting)
            text += " <color=" + tauntTagColor + ">" + tauntTagText + "</color>";

        nameText.text = text;

        // The name got longer or shorter, so move the artifact icons to match.
        PlaceArtifactIcons();
    }

    // Shows the "표식" tag after the name while this unit is marked.
    public void SetMarked(bool isMarked)
    {
        marked = isMarked;
        SetDamageEffects(shownUpRounds, shownDownRounds); // redraw the name line
    }

    // Shows the "도발" tag after the name during the round this unit taunts.
    public void SetTaunting(bool isTaunting)
    {
        taunting = isTaunting;
        SetDamageEffects(shownUpRounds, shownDownRounds); // redraw the name line
    }

    // Shows a name given by the unit's ability INSTEAD of its own name (see
    // CharacterAbility.ShownName), for example the current form. "" = the
    // normal name again.
    public void SetShownName(string shownName)
    {
        abilityName = shownName;
        SetDamageEffects(shownUpRounds, shownDownRounds); // redraw the name line
    }

    // Makes the panel clickable as an attack target (and tints it green).
    //   targetable = true to turn targeting on, false to turn it off
    //   onSelected = the function to run when the panel is clicked
    public void SetTargetable(bool targetable, System.Action onSelected)
    {
        SetPanelColor(targetable ? targetableColor : normalColor);

        // Remember the state, so a dragged card can be dropped on this panel too
        // (see ContainsScreenPoint and SelectAsTarget below). This works even
        // when the panel has no Button.
        isTargetable = targetable;
        onTargetSelected = targetable ? onSelected : null;

        if (selfButton == null)
            return;

        // Only clickable while targeting is on.
        selfButton.interactable = targetable;

        // Remove old click actions first so they don't pile up and fire twice.
        selfButton.onClick.RemoveAllListeners();

        // "() => onSelected()" is a tiny unnamed function that runs on click.
        if (targetable && onSelected != null)
            selfButton.onClick.AddListener(() => onSelected());
    }

    // True while this panel is glowing as a valid target.
    public bool IsTargetable
    {
        get { return isTargetable; }
    }

    // True if a point on the screen (in pixels) is inside this panel. Used to
    // find out which panel a dragged card was dropped on.
    public bool ContainsScreenPoint(Vector2 screenPoint)
    {
        Canvas canvas = GetComponentInParent<Canvas>();

        // "Screen Space - Overlay" canvases need no camera. Others use their own.
        Camera cam = null;
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            cam = canvas.worldCamera;

        return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, screenPoint, cam);
    }

    // Does exactly what clicking this panel does (when it is a valid target).
    public void SelectAsTarget()
    {
        if (isTargetable && onTargetSelected != null)
            onTargetSelected();
    }

    // Fills in the panel for a unit (called once when the battle starts).
    public void SetHUD(Unit unit)
    {
        baseName = unit.unitName;
        nameText.text = unit.unitName;
        levelText.text = "Lvl " + unit.unitLevel;
        hpSlider.maxValue = unit.maxHP;
        hpSlider.value = unit.currentHP;

        shownHP = unit.currentHP;
        shownMax = unit.maxHP;
        shownShield = unit.Shield;
        RefreshHPText();
    }

    // Updates the HP bar and text after a hit or a heal (called every time HP changes).
    public void SetHP(int hp)
    {
        hpSlider.value = hp;

        shownHP = hp;
        RefreshHPText();
    }

    // Updates the shield shown next to the HP. 0 means no shield.
    public void SetShield(int shield)
    {
        shownShield = shield;
        RefreshHPText();
    }

    // Rebuilds the HP text. With a shield it reads like "12/12 +4" in blue,
    // where the +4 is the shield. Change the format here if you like.
    void RefreshHPText()
    {
        if (hpText == null)
            return;

        string text = shownHP + "/" + shownMax;

        if (shownShield > 0)
            text += " +" + shownShield;

        hpText.text = text;

        // Blue while shielded, normal otherwise.
        hpText.color = (shownShield > 0) ? shieldTextColor : hpTextNormalColor;
    }
}