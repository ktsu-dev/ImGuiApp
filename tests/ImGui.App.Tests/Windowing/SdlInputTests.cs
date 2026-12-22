// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Tests.Windowing;

using System.Numerics;

using Hexa.NET.SDL3;

using ktsu.ImGui.App.Windowing;

using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Covers SDL's keyboard, text and mouse events reaching the keyboard and mouse ImGuiApp listens to.
/// </summary>
[TestClass]
public sealed class SdlInputTests : IDisposable
{
	private SdlWindow window = null!;
	private SdlInputContext input = null!;

	[TestInitialize]
	public void Setup()
	{
		window = new SdlWindow(new SdlWindowOptions { Title = "Input", Size = new Vector2D<int>(640, 480) });
		input = (SdlInputContext)window.CreateInput();
	}

	public void Dispose()
	{
		input?.Dispose();
		window?.Dispose();
	}

	private IKeyboard Keyboard => input.Keyboards[0];

	private IMouse Mouse => input.Mice[0];

	[TestMethod]
	public void TheContext_HasOneKeyboardAndOneMouseWithACursor()
	{
		Assert.HasCount(1, input.Keyboards);
		Assert.HasCount(1, input.Mice);
		Assert.IsNotNull(Mouse.Cursor);
	}

	[TestMethod]
	public void ThePointerLeavingTheWindow_RaisesMouseLeaveThroughTheWindowsEventLoop()
	{
		int left = 0;
		Mouse.MouseLeave += _ => left++;

		window.HandleEvent(SdlEvents.Of(SDLEventType.WindowMouseLeave));

		Assert.AreEqual(1, left);
	}

	[TestMethod]
	public void AKeyPress_RaisesKeyDownWithTheKeyAndItsScancode()
	{
		List<(Key Key, int Scancode)> downs = [];
		Keyboard.KeyDown += (_, key, scancode) => downs.Add((key, scancode));

		input.Dispatch(SdlEvents.Key(SDLEventType.KeyDown, 'z', SDLScancode.Z));

		Assert.HasCount(1, downs);
		Assert.AreEqual((Key.Z, (int)SDLScancode.Z), downs[0]);
	}

	[TestMethod]
	public void AutoRepeat_DoesNotRaiseMoreKeyDowns()
	{
		int downs = 0;
		Keyboard.KeyDown += (_, _, _) => downs++;

		input.Dispatch(SdlEvents.Key(SDLEventType.KeyDown, 'a', SDLScancode.A));
		input.Dispatch(SdlEvents.Key(SDLEventType.KeyDown, 'a', SDLScancode.A, repeat: true));
		input.Dispatch(SdlEvents.Key(SDLEventType.KeyDown, 'a', SDLScancode.A, repeat: true));

		Assert.AreEqual(1, downs, "ImGui repeats held keys itself, so SDL's repeats would double them.");
	}

	[TestMethod]
	public void AKeyRelease_RaisesKeyUp()
	{
		List<Key> ups = [];
		Keyboard.KeyUp += (_, key, _) => ups.Add(key);

		input.Dispatch(SdlEvents.Key(SDLEventType.KeyUp, 0, SDLScancode.Lshift));

		Key[] expected = [Key.ShiftLeft];
		CollectionAssert.AreEqual(expected, ups);
	}

	[TestMethod]
	public void TypedText_RaisesOneKeyCharPerCharacter()
	{
		List<char> typed = [];
		Keyboard.KeyChar += (_, character) => typed.Add(character);

		SdlEvents.WithUtf8("hé€", utf8 => input.Dispatch(SdlEvents.Text(utf8)));

		char[] expected = ['h', 'é', '€'];
		CollectionAssert.AreEqual(expected, typed);
	}

	[TestMethod]
	public void EmptyText_RaisesNothing()
	{
		int typed = 0;
		Keyboard.KeyChar += (_, _) => typed++;

		input.Dispatch(SdlEvents.Text(0));

		Assert.AreEqual(0, typed);
	}

	[TestMethod]
	public void PointerMotion_MovesThePositionAndRaisesMouseMove()
	{
		List<Vector2> moves = [];
		Mouse.MouseMove += (_, position) => moves.Add(position);

		input.Dispatch(SdlEvents.Motion(120.5f, 45f));

		Assert.AreEqual(new Vector2(120.5f, 45f), Mouse.Position);
		Vector2[] expected = [new Vector2(120.5f, 45f)];
		CollectionAssert.AreEqual(expected, moves);
	}

	[TestMethod]
	public void MouseButtons_RaiseDownAndUpWithTheButton()
	{
		List<string> seen = [];
		Mouse.MouseDown += (_, button) => seen.Add($"down {button}");
		Mouse.MouseUp += (_, button) => seen.Add($"up {button}");

		input.Dispatch(SdlEvents.Button(SDLEventType.MouseButtonDown, 3));
		input.Dispatch(SdlEvents.Button(SDLEventType.MouseButtonUp, 3));

		string[] expected = ["down Right", "up Right"];
		CollectionAssert.AreEqual(expected, seen);
	}

	[TestMethod]
	public void TheWheel_ScrollsVerticallyByWhatSdlReports()
	{
		List<ScrollWheel> scrolls = [];
		Mouse.Scroll += (_, wheel) => scrolls.Add(wheel);

		input.Dispatch(SdlEvents.Wheel(0f, -1f, SDLMouseWheelDirection.Normal));
		input.Dispatch(SdlEvents.Wheel(0f, 2f, SDLMouseWheelDirection.Normal));

		ScrollWheel[] expected = [new ScrollWheel(0f, -1f), new ScrollWheel(0f, 2f)];
		CollectionAssert.AreEqual(expected, scrolls);
	}

	[TestMethod]
	public void AWheelTurnedRight_ReachesImGuiAsNegativeX()
	{
		// SDL: x > 0 is right. ImGui's AddMouseWheelEvent: wheel_x < 0 scrolls right.
		List<ScrollWheel> scrolls = [];
		Mouse.Scroll += (_, wheel) => scrolls.Add(wheel);

		input.Dispatch(SdlEvents.Wheel(1f, 0f, SDLMouseWheelDirection.Normal));
		input.Dispatch(SdlEvents.Wheel(-0.5f, 0f, SDLMouseWheelDirection.Normal));

		ScrollWheel[] expected = [new ScrollWheel(-1f, 0f), new ScrollWheel(0.5f, 0f)];
		CollectionAssert.AreEqual(expected, scrolls);
	}

	[TestMethod]
	public void AFlippedWheel_ScrollsTheSameAsANormalOne_BecauseSdlAlreadyAppliedNaturalScrolling()
	{
		List<ScrollWheel> scrolls = [];
		Mouse.Scroll += (_, wheel) => scrolls.Add(wheel);

		input.Dispatch(SdlEvents.Wheel(0.5f, -1f, SDLMouseWheelDirection.Normal));
		input.Dispatch(SdlEvents.Wheel(0.5f, -1f, SDLMouseWheelDirection.Flipped));

		ScrollWheel[] expected = [new ScrollWheel(-0.5f, -1f), new ScrollWheel(-0.5f, -1f)];
		CollectionAssert.AreEqual(expected, scrolls);
	}

	[TestMethod]
	public void AnEventThatIsNotInput_IsIgnored()
	{
		int raised = 0;
		Keyboard.KeyDown += (_, _, _) => raised++;
		Keyboard.KeyChar += (_, _) => raised++;
		Mouse.MouseMove += (_, _) => raised++;

		input.Dispatch(SdlEvents.Of(SDLEventType.ClipboardUpdate));

		Assert.AreEqual(0, raised);
	}
}
