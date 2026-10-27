using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// WHAT THIS FILE IS
// This shows the player's cards as a row of clickable buttons.
// Put it on the HandContainer object (the one with the Horizontal Layout Group).
// It creates one button for each card in the hand it is given, so the
// hand can be any size. Only ONE of these exists, shared by the whole party.
public class HandDisplay : MonoBehaviour
{
    // The button design to copy for each card. Drag your card button
    // prefab here in the Inspector. A "prefab" is a saved, reusable object.
    public GameObject cardButtonPrefab;

    // The object the new buttons get placed inside.
    // If you leave this empty, it uses the object this script is on.
    public Transform container;

    // Heal cards are tinted this color so you can tell them from attack cards
    // at a glance. (It tints the button's own Image.)
    public Color healCardColor = new Color(0.6f, 1f, 0.7f);

    // Awake() runs once, automatically, when the object first loads.
    void Awake()
    {
        // "transform" means "the Transform of the object this script is on".
        if (container == null)
            container = transform;
    }

    // Shows one button per card.
    //   hand           = the cards to show
    //   onCardChosen   = a function to call when the player clicks a card.
    //                    System.Action<Card> means "a function that takes one card".
    public void Show(List<Card> hand, System.Action<Card> onCardChosen)
    {
        // Remove any buttons left over from the last time.
        Clear();

        // Safety check: without a prefab we can't make buttons.
        if (cardButtonPrefab == null)
        {
            Debug.LogError("HandDisplay: Card Button Prefab is not assigned.");
            return;
        }

        // "foreach" repeats the code below once for each card in the hand.
        foreach (Card card in hand)
        {
            // Instantiate = make a copy of the prefab, placed inside "container".
            GameObject buttonGO = Instantiate(cardButtonPrefab, container);

            // Find the Text inside the button and write the card's label on it.
            Text label = buttonGO.GetComponentInChildren<Text>();
            if (label != null)
                label.text = card.Label;

            // Tint heal cards so they stand out.
            Image image = buttonGO.GetComponent<Image>();
            if (image != null && card.effect == CardEffect.Heal)
                image.color = healCardColor;

            Button button = buttonGO.GetComponent<Button>();

            // We copy the card into a new variable first, so each button is
            // tied to ITS OWN card even though the loop keeps moving on.
            Card capturedCard = card;

            // "() => ..." is a tiny unnamed function. It runs later, when
            // the button is clicked, and tells the caller which card was picked.
            button.onClick.AddListener(() => onCardChosen(capturedCard));
        }
    }

    // Deletes every button currently in the container.
    public void Clear()
    {
        // Looping over a Transform gives you each of its children.
        foreach (Transform child in container)
            Destroy(child.gameObject);
    }
}