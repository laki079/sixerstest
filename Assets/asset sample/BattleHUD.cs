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

    // A Button on this same panel, so clicking the panel counts as a click.
    // Only enemy HUDs need this (party HUDs are never clicked).
    public Button selfButton;

    // ---------- PRIVATE (remembered by the script) ----------
    private Image panelBackground; // the panel's background picture
    private Color normalColor;     // its original color, so we can restore it

    // Awake() runs once when the HUD first loads.
    void Awake()
    {
        // GetComponent finds another component on the SAME object.
        panelBackground = GetComponent<Image>();

        // Remember the starting color, so "turn the highlight off"
        // can put it back exactly how it was.
        if (panelBackground != null)
            normalColor = panelBackground.color;
    }

    // Turns the gold "your turn" highlight on or off.
    public void SetActiveTurn(bool isActive)
    {
        if (panelBackground == null)
            return;

        // "a ? b : c" means "if a then b, else c".
        panelBackground.color = isActive ? activeTurnColor : normalColor;
    }

    // Makes the panel clickable as an attack target (and tints it green).
    //   targetable = true to turn targeting on, false to turn it off
    //   onSelected = the function to run when the panel is clicked
    public void SetTargetable(bool targetable, System.Action onSelected)
    {
        if (panelBackground != null)
            panelBackground.color = targetable ? targetableColor : normalColor;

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

    // Fills in the panel for a unit (called once when the battle starts).
    public void SetHUD(Unit unit)
    {
        nameText.text = unit.unitName;
        levelText.text = "Lvl " + unit.unitLevel;
        hpSlider.maxValue = unit.maxHP;
        hpSlider.value = unit.currentHP;

        if (hpText != null)
            hpText.text = unit.currentHP + "/" + unit.maxHP;
    }

    // Updates the HP bar and text after a hit (called every time HP changes).
    public void SetHP(int hp)
    {
        hpSlider.value = hp;

        // (int) turns the slider's decimal max value into a whole number.
        if (hpText != null)
            hpText.text = hp + "/" + (int)hpSlider.maxValue;
    }
}