// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Tests.Windowing;

using System.Numerics;

using Hexa.NET.SDL3;

using ktsu.ImGui.App.Windowing;

using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Covers the SDL window before it opens and how it acts on the events SDL queues for it, driven
/// with built events so no display is needed.
/// </summary>
[TestClass]
public sealed class SdlWindowTests : IDisposable
{
	private SdlWindow window = null!;

	[TestInitialize]
	public void Setup() => window = new SdlWindow(new SdlWindowOptions
	{
		Title = "Demo",
		Size = new Vector2D<int>(1280, 720),
		Position = new Vector2D<int>(160, 140),
	});

	public void Dispose() => window?.Dispose();

	[TestMethod]
	public void BeforeItOpens_TheWindowReportsWhatItWillOpenWith()
	{
		Assert.AreEqual("Demo", window.Title);
		Assert.AreEqual(new Vector2D<int>(1280, 720), window.Size);
		Assert.AreEqual(new Vector2D<int>(1280, 720), window.FramebufferSize);
		Assert.AreEqual(new Vector2D<int>(160, 140), window.Position);
		Assert.AreEqual(WindowLayoutState.Normal, window.WindowState);
		Assert.IsFalse(window.IsClosing);
		Assert.IsNull(window.Monitor);
		Assert.IsNull(window.GLContext);
		Assert.AreEqual(0, window.Win32Handle);
		Assert.AreEqual(0, window.CocoaHandle);
	}

	[TestMethod]
	public void BeforeItOpens_ChangesAreKeptForWhenItDoes()
	{
		window.Title = "Renamed";
		window.Size = new Vector2D<int>(800, 600);
		window.Position = new Vector2D<int>(10, 20);
		window.WindowState = WindowLayoutState.Maximized;
		window.SetWindowIcon([new RawImage(1, 1, new byte[4])]);
		window.Focus();

		Assert.AreEqual("Renamed", window.Title);
		Assert.AreEqual(new Vector2D<int>(800, 600), window.Size);
		Assert.AreEqual(new Vector2D<int>(10, 20), window.Position);
		Assert.AreEqual(WindowLayoutState.Maximized, window.WindowState);
	}

	[TestMethod]
	public void ANullTitle_IsKeptAsEmpty()
	{
		window.Title = null!;

		Assert.AreEqual(string.Empty, window.Title);
	}

	[TestMethod]
	public void ClosingBeforeItOpens_MarksItClosingSoRunReturnsAtOnce()
	{
		int closingRaised = 0;
		window.Closing += () => closingRaised++;

		window.Close();

		Assert.IsTrue(window.IsClosing);
		Assert.AreEqual(0, closingRaised, "Nothing is open yet, so there is nothing to ask about.");
	}

	[TestMethod]
	public void ClosingWhileOpen_WaitsForTheNextPumpToRaiseClosing()
	{
		// An application's File > Exit calls Close in the middle of a frame, and the Closing handler frees
		// what the rest of that frame draws with (ktsu-dev/ImGuiApp#799).
		using OpenWindow open = new(window);
		int closingRaised = 0;
		window.Closing += () => closingRaised++;

		window.Close();

		Assert.AreEqual(0, closingRaised, "The frame that asked to close is still being drawn.");
		Assert.IsFalse(window.IsClosing);

		window.BeginEventPump();

		Assert.AreEqual(1, closingRaised);
		Assert.IsTrue(window.IsClosing);
	}

	[TestMethod]
	public void ClosingTwiceInOneFrame_ConsultsTheClosingHandlerOnce()
	{
		using OpenWindow open = new(window);
		int attempts = 0;
		window.Closing += () => attempts++;

		window.Close();
		window.Close();
		window.BeginEventPump();

		Assert.AreEqual(1, attempts);
	}

	[TestMethod]
	public void ACancelledClose_IsNotAskedAgainUntilCloseIsCalledAgain()
	{
		using OpenWindow open = new(window);
		int attempts = 0;
		window.Closing += () =>
		{
			attempts++;
			window.IsClosing = attempts > 1;
		};

		window.Close();
		window.BeginEventPump();
		window.BeginEventPump();

		Assert.AreEqual(1, attempts);
		Assert.IsFalse(window.IsClosing, "The handler kept the window open.");

		window.Close();
		window.BeginEventPump();

		Assert.AreEqual(2, attempts);
		Assert.IsTrue(window.IsClosing);
	}

	[TestMethod]
	[DataRow((int)SDLEventType.WindowCloseRequested)]
	[DataRow((int)SDLEventType.Quit)]
	public void ACloseRequest_RaisesClosingWithTheWindowMarkedClosing(int eventType)
	{
		bool closingDuringHandler = false;
		window.Closing += () => closingDuringHandler = window.IsClosing;

		window.HandleEvent(SdlEvents.Of((SDLEventType)eventType));

		Assert.IsTrue(closingDuringHandler);
		Assert.IsTrue(window.IsClosing);
	}

