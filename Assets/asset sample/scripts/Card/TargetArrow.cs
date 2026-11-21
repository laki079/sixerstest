using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// WHAT THIS FILE IS
// The curved arrow that stretches from the picked card to your mouse, like in
// Slay the Spire. It is a row of dots following a curve, with an arrowhead at
// the end. It turns red when the mouse is over a valid target.
//
// You never place this by hand. HandDisplay creates it automatically.
// It makes its own round dot and triangle pictures with code, so you need no
// art. To use your own pictures, assign Dot Sprite and Head Sprite (the head
// sprite should point to the RIGHT).
public class TargetArrow : MonoBehaviour
{
	public int dotCount = 12;
	public float dotSize = 20f;       // size of the biggest dot, in UI pixels
	public float headSize = 56f;      // size of the arrowhead
	public float maxBend = 220f;      // how high the curve bows upward at most

	public Color normalColor = new Color(1f, 1f, 1f, 0.85f);
	public Color validColor = new Color(1f, 0.35f, 0.3f, 1f); // over a valid target

	public Sprite dotSprite;   // optional
	public Sprite headSprite;  // optional

	private RectTransform root;
	private List<Image> dots = new List<Image>();
	private Image head;

	// The arrow's own area. HandDisplay converts points into this space.
	public RectTransform Root { get { return root; } }

	// Creates an arrow as a child of "layer" (usually the main Canvas).
	// "static" means you call it on the class itself: TargetArrow.Create(...)
	public static TargetArrow Create(RectTransform layer)
	{
		GameObject go = new GameObject("TargetArrow", typeof(RectTransform));
		go.transform.SetParent(layer, false);

		// Stretch it over the whole layer, so its middle is the layer's middle.
		RectTransform rt = go.GetComponent<RectTransform>();
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = Vector2.zero;
		rt.offsetMax = Vector2.zero;
		rt.pivot = new Vector2(0.5f, 0.5f);

		TargetArrow arrow = go.AddComponent<TargetArrow>();
		arrow.root = rt;
		arrow.Build();
		arrow.Hide();
		return arrow;
	}

	// Makes the dots and the arrowhead (once).
	void Build()
	{
		for (int i = 0; i < dotCount; i++)
			dots.Add(CreatePiece("Dot", dotSprite != null ? dotSprite : GetCircleSprite()));

		head = CreatePiece("Head", headSprite != null ? headSprite : GetTriangleSprite());
	}

	// Makes one little UI image that can't block mouse clicks.
	Image CreatePiece(string pieceName, Sprite sprite)
	{
		GameObject go = new GameObject(pieceName, typeof(RectTransform), typeof(Image));
		go.transform.SetParent(root, false);

		Image image = go.GetComponent<Image>();
		image.sprite = sprite;

		// IMPORTANT: if the arrow could catch clicks, it would block the
		// panels underneath it and you couldn't click a target.
		image.raycastTarget = false;

		return image;
	}

	// Draws the arrow from one point to another (both in this arrow's space).
	//   overTarget = true colors it as "valid target here"
	public void Show(Vector2 from, Vector2 to, bool overTarget)
	{
		// When it first appears, bring it in front of everything else.
		if (!gameObject.activeSelf)
		{
			gameObject.SetActive(true);
			transform.SetAsLastSibling();
		}

		Color color = overTarget ? validColor : normalColor;

		// A curve needs a "control point" to bend toward. We put it above the
		// midpoint, so the arrow bows upward.
		float bend = Mathf.Min(Vector2.Distance(from, to) * 0.35f, maxBend);
		Vector2 control = (from + to) / 2f + Vector2.up * bend;

		// Place each dot a bit further along the curve, and a bit bigger.
		for (int i = 0; i < dots.Count; i++)
		{
			float t = (i + 1f) / (dots.Count + 1f); // 0 at the start, 1 at the end
			Vector2 point = PointOnCurve(from, control, to, t);

			RectTransform rt = (RectTransform)dots[i].transform;
			rt.localPosition = new Vector3(point.x, point.y, 0f);

			float size = Mathf.Lerp(dotSize * 0.5f, dotSize, t);
			rt.sizeDelta = new Vector2(size, size);

			dots[i].color = color;
		}

		// The arrowhead sits at the end and points along the curve there.
		Vector2 direction = (to - control).normalized;
		if (direction == Vector2.zero)
			direction = Vector2.right;

		float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

		RectTransform headRect = (RectTransform)head.transform;
		// Pull it back half its length so the TIP lands on the mouse.
		Vector2 headPosition = to - direction * (headSize * 0.5f);
		headRect.localPosition = new Vector3(headPosition.x, headPosition.y, 0f);
		headRect.localRotation = Quaternion.Euler(0f, 0f, angle);
		headRect.sizeDelta = new Vector2(headSize, headSize);
		head.color = color;
	}

	public void Hide()
	{
		gameObject.SetActive(false);
	}

	// A point along a smooth curve from "a" to "c", pulled toward "b".
	// t goes from 0 (at a) to 1 (at c). This is called a quadratic Bezier curve.
	static Vector2 PointOnCurve(Vector2 a, Vector2 b, Vector2 c, float t)
	{
		float u = 1f - t;
		return u * u * a + 2f * u * t * b + t * t * c;
	}

	// ---------- pictures made with code (so you need no art files) ----------

	static Sprite circleSprite;
	static Sprite triangleSprite;

	// A soft white circle.
	static Sprite GetCircleSprite()
	{
		// (Unity treats a destroyed object as null, so this also rebuilds it if needed.)
		if (circleSprite == null)
		{
			int size = 32;
			Texture2D tex = NewTexture(size);
			float center = (size - 1) / 2f;
			float radius = size / 2f - 1f;

			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
					float alpha = Mathf.Clamp01(radius - distance + 0.5f); // soft edge
					tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
				}
			}

			tex.Apply();
			circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
		}

		return circleSprite;
	}

	// A white triangle pointing to the right.
	static Sprite GetTriangleSprite()
	{
		if (triangleSprite == null)
		{
			int size = 32;
			Texture2D tex = NewTexture(size);

			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float u = (x + 0.5f) / size;        // 0 on the left, 1 on the right
					float v = (y + 0.5f) / size - 0.5f; // -0.5 at the bottom, +0.5 at the top

					// The triangle is tall on the left and narrows to a point on the right.
					float halfHeight = (1f - u) * 0.5f;
					float alpha = Mathf.Clamp01((halfHeight - Mathf.Abs(v)) * size);
					tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
				}
			}

			tex.Apply();
			triangleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
		}

		return triangleSprite;
	}

	static Texture2D NewTexture(int size)
	{
		Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
		tex.filterMode = FilterMode.Bilinear;
		tex.wrapMode = TextureWrapMode.Clamp;
		return tex;
	}
}
