using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// WHAT THIS FILE IS
// One card on screen. It shows the card's number and caption, glides smoothly
// to wherever the hand wants it to be, and reports what the mouse does to it
// (hover, click, drag) back to the HandDisplay. It makes no decisions itself.
//
// The "I...Handler" parts below are Unity's mouse-event interfaces. Implementing
// one means "call my method whenever this happens to this UI object".
public class CardView :
    MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerClickHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    // ---------- THE CARD'S LOOK (filled in by HandDisplay or by your own prefab) ----------
    public Text numberText;   // the big number
    public Text captionText;  // the small text under it, like "ATK" or "HEAL +5"
    public Image frame;       // the card's background (tinted by card type)
    public Image iconImage;   // OPTIONAL: the effect's Icon, shown in the middle of the card

    // How quickly the card glides to its target. Higher = snappier.
    public float followSpeed = 14f;

    // The card this view shows. ("{ get; private set; }" = others can read it,
    // only this script can change it.)
    public Card card { get; private set; }

    private HandDisplay owner;

    // Where the hand wants this card to be, and how tilted and big.
    private Vector2 targetPosition;
    private float targetRotation;
    private float targetScale = 1f;

    // Where it actually is right now (it glides toward the target above).
    private float currentRotation;
    private float currentScale = 1f;

    // Fills in the card's text and color. Called once when the card is created.
    public void Setup(Card card, HandDisplay owner, string caption, Color tint)
    {
        this.card = card;
        this.owner = owner;

        // Every card shows its number. A card whose effect has an Icon also shows
        // the picture in the middle, and the number moves to the top-left corner
        // (smaller) to make room.
        bool showIcon = card.effect != null && card.effect.icon != null && iconImage != null;

        if (iconImage != null)
        {
            iconImage.gameObject.SetActive(showIcon);
            if (showIcon)
                iconImage.sprite = card.effect.icon;
        }

        if (numberText != null)
        {
            numberText.text = card.number.ToString();

            if (showIcon)
            {
                RectTransform numberRect = numberText.rectTransform;
                numberRect.anchorMin = new Vector2(0.03f, 0.74f);
                numberRect.anchorMax = new Vector2(0.38f, 0.99f);
                numberRect.offsetMin = Vector2.zero;
                numberRect.offsetMax = Vector2.zero;
                numberText.fontSize = Mathf.RoundToInt(numberText.fontSize * 0.5f);
            }
        }

        if (captionText != null)
            captionText.text = caption;

        if (frame != null)
            frame.color = tint;
    }

    private CanvasGroup group;

    // Turns the card's "I catch the mouse" ability on or off. The picked card
    // switches it off, so you can click a target that is hiding behind it.
    public void SetBlocksRaycasts(bool blocks)
    {
        // A CanvasGroup is the component that controls this. Add one if missing.
        if (group == null)
        {
            group = GetComponent<CanvasGroup>();

            if (group == null)
                group = gameObject.AddComponent<CanvasGroup>();
        }

        if (group.blocksRaycasts != blocks)
            group.blocksRaycasts = blocks;
    }

    // Tells the card where to glide to.
    //   position = where its middle should be (relative to the hand's origin)
    //   rotation = tilt in degrees
    //   scale    = 1 is normal size
    public void SetTarget(Vector2 position, float rotation, float scale)
    {
        targetPosition = position;
        targetRotation = rotation;
        targetScale = scale;
    }

    // Like SetTarget, but jumps there instantly instead of gliding.
    public void SnapTo(Vector2 position, float rotation, float scale)
    {
        SetTarget(position, rotation, scale);

        currentRotation = rotation;
        currentScale = scale;
        transform.localPosition = new Vector3(position.x, position.y, 0f);
        transform.localRotation = Quaternion.Euler(0f, 0f, rotation);
        transform.localScale = Vector3.one * scale;
    }

    // Update() runs once every frame. Here it moves the card a little closer
    // to its target each time, which makes the motion look smooth.
    void Update()
    {
        // This "smoothing" formula gives the same feel at any frame rate.
        float t = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);

        Vector3 goal = new Vector3(targetPosition.x, targetPosition.y, 0f);
        transform.localPosition = Vector3.Lerp(transform.localPosition, goal, t);

        currentRotation = Mathf.LerpAngle(currentRotation, targetRotation, t);
        currentScale = Mathf.Lerp(currentScale, targetScale, t);

        transform.localRotation = Quaternion.Euler(0f, 0f, currentRotation);
        transform.localScale = Vector3.one * currentScale;
    }

    // ---------- MOUSE EVENTS (just passed on to the hand) ----------

    public void OnPointerEnter(PointerEventData eventData)
    {
        owner.CardHovered(this, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        owner.CardHovered(this, false);
    }

    // A click is a press and release WITHOUT dragging in between.
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            owner.CardClicked(this);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            owner.CardDragBegan(this);
    }

    // Unity only sends the drag events above if this method exists,
    // even though we don't need to do anything in it.
    public void OnDrag(PointerEventData eventData) { }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            owner.CardDragEnded(this, eventData.position, eventData.pressPosition);
    }
}