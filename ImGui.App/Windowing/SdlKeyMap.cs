// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Windowing;

using System.Diagnostics.CodeAnalysis;

using Hexa.NET.SDL3;

/// <summary>
/// Translates SDL's key events to <see cref="Key"/>.
/// </summary>
internal static class SdlKeyMap
{
	/// <summary>
	/// Translates a key event. A key that types a character on the current layout is named by that
	/// character, so a shortcut like Ctrl+Z follows the layout. Every other key is named by where it
	/// sits on the keyboard.
	/// </summary>
	/// <param name="keycode">The SDL keycode, which for a character key is the character itself.</param>
	/// <param name="scancode">The SDL scancode, which names the key's physical position.</param>
	/// <returns>The key, or <see cref="Key.Unknown"/>.</returns>
	internal static Key FromSdl(int keycode, SDLScancode scancode)
	{
		Key fromCharacter = FromCharacter(keycode);
		return fromCharacter != Key.Unknown ? fromCharacter : FromScancode(scancode);
	}

	/// <summary>Translates the character a key types on the current layout.</summary>
	/// <param name="keycode">The SDL keycode.</param>
	/// <returns>The key, or <see cref="Key.Unknown"/> when the key does not type an ASCII character.</returns>
	internal static Key FromCharacter(int keycode) => keycode switch
	{
		>= 'a' and <= 'z' => Key.A + (keycode - 'a'),
		>= '0' and <= '9' => Key.Number0 + (keycode - '0'),
		' ' => Key.Space,
		'\'' => Key.Apostrophe,
		',' => Key.Comma,
		'-' => Key.Minus,
		'.' => Key.Period,
		'/' => Key.Slash,
		';' => Key.Semicolon,
		'=' => Key.Equal,
		'[' => Key.LeftBracket,
		'\\' => Key.BackSlash,
		']' => Key.RightBracket,
		'`' => Key.GraveAccent,
		_ => Key.Unknown,
	};

