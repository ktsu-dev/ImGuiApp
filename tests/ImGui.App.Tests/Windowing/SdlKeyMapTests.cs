// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Tests.Windowing;

using Hexa.NET.SDL3;

using ktsu.ImGui.App.Windowing;

using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Covers how SDL's key, button and cursor numbers become the ones ImGuiApp works in.
/// </summary>
[TestClass]
public sealed class SdlKeyMapTests
{
	// The key types are internal, and a public test method can't take one as a parameter, so the
	// rows carry their numbers.

	/// <summary>A key that types a letter is named by the letter, wherever it sits on the keyboard.</summary>
	[TestMethod]
	[DataRow('z', (int)SDLScancode.Y, (int)Key.Z)]
	[DataRow('a', (int)SDLScancode.Q, (int)Key.A)]
	[DataRow('7', (int)SDLScancode.Scancode7, (int)Key.Number7)]
	[DataRow(';', (int)SDLScancode.Semicolon, (int)Key.Semicolon)]
	[DataRow(' ', (int)SDLScancode.Space, (int)Key.Space)]
	public void ACharacterKey_IsNamedByTheCharacterItTypes(int keycode, int scancode, int expectedKey) =>
		Assert.AreEqual((Key)expectedKey, SdlKeyMap.FromSdl(keycode, (SDLScancode)scancode));

	/// <summary>A key that types nothing, or a character ImGui has no key for, is named by where it sits.</summary>
	[TestMethod]
	[DataRow(0x4000003A, (int)SDLScancode.F1, (int)Key.F1)]
	[DataRow(0x40000045, (int)SDLScancode.F12, (int)Key.F12)]
	[DataRow(0, (int)SDLScancode.F13, (int)Key.F13)]
	[DataRow(0, (int)SDLScancode.F24, (int)Key.F24)]
	[DataRow('\r', (int)SDLScancode.Return, (int)Key.Enter)]
	[DataRow(0, (int)SDLScancode.Lctrl, (int)Key.ControlLeft)]
	[DataRow(0, (int)SDLScancode.Rgui, (int)Key.SuperRight)]
	[DataRow(0, (int)SDLScancode.Kp0, (int)Key.Keypad0)]
	[DataRow(0, (int)SDLScancode.Kp5, (int)Key.Keypad5)]
	[DataRow(0, (int)SDLScancode.KpEnter, (int)Key.KeypadEnter)]
	[DataRow(0, (int)SDLScancode.Scancode0, (int)Key.Number0)]
	[DataRow(0, (int)SDLScancode.Scancode3, (int)Key.Number3)]
	[DataRow(0, (int)SDLScancode.Pageup, (int)Key.PageUp)]
	[DataRow(0, (int)SDLScancode.Left, (int)Key.Left)]
	[DataRow(0, (int)SDLScancode.Nonushash, (int)Key.BackSlash)]
	[DataRow(0, (int)SDLScancode.Application, (int)Key.Menu)]
	[DataRow(0xE9, (int)SDLScancode.Scancode2, (int)Key.Number2)]
	public void AKeyWithoutAnAsciiCharacter_IsNamedByItsPosition(int keycode, int scancode, int expectedKey) =>
		Assert.AreEqual((Key)expectedKey, SdlKeyMap.FromSdl(keycode, (SDLScancode)scancode));

	/// <summary>Every ASCII punctuation key ImGui knows comes through as its own key.</summary>
	[TestMethod]
	public void EveryPunctuationCharacter_HasItsKey()
	{
		(char Character, Key Expected)[] rows =
		[
			('\'', Key.Apostrophe), (',', Key.Comma), ('-', Key.Minus), ('.', Key.Period), ('/', Key.Slash),
			('=', Key.Equal), ('[', Key.LeftBracket), ('\\', Key.BackSlash), (']', Key.RightBracket), ('`', Key.GraveAccent),
		];

		foreach ((char character, Key expected) in rows)
		{
			Assert.AreEqual(expected, SdlKeyMap.FromCharacter(character), $"'{character}'");
		}
	}

	/// <summary>A key SDL knows and ImGuiApp has no use for comes through as unknown rather than as a wrong key.</summary>
	[TestMethod]
	public void AKeyImGuiHasNoUseFor_IsUnknown() =>
		Assert.AreEqual(Key.Unknown, SdlKeyMap.FromSdl(0, SDLScancode.Mute));

	/// <summary>SDL numbers its mouse buttons from 1 with middle before right.</summary>
	[TestMethod]
	[DataRow((byte)1, (int)MouseButton.Left)]
	[DataRow((byte)2, (int)MouseButton.Middle)]
	[DataRow((byte)3, (int)MouseButton.Right)]
	[DataRow((byte)4, (int)MouseButton.Button4)]
	[DataRow((byte)5, (int)MouseButton.Button5)]
	[DataRow((byte)9, (int)MouseButton.Unknown)]
	public void SdlMouseButtons_MapToTheMatchingButton(byte sdlButton, int expectedButton) =>
		Assert.AreEqual((MouseButton)expectedButton, SdlKeyMap.FromSdlButton(sdlButton));

