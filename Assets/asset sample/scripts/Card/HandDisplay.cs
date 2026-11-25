using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// =====================================================================
// WHAT THIS FILE IS
// The player's hand, drawn as a fan of cards at the bottom of the screen,
// in the style of Slay the Spire.
//
// HOW IT FEELS TO USE
//   Hover     the card lifts and grows, and its neighbours spread apart.
//   Click     the card is "picked": it rises to the middle and a curved arrow
//             follows your mouse. The valid targets glow. Click one to play.
//   Drag      press on a card and drag. The arrow follows the mouse. Let go
//             on a glowing target to play, or anywhere else to cancel.
//   Cancel    right-click, click empty space, or click the picked card again.
//
// WHO DECIDES WHAT
// This script only handles how the hand LOOKS and FEELS. The rules (which
// targets are valid, spending the card, etc.) stay in BattleSystem. They talk
// through the four "events" below, which BattleSystem connects in Start().
//
// SETUP IN THE EDITOR
//   - Put this on the HandContainer object.
//   - By default ("Center On Screen") the hand moves itself to the bottom-centre
//     of the screen when the battle starts, and switches off any Layout Group
//     on the container (this script places the cards itself). Turn Center On
//     Screen off if you'd rather place the container by hand: give it a Pivot
//     at the point the fan should grow up and out from.
// =====================================================================
public class HandDisplay : MonoBehaviour
{
    // ---------- WHAT THE CARDS LOOK LIKE ----------
    [Header("Cards")]
    // Optional: your own card design. It must have a CardView on it.
    // Leave this empty and a simple card is built by code.
    public CardView cardPrefab;

    // The font for the number and caption. Leave empty for Unity's built-in font,
    // which has no Korean letters. If you set a Korean caption below, drag your
    // Hangul-capable font here.
    public Font cardFont;

    // The card's size in UI pixels BEFORE Hand Scale is applied.
    public Vector2 cardSize = new Vector2(130f, 190f);

    // ONE number that scales the whole hand: the cards, the fan, the hover lift
    // and the picked-card spot. 1 = the original size, 1.5 = half again as big.
    // Raise it to make the cards bigger, lower it to make them smaller.
    public float handScale = 1.5f;

    // The small text under the number, showing what is inside the frame.
    // (A frame's strength is its number, so there is no separate amount to show.)
    public string attackCaption = "ATK";
    public string healCaption = "HEAL";

    public Color attackCardColor = new Color(1f, 0.96f, 0.82f);
    public Color healCardColor = new Color(0.6f, 1f, 0.7f);

    // Shield cards get their own caption and color.
    public string shieldCaption = "SHIELD";
    public Color shieldCardColor = new Color(0.65f, 0.82f, 1f);

    // Damage Up and Damage Down cards too.
    public string damageUpCaption = "강화";
    public Color damageUpCardColor = new Color(1f, 0.75f, 0.5f);
    public string damageDownCaption = "약화";
    public Color damageDownCardColor = new Color(0.8f, 0.68f, 1f);
    // Special cards show their own name as the caption, and no number.
    public Color specialCardColor = new Color(1f, 0.85f, 0.3f);   // gold

    // ---------- THE FAN ----------
    // The distances below are measured in CARD SIZES, not pixels, so the layout
    // stays right whatever Card Size and Hand Scale you choose.
    [Header("Hand layout")]
    // The radius of the imaginary circle the cards sit on, in card heights.
    // Bigger = a flatter fan.
    public float fanRadiusRatio = 7.4f;
    public float anglePerCard = 5f;   // degrees between neighbouring cards
    public float maxFanAngle = 30f;   // the whole fan never spreads wider than this

    // How high a resting card's middle sits above the hand's origin, as a
    // fraction of the card's height. Smaller = more of the card hides below the
    // bottom edge of the screen.
    public float restHeightRatio = 0.32f;

    // ---------- HOVER ----------
    [Header("Hover")]
    // How far a hovered card lifts, as a fraction of its height. The lift is
    // automatically limited so the card always stays under the mouse.
    public float hoverRiseRatio = 0.35f;
    public float hoverScale = 1.3f;   // how much bigger it grows

    // How far the neighbours slide away, as a fraction of a card's width.
    public float hoverSpreadRatio = 0.45f;