	/// <summary>Translates a key's physical position.</summary>
	/// <param name="scancode">The SDL scancode.</param>
	/// <returns>The key, or <see cref="Key.Unknown"/>.</returns>
	[SuppressMessage("Style", "IDE0072:Add missing cases", Justification = "SDL has scancodes for keys ImGui has no use for; they fall through to Unknown.")]
	internal static Key FromScancode(SDLScancode scancode) => scancode switch
	{
		>= SDLScancode.A and <= SDLScancode.Z => Key.A + (scancode - SDLScancode.A),
		>= SDLScancode.Scancode1 and <= SDLScancode.Scancode9 => Key.Number1 + (scancode - SDLScancode.Scancode1),
		SDLScancode.Scancode0 => Key.Number0,
		SDLScancode.Return => Key.Enter,
		SDLScancode.Escape => Key.Escape,
		SDLScancode.Backspace => Key.Backspace,
		SDLScancode.Tab => Key.Tab,
		SDLScancode.Space => Key.Space,
		SDLScancode.Minus => Key.Minus,
		SDLScancode.Equals => Key.Equal,
		SDLScancode.Leftbracket => Key.LeftBracket,
		SDLScancode.Rightbracket => Key.RightBracket,
		SDLScancode.Backslash => Key.BackSlash,
		SDLScancode.Nonushash => Key.BackSlash,
		SDLScancode.Semicolon => Key.Semicolon,
		SDLScancode.Apostrophe => Key.Apostrophe,
		SDLScancode.Grave => Key.GraveAccent,
		SDLScancode.Comma => Key.Comma,
		SDLScancode.Period => Key.Period,
		SDLScancode.Slash => Key.Slash,
		SDLScancode.Capslock => Key.CapsLock,
		>= SDLScancode.F1 and <= SDLScancode.F12 => Key.F1 + (scancode - SDLScancode.F1),
		>= SDLScancode.F13 and <= SDLScancode.F24 => Key.F13 + (scancode - SDLScancode.F13),
		SDLScancode.Printscreen => Key.PrintScreen,
		SDLScancode.Scrolllock => Key.ScrollLock,
		SDLScancode.Pause => Key.Pause,
		SDLScancode.Insert => Key.Insert,
		SDLScancode.Home => Key.Home,
		SDLScancode.Pageup => Key.PageUp,
		SDLScancode.Delete => Key.Delete,
		SDLScancode.End => Key.End,
		SDLScancode.Pagedown => Key.PageDown,
		SDLScancode.Right => Key.Right,
		SDLScancode.Left => Key.Left,
		SDLScancode.Down => Key.Down,
		SDLScancode.Up => Key.Up,
		SDLScancode.Numlockclear => Key.NumLock,
		SDLScancode.KpDivide => Key.KeypadDivide,
		SDLScancode.KpMultiply => Key.KeypadMultiply,
		SDLScancode.KpMinus => Key.KeypadSubtract,
		SDLScancode.KpPlus => Key.KeypadAdd,
		SDLScancode.KpEnter => Key.KeypadEnter,
		>= SDLScancode.Kp1 and <= SDLScancode.Kp9 => Key.Keypad1 + (scancode - SDLScancode.Kp1),
		SDLScancode.Kp0 => Key.Keypad0,
		SDLScancode.KpPeriod => Key.KeypadDecimal,
		SDLScancode.KpEquals => Key.KeypadEqual,
		SDLScancode.Nonusbackslash => Key.World1,
		SDLScancode.Application => Key.Menu,
		SDLScancode.Menu => Key.Menu,
		SDLScancode.Lctrl => Key.ControlLeft,
		SDLScancode.Lshift => Key.ShiftLeft,
		SDLScancode.Lalt => Key.AltLeft,
		SDLScancode.Lgui => Key.SuperLeft,
		SDLScancode.Rctrl => Key.ControlRight,
		SDLScancode.Rshift => Key.ShiftRight,
		SDLScancode.Ralt => Key.AltRight,
		SDLScancode.Rgui => Key.SuperRight,
		_ => Key.Unknown,
	};

	/// <summary>Translates an SDL mouse button number.</summary>
	/// <param name="button">SDL's button: 1 left, 2 middle, 3 right, 4 and 5 the side buttons.</param>
	/// <returns>The button.</returns>
	internal static MouseButton FromSdlButton(byte button) => button switch
	{
		1 => MouseButton.Left,
		2 => MouseButton.Middle,
		3 => MouseButton.Right,
		4 => MouseButton.Button4,
		5 => MouseButton.Button5,
		_ => MouseButton.Unknown,
	};

	/// <summary>The SDL system cursor that draws a shape.</summary>
	/// <param name="cursor">The shape.</param>
	/// <returns>The SDL cursor.</returns>
	internal static SDLSystemCursor ToSdl(StandardCursor cursor) => cursor switch
	{
		StandardCursor.IBeam => SDLSystemCursor.Text,
		StandardCursor.Crosshair => SDLSystemCursor.Crosshair,
		StandardCursor.Hand => SDLSystemCursor.Pointer,
		StandardCursor.HResize => SDLSystemCursor.EwResize,
		StandardCursor.VResize => SDLSystemCursor.NsResize,
		StandardCursor.NwseResize => SDLSystemCursor.NwseResize,
		StandardCursor.NeswResize => SDLSystemCursor.NeswResize,
		StandardCursor.ResizeAll => SDLSystemCursor.Move,
		StandardCursor.NotAllowed => SDLSystemCursor.NotAllowed,
		StandardCursor.Wait => SDLSystemCursor.Wait,
		StandardCursor.WaitArrow => SDLSystemCursor.Progress,
		StandardCursor.Default or StandardCursor.Arrow => SDLSystemCursor.Default,
		_ => SDLSystemCursor.Default,
	};
}