	[TestMethod]
	public void OneClickOnTheCloseButton_ConsultsTheClosingHandlerOnce()
	{
		// SDL3 posts Quit right after WindowCloseRequested when the last window is closed (ktsu-dev/ImGuiApp#800).
		int attempts = 0;
		window.Closing += () =>
		{
			attempts++;
			window.IsClosing = false;
		};

		window.BeginEventPump();
		window.HandleEvent(SdlEvents.Of(SDLEventType.WindowCloseRequested));
		window.HandleEvent(SdlEvents.Of(SDLEventType.Quit));

		Assert.AreEqual(1, attempts);
	}

	[TestMethod]
	public void AnAcceptedCloseFollowedByQuit_RaisesClosingOnce()
	{
		int closingRaised = 0;
		window.Closing += () => closingRaised++;

		window.BeginEventPump();
		window.HandleEvent(SdlEvents.Of(SDLEventType.WindowCloseRequested));
		window.HandleEvent(SdlEvents.Of(SDLEventType.Quit));

		Assert.AreEqual(1, closingRaised);
		Assert.IsTrue(window.IsClosing);
	}

	[TestMethod]
	public void AQuitInALaterPump_IsStillAskedAfterACancelledClose()
	{
		// A cancelled close-button click must not swallow a later OS-initiated quit (Cmd+Q, logoff).
		int attempts = 0;
		window.Closing += () =>
		{
			attempts++;
			window.IsClosing = attempts > 1;
		};

		window.BeginEventPump();
		window.HandleEvent(SdlEvents.Of(SDLEventType.WindowCloseRequested));
		window.BeginEventPump();
		window.HandleEvent(SdlEvents.Of(SDLEventType.Quit));

		Assert.AreEqual(2, attempts);
		Assert.IsTrue(window.IsClosing);
	}

	[TestMethod]
	public void TwoCloseButtonClicksInOnePump_AreEachAsked()
	{
		int attempts = 0;
		window.Closing += () =>
		{
			attempts++;
			window.IsClosing = false;
		};

		window.BeginEventPump();
		window.HandleEvent(SdlEvents.Of(SDLEventType.WindowCloseRequested));
		window.HandleEvent(SdlEvents.Of(SDLEventType.WindowCloseRequested));

		Assert.AreEqual(2, attempts);
	}

	[TestMethod]
	public void AClosingHandler_CanKeepTheWindowOpen()
	{
		window.Closing += () => window.IsClosing = false;

		window.HandleEvent(SdlEvents.Of(SDLEventType.WindowCloseRequested));

		Assert.IsFalse(window.IsClosing, "This is how an unsaved-changes prompt cancels the close.");
	}

	[TestMethod]
	public void ResizeMoveAndPixelSizeEvents_ReachTheirHandlers()
	{
		List<string> seen = [];
		window.Resize += size => seen.Add($"resize {size}");
		window.FramebufferResize += size => seen.Add($"pixels {size}");
		window.Move += position => seen.Add($"move {position}");

		window.HandleEvent(SdlEvents.Window(SDLEventType.WindowResized, 900, 560));
		window.HandleEvent(SdlEvents.Window(SDLEventType.WindowPixelSizeChanged, 1800, 1120));
		window.HandleEvent(SdlEvents.Window(SDLEventType.WindowMoved, -20, 30));

		string[] expected = ["resize <900, 560>", "pixels <1800, 1120>", "move <-20, 30>"];
		CollectionAssert.AreEqual(expected, seen);
	}

	[TestMethod]
	public void FocusEvents_ReportGainedAndLost()
	{
		List<bool> focus = [];
		window.FocusChanged += focus.Add;

		window.HandleEvent(SdlEvents.Of(SDLEventType.WindowFocusGained));
		window.HandleEvent(SdlEvents.Of(SDLEventType.WindowFocusLost));

		bool[] expected = [true, false];
		CollectionAssert.AreEqual(expected, focus);
	}

	[TestMethod]
	public void FilesDroppedTogether_ArriveAsOneDrop()
	{
		List<string[]> drops = [];
		window.FileDrop += (paths, _) => drops.Add(paths);

		window.HandleEvent(SdlEvents.Of(SDLEventType.DropBegin));
		SdlEvents.WithUtf8("/photos/a.png", utf8 => window.HandleEvent(SdlEvents.DropFile(utf8)));
		SdlEvents.WithUtf8("/photos/café.jpg", utf8 => window.HandleEvent(SdlEvents.DropFile(utf8)));
		window.HandleEvent(SdlEvents.Of(SDLEventType.DropComplete));

		Assert.HasCount(1, drops);
		string[] expected = ["/photos/a.png", "/photos/café.jpg"];
		CollectionAssert.AreEqual(expected, drops[0]);
	}

	[TestMethod]
	public void ADrop_CarriesTheDropEventsPosition_NotThePointersLastMove()
	{
		IInputContext input = window.CreateInput();
		window.HandleEvent(SdlEvents.Motion(1270, 300));
		List<Vector2> positions = [];
		window.FileDrop += (_, position) => positions.Add(position);

		window.HandleEvent(SdlEvents.Of(SDLEventType.DropBegin));
		SdlEvents.WithUtf8("/photos/a.png", utf8 => window.HandleEvent(SdlEvents.DropFile(utf8, 100, 40)));
		window.HandleEvent(SdlEvents.Of(SDLEventType.DropComplete));

		Assert.AreEqual(new Vector2(1270, 300), input.Mice[0].Position, "The mouse never moved to the drop point.");
		Vector2[] expected = [new(100, 40)];
		CollectionAssert.AreEqual(expected, positions);
	}