    // ---------- THE PICKED CARD ----------
    [Header("Picked card")]
    // Where the picked card waits, in card heights above the hand's origin.
    public float selectedHeightRatio = 1.7f;
    public float selectedScale = 1.2f;

    // If you press a card and let go within this many pixels of where you
    // pressed, it counts as a click and the card stays picked.
    public float clickLikeDragDistance = 40f;

    // ---------- THE ARROW ----------
    [Header("Target arrow")]
    // The area the arrow is drawn in. Leave empty to use the main Canvas.
    public RectTransform arrowLayer;

    // Where the cards are created. Leave empty to use this object itself.
    public Transform container;

    // ---------- WHERE THE HAND SITS ----------
    [Header("Placement")]
    // On: when the battle starts, the hand moves itself to the bottom-centre of
    // the SCREEN (not of whatever panel it was inside). Off: it stays wherever
    // you put it in the Editor.
    public bool centerOnScreen = true;

    // How far above the very bottom edge of the screen the fan grows from,
    // in UI pixels. 0 = right at the edge. Raise it to lift the whole hand up.
    public float bottomOffset = 0f;

    // Optional: centre the hand sideways on THIS panel instead of the middle of
    // the whole screen. Drag your dialogue panel (or any panel) in here to line
    // the hand up with the middle of the battle area. Leave it empty to use the
    // middle of the screen.
    public RectTransform alignWith;

    // A manual sideways nudge, in UI pixels, applied on top of everything else.
    // Negative = left, positive = right.
    public float horizontalOffset = 0f;

    // ---------- EVENTS (connected by BattleSystem) ----------
    // A card was picked (by a click, or when a drag started).
    public System.Action<Card> onCardSelected;

    // The pick was cancelled.
    public System.Action onSelectionCancelled;

    // "Is there a valid target at this point on the screen?" (colors the arrow)
    public System.Func<Vector2, bool> isValidTargetAt;

    // "Play the picked card on whatever is at this point." Returns true if a
    // target was there and the card was played. (Used when a drag is released.)
    public System.Func<Vector2, bool> tryPlayAt;

    // ---------- PRIVATE ----------
    private List<CardView> views = new List<CardView>();
    private CardView hovered;    // the card the mouse is over
    private CardView selected;   // the card that has been picked
    private bool dragging;       // true while a card is being dragged
    private bool orderDirty;     // true when the drawing order needs refreshing
    private TargetArrow arrow;
    private Canvas rootCanvas;

    // Awake() runs once, automatically, when the object first loads.
    void Awake()
    {
        if (container == null)
            container = transform;

        // Find the main Canvas, which the arrow is drawn on.
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
            rootCanvas = canvas.rootCanvas;

        // This script places the cards itself, so a Layout Group on the container
        // would only fight it. Switch any off.
        foreach (LayoutGroup layout in container.GetComponents<LayoutGroup>())
            layout.enabled = false;

        if (arrowLayer == null && rootCanvas != null)
            arrowLayer = (RectTransform)rootCanvas.transform;

        if (arrowLayer != null)
            arrow = TargetArrow.Create(arrowLayer);
        else
            Debug.LogWarning("HandDisplay: no Canvas found, so there will be no target arrow.");
    }

    // Start() runs once, just after every Awake() has finished. We move the hand
    // here instead of in Awake(), because Unity doesn't allow changing an
    // object's parent while the scene is still being switched on.
    void Start()
    {
        if (centerOnScreen)
            PlaceAtScreenBottomCenter();
    }

    // Moves the hand to the bottom-centre of the screen. It takes the container
    // out of whatever panel it was inside (like the dialogue box) and attaches
    // it straight to the main Canvas, so "bottom-centre" really means the screen.
    void PlaceAtScreenBottomCenter()
    {
        // "as RectTransform" gives null if the container isn't a UI object.
        RectTransform rt = container as RectTransform;

        if (rt == null || rootCanvas == null)
            return;

        rt.SetParent(rootCanvas.transform, false);

        // Anchor to the bottom-centre of the screen, with the pivot there too.
        // The cards are measured from the pivot, so the fan grows from this point.
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(100f, 100f);
        // How far sideways from the screen's middle the fan should sit.
        float x = horizontalOffset;

        if (alignWith != null)
        {
            // Make sure every panel's size is up to date before we measure it.
            Canvas.ForceUpdateCanvases();

            RectTransform root = (RectTransform)rootCanvas.transform;

            // The panel's centre point, first in the world and then in the Canvas's
            // own space, so the two can be compared.
            Vector3 worldCenter = alignWith.TransformPoint(alignWith.rect.center);
            Vector2 localCenter = root.InverseTransformPoint(worldCenter);

            // The hand is anchored to the screen's horizontal middle. Find that
            // middle in the same space (Mathf.Lerp(a, b, 0.5) = halfway between a and b).
            float screenMiddle = Mathf.Lerp(root.rect.xMin, root.rect.xMax, 0.5f);

            // The difference is how far we must shift to land on the panel's centre.
            x += localCenter.x - screenMiddle;
        }

        rt.anchoredPosition = new Vector2(x, bottomOffset);
        rt.localScale = Vector3.one;
    }

