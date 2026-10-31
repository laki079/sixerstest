using UnityEngine;

// The Input System package lives in its own namespace. This "using" is only
// compiled when the project actually uses the new Input System.
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// WHAT THIS FILE IS
// A tiny helper that answers "where is the mouse, and was a button just
// pressed?" It works whether your project uses Unity's OLD Input Manager or the
// NEW Input System package, so the rest of the game never has to care which.
//
// HOW IT WORKS
// "#if ENABLE_INPUT_SYSTEM ... #else ... #endif" tells the compiler to include
// only ONE of the two versions of the code, depending on your project's
// "Active Input Handling" setting (Edit > Project Settings > Player).
// (Reading the old Input class while only the new system is active would throw
// an error every frame, which is why we can't just call it directly.)
public static class PointerInput
{
	// The mouse position on the screen, in pixels (0,0 is the bottom-left corner).
	public static Vector2 Position
	{
		get
		{
#if ENABLE_INPUT_SYSTEM
			return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
			return Input.mousePosition;
#endif
		}
	}

	// True on the single frame the left mouse button goes down.
	public static bool LeftPressedThisFrame
	{
		get
		{
#if ENABLE_INPUT_SYSTEM
			return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
			return Input.GetMouseButtonDown(0);
#endif
		}
	}

	// True on the single frame the right mouse button goes down.
	public static bool RightPressedThisFrame
	{
		get
		{
#if ENABLE_INPUT_SYSTEM
			return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
#else
			return Input.GetMouseButtonDown(1);
#endif
		}
	}
}