	[TestMethod]
	public void ADropWithNoFiles_RaisesNothing()
	{
		int drops = 0;
		window.FileDrop += (_, _) => drops++;

		window.HandleEvent(SdlEvents.Of(SDLEventType.DropBegin));
		window.HandleEvent(SdlEvents.DropFile(0));
		SdlEvents.WithUtf8(string.Empty, utf8 => window.HandleEvent(SdlEvents.DropFile(utf8)));
		window.HandleEvent(SdlEvents.Of(SDLEventType.DropComplete));

		Assert.AreEqual(0, drops, "Dragged text or an empty path is not a file.");
	}

	[TestMethod]
	public void ANewDrop_ForgetsPathsFromOneThatNeverCompleted()
	{
		List<string[]> drops = [];
		window.FileDrop += (paths, _) => drops.Add(paths);

		window.HandleEvent(SdlEvents.Of(SDLEventType.DropBegin));
		SdlEvents.WithUtf8("/abandoned.png", utf8 => window.HandleEvent(SdlEvents.DropFile(utf8)));
		window.HandleEvent(SdlEvents.Of(SDLEventType.DropBegin));
		SdlEvents.WithUtf8("/kept.png", utf8 => window.HandleEvent(SdlEvents.DropFile(utf8)));
		window.HandleEvent(SdlEvents.Of(SDLEventType.DropComplete));

		Assert.HasCount(1, drops);
		string[] expected = ["/kept.png"];
		CollectionAssert.AreEqual(expected, drops[0]);
	}

	[TestMethod]
	public void InputEvents_ReachTheInputContext()
	{
		IInputContext input = window.CreateInput();
		List<Key> downs = [];
		input.Keyboards[0].KeyDown += (_, key, _) => downs.Add(key);

		window.HandleEvent(SdlEvents.Key(SDLEventType.KeyDown, 'q', SDLScancode.Q));

		Key[] expected = [Key.Q];
		CollectionAssert.AreEqual(expected, downs);
	}

	[TestMethod]
	public void ADisposedInputContext_StopsReceivingEvents()
	{
		IInputContext input = window.CreateInput();
		int downs = 0;
		input.Keyboards[0].KeyDown += (_, _, _) => downs++;

		input.Dispose();
		window.HandleEvent(SdlEvents.Key(SDLEventType.KeyDown, 'q', SDLScancode.Q));

		Assert.AreEqual(0, downs);
	}

	[TestMethod]
	public void DisposingAnOlderInputContext_LeavesTheCurrentOneConnected()
	{
		IInputContext older = window.CreateInput();
		IInputContext current = window.CreateInput();
		int downs = 0;
		current.Keyboards[0].KeyDown += (_, _, _) => downs++;

		older.Dispose();
		window.HandleEvent(SdlEvents.Key(SDLEventType.KeyDown, 'q', SDLScancode.Q));

		Assert.AreEqual(1, downs);
	}

	[TestMethod]
	public void DisposingTwice_IsHarmless()
	{
		window.CreateInput();

		window.Dispose();
		window.Dispose();

		Assert.IsFalse(window.IsClosing);
	}

	/// <summary>SDL's flags say which layout the window is in, with fullscreen winning over the others.</summary>
	[TestMethod]
	public void TheWindowFlags_GiveTheLayoutState()
	{
		Assert.AreEqual(WindowLayoutState.Normal, SdlWindow.LayoutStateFromFlags(SDLWindowFlags.Resizable));
		Assert.AreEqual(WindowLayoutState.Maximized, SdlWindow.LayoutStateFromFlags(SDLWindowFlags.Maximized));
		Assert.AreEqual(WindowLayoutState.Minimized, SdlWindow.LayoutStateFromFlags(SDLWindowFlags.Minimized | SDLWindowFlags.Maximized));
		Assert.AreEqual(WindowLayoutState.Fullscreen, SdlWindow.LayoutStateFromFlags(SDLWindowFlags.Fullscreen | SDLWindowFlags.Maximized));
	}

	/// <summary>Before it opens the window is on no monitor.</summary>
	[TestMethod]
	public void BeforeItOpens_TheWindowIsOnNoMonitor() => Assert.IsNull(window.Monitor);

	/// <summary>A display SDL can't name is no monitor, and one it can name keeps the same monitor.</summary>
	[TestMethod]
	public void EachDisplay_KeepsOneMonitor()
	{
		Assert.IsNull(window.MonitorFor(0));

		IMonitor? first = window.MonitorFor(7);
		Assert.IsNotNull(first);
		Assert.AreSame(first, window.MonitorFor(7));
		Assert.AreNotSame(first, window.MonitorFor(8));
		Assert.AreEqual(7u, ((SdlMonitor)first).DisplayId);
	}
}