    // ---------- PUBLIC: SHOW AND CLEAR ----------

    // Deals out one card for each card in the hand.
    public void Show(List<Card> hand)
    {
        Clear();

        foreach (Card card in hand)
            views.Add(CreateCardView(card));

        orderDirty = true;
    }

    // Removes every card from the screen.
    public void Clear()
    {
        foreach (CardView view in views)
        {
            // Hide it right away (Destroy only happens at the end of the frame).
            view.gameObject.SetActive(false);
            Destroy(view.gameObject);
        }

        views.Clear();
        hovered = null;
        selected = null;
        dragging = false;
        HideArrow();
    }

    // ---------- CREATING CARDS ----------

    CardView CreateCardView(Card card)
    {
        // Use your own prefab if you gave one, otherwise build a simple card.
        // "a ? b : c" means "if a then b, else c".
        CardView view = (cardPrefab != null)
            ? Instantiate(cardPrefab, container)
            : BuildDefaultCard();

        // Pick the caption and color that match what is inside the frame.
        string caption = attackCaption;
        Color tint = attackCardColor;

        if (card.IsSpecial)
        {
            caption = card.special.DisplayName;
            tint = specialCardColor;
        }
        else if (card.effect == CardEffect.Heal)
        {
            caption = healCaption;
            tint = healCardColor;
        }
        else if (card.effect == CardEffect.Shield)
        {
            caption = shieldCaption;
            tint = shieldCardColor;
        }
        else if (card.effect == CardEffect.DamageUp)
        {
            caption = damageUpCaption;
            tint = damageUpCardColor;
        }
        else if (card.effect == CardEffect.DamageDown)
        {
            caption = damageDownCaption;
            tint = damageDownCardColor;
        }
        view.Setup(card, this, caption, tint);

        // Cards are positioned from their middle, measured from the hand's origin.
        RectTransform rt = (RectTransform)view.transform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        // Apply Hand Scale to the card's size. (Your own prefab's size is scaled too.)
        Vector2 baseSize = (cardPrefab == null) ? cardSize : rt.sizeDelta;
        rt.sizeDelta = baseSize * handScale;

        // Start below the screen edge, so the cards slide up into the fan.
        view.SnapTo(new Vector2(0f, -rt.sizeDelta.y * 1.5f), 0f, 1f);

        return view;
    }

    // Builds a plain card out of code: a coloured rectangle with two texts.
    CardView BuildDefaultCard()
    {
        GameObject go = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(Outline));
        go.transform.SetParent(container, false);

        // The Outline gives the card a dark border.
        Outline outline = go.GetComponent<Outline>();
        outline.effectColor = new Color(0.15f, 0.12f, 0.1f, 1f);
        outline.effectDistance = new Vector2(3f, -3f);

        CardView view = go.AddComponent<CardView>();
        view.frame = go.GetComponent<Image>();

        // The text sizes follow the card's size, so a bigger card gets bigger text.
        // (Mathf.RoundToInt turns a decimal into a whole number.)
        float cardHeight = cardSize.y * handScale;
        int numberFontSize = Mathf.RoundToInt(cardHeight * 0.38f);
        int captionFontSize = Mathf.RoundToInt(cardHeight * 0.14f);

        // The big number fills the top part, the caption the bottom part.
        view.numberText = CreateLabel(go.transform, "Number", numberFontSize, new Vector2(0f, 0.35f), new Vector2(1f, 1f));
        view.captionText = CreateLabel(go.transform, "Caption", captionFontSize, new Vector2(0f, 0f), new Vector2(1f, 0.35f));

