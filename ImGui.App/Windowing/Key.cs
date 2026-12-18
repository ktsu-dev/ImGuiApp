// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Windowing;

/// <summary>
/// The keys of a keyboard, by what they type on a US layout. The values match GLFW's key codes, which
/// is what <c>io.SetKeyEventNativeData</c> has always been given.
/// </summary>
internal enum Key
{
	/// <summary>A key with no known meaning.</summary>
	Unknown = -1,

	/// <summary>The Space key.</summary>
	Space = 32,

	/// <summary>The Apostrophe key.</summary>
	Apostrophe = 39,

	/// <summary>The Comma key.</summary>
	Comma = 44,

	/// <summary>The Minus key.</summary>
	Minus = 45,

	/// <summary>The Period key.</summary>
	Period = 46,

	/// <summary>The Slash key.</summary>
	Slash = 47,

	/// <summary>The Number0 key.</summary>
	Number0 = 48,

	/// <summary>The Number1 key.</summary>
	Number1 = 49,

	/// <summary>The Number2 key.</summary>
	Number2 = 50,

	/// <summary>The Number3 key.</summary>
	Number3 = 51,

	/// <summary>The Number4 key.</summary>
	Number4 = 52,

	/// <summary>The Number5 key.</summary>
	Number5 = 53,

	/// <summary>The Number6 key.</summary>
	Number6 = 54,

	/// <summary>The Number7 key.</summary>
	Number7 = 55,

	/// <summary>The Number8 key.</summary>
	Number8 = 56,

	/// <summary>The Number9 key.</summary>
	Number9 = 57,

	/// <summary>The Semicolon key.</summary>
	Semicolon = 59,

	/// <summary>The Equal key.</summary>
	Equal = 61,

	/// <summary>The A key.</summary>
	A = 65,

	/// <summary>The B key.</summary>
	B = 66,

	/// <summary>The C key.</summary>
	C = 67,

	/// <summary>The D key.</summary>
	D = 68,

	/// <summary>The E key.</summary>
	E = 69,

	/// <summary>The F key.</summary>
	F = 70,

	/// <summary>The G key.</summary>
	G = 71,

	/// <summary>The H key.</summary>
	H = 72,

	/// <summary>The I key.</summary>
	I = 73,

	/// <summary>The J key.</summary>
	J = 74,

	/// <summary>The K key.</summary>
	K = 75,

	/// <summary>The L key.</summary>
	L = 76,

	/// <summary>The M key.</summary>
	M = 77,

	/// <summary>The N key.</summary>
	N = 78,

	/// <summary>The O key.</summary>
	O = 79,

	/// <summary>The P key.</summary>
	P = 80,

	/// <summary>The Q key.</summary>
	Q = 81,

	/// <summary>The R key.</summary>
	R = 82,

	/// <summary>The S key.</summary>
	S = 83,

	/// <summary>The T key.</summary>
	T = 84,

	/// <summary>The U key.</summary>
	U = 85,

	/// <summary>The V key.</summary>
	V = 86,

	/// <summary>The W key.</summary>
	W = 87,

	/// <summary>The X key.</summary>
	X = 88,

	/// <summary>The Y key.</summary>
	Y = 89,

	/// <summary>The Z key.</summary>
	Z = 90,

	/// <summary>The LeftBracket key.</summary>
	LeftBracket = 91,

	/// <summary>The backslash key.</summary>
	BackSlash = 92,

	/// <summary>The RightBracket key.</summary>
	RightBracket = 93,

	/// <summary>The grave accent key.</summary>
	GraveAccent = 96,

	/// <summary>The first non-US key.</summary>
	World1 = 161,

	/// <summary>The second non-US key.</summary>
	World2 = 162,

	/// <summary>The Escape key.</summary>
	Escape = 256,

	/// <summary>The Enter key.</summary>
	Enter = 257,

	/// <summary>The Tab key.</summary>
	Tab = 258,

	/// <summary>The Backspace key.</summary>
	Backspace = 259,

	/// <summary>The Insert key.</summary>
	Insert = 260,

	/// <summary>The Delete key.</summary>
	Delete = 261,

	/// <summary>The Right key.</summary>
	Right = 262,

	/// <summary>The Left key.</summary>
	Left = 263,

	/// <summary>The Down key.</summary>
	Down = 264,

	/// <summary>The Up key.</summary>
	Up = 265,

	/// <summary>The PageUp key.</summary>
	PageUp = 266,

