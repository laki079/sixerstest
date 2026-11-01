using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// WHAT THIS FILE IS
// The screen shown BEFORE each fight where the player decides what goes inside
// each card frame. Every party member gets a column listing their frames
// (1, 2, 3...). Clicking a frame cycles its effect: empty (attack), heal,
// shield, then back to empty. Press the start button when you're happy.
//
// A frame's number (its speed and strength) never changes here. Only the
// effect inside it does.
//
// WHERE IT'S USED
// BattleSystem opens this before the first round. The choices are remembered
// (see LoadoutMemory below), so after a Retry your last loadout is already
// filled in.
//
// SETUP IN THE EDITOR
// Add this component to any object (the Battle System object is fine), then
// drag it into the "Loadout Screen" field on Battle System. The whole screen is
// built by code, so there is nothing to design. Leave that field empty to skip
// the loadout screen entirely.
// =====================================================================
public class LoadoutScreen : MonoBehaviour
{
    // The area to draw the screen in. Leave empty to use the main Canvas.
    public RectTransform layer;

    [Header("Text")]
    public string titleText = "카드 효과 설정";
    public string hintText = "카드 틀을 클릭하면 효과가 바뀝니다 (빈 틀은 공격)";
    public string startText = "전투 시작";

    [Header("Look")]
    public Vector2 frameSize = new Vector2(240f, 60f);
    public int fontSize = 30;
    public Color panelColor = new Color(0.08f, 0.08f, 0.12f, 0.94f);

    private GameObject panel;

    // The effect chosen for every frame, one list per party member.
    // choices[2][4] = the effect of party member 2's 5th frame.
    private List<List<CardEffect>> choices = new List<List<CardEffect>>();

    // One frame button: the button itself, and the parts we update when it changes.
    private class FrameView
    {
        public Button button;
        public Text label;
        public Image image;
    }

    // ---------- OPENING THE SCREEN ----------

    // Shows the loadout screen.
    //   party       = the party members to set up
    //   styleSource = a Text to borrow the look from: its font (so Korean names
    //                 show properly) and the Canvas it sits on. Pass your dialogue text.
    //   onStart     = called when the player presses the start button
    public void Open(List<Unit> party, Text styleSource, System.Action onStart)
    {
        Close();

        Font font = (styleSource != null) ? styleSource.font : null;
        RectTransform parent = FindLayer(styleSource);

        if (parent == null)
        {
            Debug.LogWarning("LoadoutScreen: no Canvas found, so the loadout screen is skipped.");

            if (onStart != null)
                onStart();

            return;
        }

        if (font == null)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Every effect the player can pick, in order. Adding a new effect to
        // CardEffect adds it to this cycle automatically.
        CardEffect[] allEffects = (CardEffect[])System.Enum.GetValues(typeof(CardEffect));

        // A dark panel over the whole screen. Its Image catches clicks, so
        // nothing behind it can be clicked while the screen is open.
        panel = new GameObject("LoadoutScreen", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        Stretch((RectTransform)panel.transform);
        panel.GetComponent<Image>().color = panelColor;
        panel.transform.SetAsLastSibling(); // in front of everything else

        // Title and hint at the top.
        CreateText(panel.transform, "Title", titleText, fontSize + 14, font,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -120f), new Vector2(0f, -30f));
        CreateText(panel.transform, "Hint", hintText, fontSize - 6, font,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -175f), new Vector2(0f, -125f));