        // A picture in the same spot as the number, used by special cards that
        // have an Icon. It stays hidden on normal cards (see CardView.Setup).
        GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(go.transform, false);

        RectTransform iconRect = (RectTransform)iconObject.transform;
        iconRect.anchorMin = new Vector2(0.12f, 0.38f);
        iconRect.anchorMax = new Vector2(0.88f, 0.94f);
        iconRect.offsetMin = Vector2.zero;
        iconRect.offsetMax = Vector2.zero;

        view.iconImage = iconObject.GetComponent<Image>();
        view.iconImage.preserveAspect = true; // don't stretch the picture
        view.iconImage.raycastTarget = false; // the card catches the mouse, not the picture

        return view;
    }

    // Makes one centred Text that fills a part of its parent.
    Text CreateLabel(Transform parent, string labelName, int fontSize, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject go = new GameObject(labelName, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Text text = go.GetComponent<Text>();
        text.font = (cardFont != null) ? cardFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(0.15f, 0.12f, 0.1f);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        // Let the card itself catch the mouse, not the text on top of it.
        text.raycastTarget = false;

        return text;
    }

    // ---------- EVERY FRAME ----------

    // Update() runs once every frame.
    void Update()
    {
        if (views.Count == 0)
        {
            HideArrow();
            return;
        }

        HandleCancelInput();
        UpdateDrawOrder();
        Layout();
        UpdateArrow();
    }

    // Right-click, or a left-click on empty space, puts the picked card back.
    void HandleCancelInput()
    {
        if (selected == null || dragging)
            return;

        if (PointerInput.RightPressedThisFrame)
        {
            Deselect();
        }
        else if (PointerInput.LeftPressedThisFrame && !IsPointerOverUI())
        {
            // Clicking something on the UI (a card, or a target panel) doesn't
            // count as "empty space". Note: if a full-screen UI image with
            // Raycast Target on covers the screen, this will never trigger.
            // Right-click still works then.
            Deselect();
        }
    }

    bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    // Cards later in the hierarchy are drawn on top. Put them in hand order,
    // then bring the hovered or picked card to the very front.
    void UpdateDrawOrder()
    {
        if (!orderDirty)
            return;

        orderDirty = false;

        for (int i = 0; i < views.Count; i++)
            views[i].transform.SetSiblingIndex(i);

        if (selected == null && hovered != null)
            hovered.transform.SetAsLastSibling();

        if (selected != null)
            selected.transform.SetAsLastSibling();
    }

    // Works out where every card should be, and tells it to glide there.
    void Layout()
    {
        int count = views.Count;

        // Every distance is measured from the cards' real size, so the layout
        // always matches how big the cards actually are.
        RectTransform sizeRect = (RectTransform)views[0].transform;
        float cardHeight = sizeRect.rect.height;
        float cardWidth = sizeRect.rect.width;

        float radius = fanRadiusRatio * cardHeight;
        float restHeight = restHeightRatio * cardHeight;

        // The angle between neighbouring cards. With lots of cards it shrinks,
        // so the whole fan never gets wider than maxFanAngle.
        float step = count > 1 ? Mathf.Min(anglePerCard, maxFanAngle / (count - 1)) : 0f;
        float middle = (count - 1) / 2f;

        // While a card is picked, nothing else reacts to the mouse.
        int hoveredIndex = (selected == null && hovered != null) ? views.IndexOf(hovered) : -1;

        // Where the mouse is (only needed while hovering).
        float pointerY = (hoveredIndex >= 0) ? PointerLocalY() : 0f;

        for (int i = 0; i < count; i++)
        {
            CardView view = views[i];

            // The picked card ignores the mouse, so a target hiding behind it
            // can still be clicked. Every other card catches it as normal.
            view.SetBlocksRaycasts(view != selected);

            // The picked card waits in a fixed spot, above the hand.
            if (view == selected)
            {
                view.SetTarget(new Vector2(0f, selectedHeightRatio * cardHeight), 0f, selectedScale);
                continue;
            }

            // Place the card on an arc: a circle of the radius worked out above.
            float angle = (i - middle) * step;           // negative = left of centre
            float radians = angle * Mathf.Deg2Rad;
            float x = Mathf.Sin(radians) * radius;
            float y = (Mathf.Cos(radians) - 1f) * radius + restHeight;
            float rotation = -angle;                     // tilt outward, like a held fan
            float scale = 1f;

            if (hoveredIndex >= 0)
            {
                if (i == hoveredIndex)
                {
                    // The lift we would like...
                    float wantedY = y + hoverRiseRatio * cardHeight;

                    // ...but the card must never rise so far that the mouse is left
                    // below it. This is the highest it can go while the mouse is
                    // still on the card (with a small margin so it isn't right on the edge).
                    float halfHeight = cardHeight * hoverScale / 2f;
                    float highestY = pointerY + halfHeight - cardHeight * 0.08f;

                    // It never sinks below its resting spot.
                    y = Mathf.Max(y, Mathf.Min(wantedY, highestY));
                    rotation = 0f;
                    scale = hoverScale;
                }
                else
                {
                    // The others slide away. The further from the hovered
                    // card, the less they move (it falls off with distance).
                    int distance = Mathf.Abs(i - hoveredIndex);
                    float push = hoverSpreadRatio * cardWidth / distance;
                    x += (i < hoveredIndex) ? -push : push;
                }
            }

            view.SetTarget(new Vector2(x, y), rotation, scale);
        }
    }

    // The mouse's height, measured from the hand's origin. That is the same
    // space the cards are placed in, so the two can be compared directly.
    float PointerLocalY()
    {
        RectTransform rt = container as RectTransform;

        if (rt == null)
            return 0f;

        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, PointerInput.Position, PointerCamera(), out local);
        return local.y;
    }

    // Draws the arrow from the picked card to the mouse.
    void UpdateArrow()
    {
        if (selected == null || arrow == null)
        {
            HideArrow();
            return;
        }

        Vector2 pointer = PointerInput.Position;

        // The start: the top-middle of the picked card, in the arrow's space.
        // (TransformPoint accounts for the card's scale and tilt.)
        RectTransform cardRect = (RectTransform)selected.transform;
        Vector3 cardTop = cardRect.TransformPoint(new Vector3(0f, cardRect.rect.height / 2f, 0f));
        Vector2 from = arrow.Root.InverseTransformPoint(cardTop);

        // The end: the mouse position, converted from screen pixels.
        Vector2 to;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(arrow.Root, pointer, PointerCamera(), out to))
        {
            HideArrow();
            return;
        }

        bool overTarget = isValidTargetAt != null && isValidTargetAt(pointer);
        arrow.Show(from, to, overTarget);
    }

    void HideArrow()
    {
        if (arrow != null)
            arrow.Hide();
    }

    // "Screen Space - Overlay" canvases need no camera. Others use their own.
    Camera PointerCamera()
    {
        if (rootCanvas == null || rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;

        return rootCanvas.worldCamera;
    }

    // ---------- PICKING AND CANCELLING ----------

    void Select(CardView view)
    {
        selected = view;
        orderDirty = true;

        if (onCardSelected != null)
            onCardSelected(view.card);
    }

    void Deselect()
    {
        if (selected == null)
            return;

        selected = null;
        orderDirty = true;
        HideArrow();

        if (onSelectionCancelled != null)
            onSelectionCancelled();
    }

    // ---------- CALLED BY CardView ----------

    public void CardHovered(CardView view, bool entering)
    {
        if (entering)
            hovered = view;
        else if (hovered == view)
            hovered = null;

        orderDirty = true;
    }

    // A plain click on a card.
    public void CardClicked(CardView view)
    {
        // Clicking the picked card again puts it back.
        if (selected == view)
            Deselect();
        else
            Select(view);
    }

    public void CardDragBegan(CardView view)
    {
        dragging = true;

        if (selected != view)
            Select(view);
    }

    // The mouse button was released after a drag.
    //   releasePoint / pressPoint = where it was released / pressed (screen pixels)
    public void CardDragEnded(CardView view, Vector2 releasePoint, Vector2 pressPoint)
    {
        dragging = false;

        // Released on a valid target: play the card. (BattleSystem then clears
        // the hand, so there is nothing left to tidy up here.)
        if (tryPlayAt != null && tryPlayAt(releasePoint))
            return;

        // Released on nothing. A real drag cancels the pick; a tiny wobble
        // during a click leaves the card picked.
        if (Vector2.Distance(releasePoint, pressPoint) > clickLikeDragDistance)
            Deselect();
    }
}