	/// <summary>The PageDown key.</summary>
	PageDown = 267,

	/// <summary>The Home key.</summary>
	Home = 268,

	/// <summary>The End key.</summary>
	End = 269,

	/// <summary>The CapsLock key.</summary>
	CapsLock = 280,

	/// <summary>The ScrollLock key.</summary>
	ScrollLock = 281,

	/// <summary>The NumLock key.</summary>
	NumLock = 282,

	/// <summary>The PrintScreen key.</summary>
	PrintScreen = 283,

	/// <summary>The Pause key.</summary>
	Pause = 284,

	/// <summary>The F1 key.</summary>
	F1 = 290,

	/// <summary>The F2 key.</summary>
	F2 = 291,

	/// <summary>The F3 key.</summary>
	F3 = 292,

	/// <summary>The F4 key.</summary>
	F4 = 293,

	/// <summary>The F5 key.</summary>
	F5 = 294,

	/// <summary>The F6 key.</summary>
	F6 = 295,

	/// <summary>The F7 key.</summary>
	F7 = 296,

	/// <summary>The F8 key.</summary>
	F8 = 297,

	/// <summary>The F9 key.</summary>
	F9 = 298,

	/// <summary>The F10 key.</summary>
	F10 = 299,

	/// <summary>The F11 key.</summary>
	F11 = 300,

	/// <summary>The F12 key.</summary>
	F12 = 301,

	/// <summary>The F13 key.</summary>
	F13 = 302,

	/// <summary>The F14 key.</summary>
	F14 = 303,

	/// <summary>The F15 key.</summary>
	F15 = 304,

	/// <summary>The F16 key.</summary>
	F16 = 305,

	/// <summary>The F17 key.</summary>
	F17 = 306,

	/// <summary>The F18 key.</summary>
	F18 = 307,

	/// <summary>The F19 key.</summary>
	F19 = 308,

	/// <summary>The F20 key.</summary>
	F20 = 309,

	/// <summary>The F21 key.</summary>
	F21 = 310,

	/// <summary>The F22 key.</summary>
	F22 = 311,

	/// <summary>The F23 key.</summary>
	F23 = 312,

	/// <summary>The F24 key.</summary>
	F24 = 313,

	/// <summary>The F25 key.</summary>
	F25 = 314,

	/// <summary>The Keypad0 key.</summary>
	Keypad0 = 320,

	/// <summary>The Keypad1 key.</summary>
	Keypad1 = 321,

	/// <summary>The Keypad2 key.</summary>
	Keypad2 = 322,

	/// <summary>The Keypad3 key.</summary>
	Keypad3 = 323,

	/// <summary>The Keypad4 key.</summary>
	Keypad4 = 324,

	/// <summary>The Keypad5 key.</summary>
	Keypad5 = 325,

	/// <summary>The Keypad6 key.</summary>
	Keypad6 = 326,

	/// <summary>The Keypad7 key.</summary>
	Keypad7 = 327,

	/// <summary>The Keypad8 key.</summary>
	Keypad8 = 328,

	/// <summary>The Keypad9 key.</summary>
	Keypad9 = 329,

	/// <summary>The KeypadDecimal key.</summary>
	KeypadDecimal = 330,

	/// <summary>The KeypadDivide key.</summary>
	KeypadDivide = 331,

	/// <summary>The KeypadMultiply key.</summary>
	KeypadMultiply = 332,

	/// <summary>The KeypadSubtract key.</summary>
	KeypadSubtract = 333,

	/// <summary>The KeypadAdd key.</summary>
	KeypadAdd = 334,

	/// <summary>The KeypadEnter key.</summary>
	KeypadEnter = 335,

	/// <summary>The KeypadEqual key.</summary>
	KeypadEqual = 336,

	/// <summary>The ShiftLeft key.</summary>
	ShiftLeft = 340,

	/// <summary>The ControlLeft key.</summary>
	ControlLeft = 341,

	/// <summary>The AltLeft key.</summary>
	AltLeft = 342,

	/// <summary>The SuperLeft key.</summary>
	SuperLeft = 343,

	/// <summary>The ShiftRight key.</summary>
	ShiftRight = 344,

	/// <summary>The ControlRight key.</summary>
	ControlRight = 345,

	/// <summary>The AltRight key.</summary>
	AltRight = 346,

	/// <summary>The SuperRight key.</summary>
	SuperRight = 347,

	/// <summary>The context menu key.</summary>
	Menu = 348,
}
