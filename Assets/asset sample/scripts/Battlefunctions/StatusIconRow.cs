using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// WHAT THIS FILE IS
// (Only used when BattleSystem's Status Icons Over Head is ticked. Normally
// the status icons sit next to the unit's name instead, see
// BattleHUD.SetStatuses. The Status class and VisibleBounds below are used
// either way.)
// A row of small icons floating above ONE unit's head, one icon per effect
// that is on it right now (강화, 약화, 표식, 도발...). A number in the corner
// shows how many rounds are left, where that matters. Hovering an icon shows
// what it does (the same dark box as the artifact icons, see ArtifactIcon).
//
// You don't add this by hand: BattleSystem makes one per unit (Create) and
// tells it what to show (Show). Every frame it moves itself over the unit's
// head, so it follows the unit (for example during an attack lunge), and it
// hides while the unit is knocked out.
//
// The row is a UI object on the Canvas, but the unit is a sprite in the world,
// so each frame the unit's head is turned from a WORLD position into a SCREEN
// position (WorldToScreenPoint), then into a position on the Canvas.
public class StatusIconRow : MonoBehaviour
{
	// What one icon shows. BattleSystem fills these in.
	public class Status
	{
		public string key;           // a short id, e.g. "up2" (used to notice changes)
		public Sprite icon;          // the picture (null = a colored square with a letter)
		public Color color;          // the square's color when there is no picture
		public string letter;        // the letter on the square
		public string count;         // the small corner number ("" = none)
		public string tooltip;       // the hover text (rich text)
	}

	private Unit unit;
	private RectTransform rowRect;
	private RectTransform canvasRect;
	private Canvas canvas;
	private Font font;
	private float iconSize;
	private float gap = 4f;
	private Vector2 offset;

	// What is shown now, as one string, so the icons are only rebuilt when
	// something really changed (rebuilding would hide an open hover box).
	private string shownKey = "";
	private List<GameObject> icons = new List<GameObject>();

	// Makes the (empty) row for "unit" on the Canvas "canvasRoot".
	//   offset = how far above the head (in reference pixels), and sideways
	public static StatusIconRow Create(Unit unit, RectTransform canvasRoot, Font font, float iconSize, Vector2 offset)
	{
		GameObject go = new GameObject("Status Icons " + unit.unitName, typeof(RectTransform));
		go.transform.SetParent(canvasRoot, false);

		StatusIconRow row = go.AddComponent<StatusIconRow>();
		row.unit = unit;
		row.rowRect = (RectTransform)go.transform;
		row.canvasRect = canvasRoot;
		row.canvas = canvasRoot.GetComponent<Canvas>();
		row.font = font;
		row.iconSize = iconSize;
		row.offset = offset;

		// Measured from the Canvas centre; the row's bottom-middle sits on the point.
		row.rowRect.anchorMin = new Vector2(0.5f, 0.5f);
		row.rowRect.anchorMax = new Vector2(0.5f, 0.5f);
		row.rowRect.pivot = new Vector2(0.5f, 0f);
		return row;
	}

	// Shows exactly these statuses (an empty list = no icons).
	public void Show(List<Status> statuses)
	{
		string key = "";
		foreach (Status s in statuses)
			key += s.key + "|" + s.tooltip + ";";

		if (key == shownKey)
			return; // nothing changed
		shownKey = key;

		foreach (GameObject old in icons)
			Destroy(old);
		icons.Clear();

		// The row is as wide as its icons, and the icons sit side by side.
		float width = statuses.Count * iconSize + Mathf.Max(0, statuses.Count - 1) * gap;
		rowRect.sizeDelta = new Vector2(width, iconSize);

		for (int i = 0; i < statuses.Count; i++)
		{
			Status s = statuses[i];
			Vector2 position = new Vector2(i * (iconSize + gap), 0f);

			ArtifactIcon icon = ArtifactIcon.CreateCustom(rowRect, "Status " + s.key, s.icon, s.color,
				s.letter, s.tooltip, font, iconSize, position);
			icons.Add(icon.gameObject);

			if (!string.IsNullOrEmpty(s.count))
				AddCount(icon.transform, s.count, font, iconSize);
		}

		// Put the row in place right away (not only next frame).
		LateUpdate();
	}

	// The small number in the icon's bottom-right corner, with a dark outline
	// so it can be read on any picture. Public and static so BattleHUD can
	// use it for the icons next to the name too.
	public static void AddCount(Transform icon, string count, Font font, float iconSize)
	{
		Text text = UIBuilder.CreateText(icon, "Count", count, font, Mathf.RoundToInt(iconSize * 0.45f));
		text.alignment = TextAnchor.LowerRight;
		text.raycastTarget = false; // the icon underneath gets the mouse
		UIBuilder.Fill(text.rectTransform);
		text.rectTransform.offsetMin = new Vector2(0f, -4f); // a little past the corner
		text.rectTransform.offsetMax = new Vector2(4f, 0f);

		// Outline = a built-in UI effect that draws the text's edge in another color.
		Outline outline = text.gameObject.AddComponent<Outline>();
		outline.effectColor = Color.black;
		outline.effectDistance = new Vector2(2f, -2f);
	}

	// LateUpdate runs every frame AFTER all the Updates, so the unit has
	// already moved this frame when the row follows it.
	void LateUpdate()
	{
		// The unit is gone (the scene is closing) or knocked out: hide.
		if (unit == null)
		{
			Destroy(gameObject);
			return;
		}

		bool visible = !unit.IsDead() && icons.Count > 0;
		foreach (GameObject icon in icons)
			icon.SetActive(visible);
		if (!visible)
			return;

		Camera worldCamera = Camera.main;
		if (worldCamera == null || canvas == null)
			return;

		// The point just above the unit's head, in the world.
		Vector3 head = HeadPosition();
		Vector3 screenPoint = worldCamera.WorldToScreenPoint(head);

		// "Screen Space - Overlay" canvases need no camera; the others use their own.
		Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

		Vector2 local;
		if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, uiCamera, out local))
			rowRect.anchoredPosition = local + offset;
	}

	// The top-middle of the unit's visible pictures (the SpriteRenderers that
	// are switched on, so 애니마's current form counts), or the unit's position.
	Vector3 HeadPosition()
	{
		Bounds bounds;
		if (!VisibleBounds(unit, out bounds))
			return unit.transform.position;

		return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
	}

	// The box around the unit's visible pictures (also used by FloatingNumber).
	// Returns false if the unit shows no picture at all.
	// "out" means the method fills in that variable for the caller.
	public static bool VisibleBounds(Unit unit, out Bounds bounds)
	{
		bool found = false;
		bounds = new Bounds();

		foreach (SpriteRenderer sprite in unit.GetComponentsInChildren<SpriteRenderer>())
		{
			if (!sprite.enabled)
				continue;

			if (!found)
			{
				bounds = sprite.bounds;
				found = true;
			}
			else
			{
				bounds.Encapsulate(sprite.bounds); // grow the box to hold this one too
			}
		}

		return found;
	}
}