	/// <summary>Each cursor shape ImGuiApp can ask for has an SDL system cursor that draws it.</summary>
	[TestMethod]
	[DataRow((int)StandardCursor.Default, (int)SDLSystemCursor.Default)]
	[DataRow((int)StandardCursor.Arrow, (int)SDLSystemCursor.Default)]
	[DataRow((int)StandardCursor.IBeam, (int)SDLSystemCursor.Text)]
	[DataRow((int)StandardCursor.Crosshair, (int)SDLSystemCursor.Crosshair)]
	[DataRow((int)StandardCursor.Hand, (int)SDLSystemCursor.Pointer)]
	[DataRow((int)StandardCursor.HResize, (int)SDLSystemCursor.EwResize)]
	[DataRow((int)StandardCursor.VResize, (int)SDLSystemCursor.NsResize)]
	[DataRow((int)StandardCursor.NwseResize, (int)SDLSystemCursor.NwseResize)]
	[DataRow((int)StandardCursor.NeswResize, (int)SDLSystemCursor.NeswResize)]
	[DataRow((int)StandardCursor.ResizeAll, (int)SDLSystemCursor.Move)]
	[DataRow((int)StandardCursor.NotAllowed, (int)SDLSystemCursor.NotAllowed)]
	[DataRow((int)StandardCursor.Wait, (int)SDLSystemCursor.Wait)]
	[DataRow((int)StandardCursor.WaitArrow, (int)SDLSystemCursor.Progress)]
	public void EachCursorShape_HasTheMatchingSystemCursor(int shape, int expected) =>
		Assert.AreEqual((SDLSystemCursor)expected, SdlKeyMap.ToSdl((StandardCursor)shape));

	/// <summary>A shape outside the enum falls back to the default pointer rather than throwing.</summary>
	/// <summary>Every key position ImGuiApp knows comes through as its own key, at both ends of each range.</summary>
	[TestMethod]
	public void EveryKnownPosition_HasItsKey()
	{
		(SDLScancode Scancode, Key Expected)[] rows =
		[
			(SDLScancode.A, Key.A), (SDLScancode.Z, Key.Z),
			(SDLScancode.Scancode1, Key.Number1), (SDLScancode.Scancode9, Key.Number9), (SDLScancode.Scancode0, Key.Number0),
			(SDLScancode.Return, Key.Enter), (SDLScancode.Escape, Key.Escape), (SDLScancode.Backspace, Key.Backspace),
			(SDLScancode.Tab, Key.Tab), (SDLScancode.Space, Key.Space), (SDLScancode.Minus, Key.Minus),
			(SDLScancode.Equals, Key.Equal), (SDLScancode.Leftbracket, Key.LeftBracket), (SDLScancode.Rightbracket, Key.RightBracket),
			(SDLScancode.Backslash, Key.BackSlash), (SDLScancode.Nonushash, Key.BackSlash), (SDLScancode.Semicolon, Key.Semicolon),
			(SDLScancode.Apostrophe, Key.Apostrophe), (SDLScancode.Grave, Key.GraveAccent), (SDLScancode.Comma, Key.Comma),
			(SDLScancode.Period, Key.Period), (SDLScancode.Slash, Key.Slash), (SDLScancode.Capslock, Key.CapsLock),
			(SDLScancode.F1, Key.F1), (SDLScancode.F12, Key.F12), (SDLScancode.F13, Key.F13), (SDLScancode.F24, Key.F24),
			(SDLScancode.Printscreen, Key.PrintScreen), (SDLScancode.Scrolllock, Key.ScrollLock), (SDLScancode.Pause, Key.Pause),
			(SDLScancode.Insert, Key.Insert), (SDLScancode.Home, Key.Home), (SDLScancode.Pageup, Key.PageUp),
			(SDLScancode.Delete, Key.Delete), (SDLScancode.End, Key.End), (SDLScancode.Pagedown, Key.PageDown),
			(SDLScancode.Right, Key.Right), (SDLScancode.Left, Key.Left), (SDLScancode.Down, Key.Down), (SDLScancode.Up, Key.Up),
			(SDLScancode.Numlockclear, Key.NumLock), (SDLScancode.KpDivide, Key.KeypadDivide), (SDLScancode.KpMultiply, Key.KeypadMultiply),
			(SDLScancode.KpMinus, Key.KeypadSubtract), (SDLScancode.KpPlus, Key.KeypadAdd), (SDLScancode.KpEnter, Key.KeypadEnter),
			(SDLScancode.Kp1, Key.Keypad1), (SDLScancode.Kp9, Key.Keypad9), (SDLScancode.Kp0, Key.Keypad0),
			(SDLScancode.KpPeriod, Key.KeypadDecimal), (SDLScancode.KpEquals, Key.KeypadEqual), (SDLScancode.Nonusbackslash, Key.World1),
			(SDLScancode.Application, Key.Menu), (SDLScancode.Menu, Key.Menu),
			(SDLScancode.Lctrl, Key.ControlLeft), (SDLScancode.Lshift, Key.ShiftLeft), (SDLScancode.Lalt, Key.AltLeft), (SDLScancode.Lgui, Key.SuperLeft),
			(SDLScancode.Rctrl, Key.ControlRight), (SDLScancode.Rshift, Key.ShiftRight), (SDLScancode.Ralt, Key.AltRight), (SDLScancode.Rgui, Key.SuperRight),
		];

		foreach ((SDLScancode scancode, Key expected) in rows)
		{
			Assert.AreEqual(expected, SdlKeyMap.FromScancode(scancode), scancode.ToString());
		}
	}

	[TestMethod]
	public void AnUnknownCursorShape_FallsBackToTheDefaultPointer() =>
		Assert.AreEqual(SDLSystemCursor.Default, SdlKeyMap.ToSdl((StandardCursor)999));
}