        // The row that holds one column per party member.
        GameObject columns = new GameObject("Columns", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        columns.transform.SetParent(panel.transform, false);

        RectTransform columnsRect = (RectTransform)columns.transform;
        columnsRect.anchorMin = Vector2.zero;
        columnsRect.anchorMax = Vector2.one;
        columnsRect.offsetMin = new Vector2(60f, 170f);   // leaves room for the start button
        columnsRect.offsetMax = new Vector2(-60f, -190f); // leaves room for the title

        HorizontalLayoutGroup row = columns.GetComponent<HorizontalLayoutGroup>();
        row.spacing = 50f;
        row.childAlignment = TextAnchor.UpperCenter;
        row.childControlWidth = true;
        row.childControlHeight = false;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        choices.Clear();

        for (int i = 0; i < party.Count; i++)
        {
            Unit unit = party[i];
            List<Card> frames = unit.BuildFrames();

            // Start from the effects the frames have right now.
            List<CardEffect> mine = new List<CardEffect>();
            foreach (Card frame in frames)
                mine.Add(frame.effect);
            choices.Add(mine);

            Transform column = CreateColumn(columns.transform);

            // The party member's name at the top of their column.
            Text header = CreateText(column, "Name", unit.unitName, fontSize + 4, font,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            header.gameObject.AddComponent<LayoutElement>().preferredHeight = frameSize.y + 10f;

            for (int f = 0; f < frames.Count; f++)
            {
                // Copies, so each button remembers its OWN member and frame
                // even though the loop keeps moving on.
                int memberIndex = i;
                int frameIndex = f;
                int number = frames[f].number;

                FrameView view = CreateFrameButton(column, font);

                // Redraws the button to match its current effect.
                System.Action refresh = () =>
                {
                    CardEffect effect = choices[memberIndex][frameIndex];
                    view.label.text = number + "   " + CardEffectInfo.DisplayName(effect);
                    view.image.color = CardEffectInfo.Tint(effect);
                };
                refresh();

                // Clicking moves to the next effect (and wraps back to the first).
                view.button.onClick.AddListener(() =>
                {
                    CardEffect current = choices[memberIndex][frameIndex];
                    int next = (System.Array.IndexOf(allEffects, current) + 1) % allEffects.Length;
                    choices[memberIndex][frameIndex] = allEffects[next];
                    refresh();
                });
            }
        }

        CreateStartButton(font, party, onStart);
    }

    // Closes the screen if it is open.
    public void Close()
    {
        if (panel != null)
            Destroy(panel);

        panel = null;
    }

    // Locks the choices in and carries on to the fight.
    void OnStartClicked(List<Unit> party, System.Action onStart)
    {
        // Give each party member their chosen effects (this also refills their hand).
        for (int i = 0; i < party.Count && i < choices.Count; i++)
            party[i].SetLoadout(choices[i]);

        // Remember them for next time (for example after a Retry).
        LoadoutMemory.Save(party);

        Close();

        if (onStart != null)
            onStart();
    }

    // ---------- BUILDING THE SCREEN ----------

    // The area to draw in: the one you gave, or the Canvas the style Text is on.
    RectTransform FindLayer(Text styleSource)
    {
        if (layer != null)
            return layer;

        // Best choice: the Canvas your dialogue text is already on, so this screen
        // always shares the rest of the UI's Canvas.
        if (styleSource != null && styleSource.canvas != null)
            return (RectTransform)styleSource.canvas.rootCanvas.transform;

        // Fallback: search the scene for any Canvas.
        Canvas canvas = FindAnyObjectByType<Canvas>();

        if (canvas == null)
            return null;

        return (RectTransform)canvas.rootCanvas.transform;
    }

    // Makes a RectTransform fill its whole parent.
    void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // One column: a vertical stack that is exactly as tall as what is inside it.
    Transform CreateColumn(Transform parent)
    {
        GameObject go = new GameObject("Column", typeof(RectTransform),
            typeof(VerticalLayoutGroup), typeof(ContentSizeFitter), typeof(LayoutElement));
        go.transform.SetParent(parent, false);

        go.GetComponent<LayoutElement>().preferredWidth = frameSize.x;

        VerticalLayoutGroup stack = go.GetComponent<VerticalLayoutGroup>();
        stack.spacing = 10f;
        stack.childAlignment = TextAnchor.UpperCenter;
        stack.childControlWidth = true;
        stack.childControlHeight = true;
        stack.childForceExpandWidth = true;
        stack.childForceExpandHeight = false;

        // Makes the column's height follow its contents.
        go.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        return go.transform;
    }

    // One clickable frame: a coloured rectangle with a line of text.
    FrameView CreateFrameButton(Transform parent, Font font)
    {
        GameObject go = new GameObject("Frame", typeof(RectTransform),
            typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);

        go.GetComponent<LayoutElement>().preferredHeight = frameSize.y;

        FrameView view = new FrameView();
        view.image = go.GetComponent<Image>();
        view.button = go.GetComponent<Button>();
        view.button.targetGraphic = view.image;
        view.label = CreateText(go.transform, "Label", "", fontSize, font,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // Dark text, so it reads well on the light colours.
        view.label.color = new Color(0.15f, 0.12f, 0.1f);

        return view;
    }

    // The start button at the bottom of the screen.
    void CreateStartButton(Font font, List<Unit> party, System.Action onStart)
    {
        GameObject go = new GameObject("StartButton", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(panel.transform, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(360f, 90f);
        rt.anchoredPosition = new Vector2(0f, 50f);

        Image image = go.GetComponent<Image>();
        image.color = new Color(0.55f, 0.9f, 0.6f);

        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => OnStartClicked(party, onStart));

        Text label = CreateText(go.transform, "Label", startText, fontSize + 6, font,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        label.color = new Color(0.1f, 0.15f, 0.1f);
    }

    // Makes one centred Text. The anchors and offsets say where it goes inside its parent.
    Text CreateText(Transform parent, string objectName, string content, int size, Font font,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;

        Text text = go.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.text = content;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        // Let the button or panel underneath catch the mouse, not the text.
        text.raycastTarget = false;

        return text;
    }
}

// WHAT THIS IS
// A tiny memory that survives a Retry. When the player presses start, their
// choices are saved here. Next time the loadout screen opens, those choices are
// put back, so they don't have to redo it.
// ("static" means there is exactly ONE of these, shared by the whole game,
// and it is not lost when the scene reloads.) It is forgotten when you stop
// the game.
public static class LoadoutMemory
{
    // Party slot number -> the effect chosen for each of that member's frames.
    private static Dictionary<int, List<CardEffect>> saved = new Dictionary<int, List<CardEffect>>();

    // Remembers every party member's current choices.
    public static void Save(List<Unit> party)
    {
        for (int i = 0; i < party.Count; i++)
        {
            List<CardEffect> effects = new List<CardEffect>();

            foreach (Card frame in party[i].BuildFrames())
                effects.Add(frame.effect);

            saved[i] = effects;
        }
    }

    // Puts the remembered choices back on the party (does nothing if there are none).
    public static void ApplyTo(List<Unit> party)
    {
        for (int i = 0; i < party.Count; i++)
        {
            List<CardEffect> effects;

            if (saved.TryGetValue(i, out effects))
                party[i].SetLoadout(effects);
        }
    }
}