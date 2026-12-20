// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Tests;

using System.Numerics;
using System.Runtime.CompilerServices;

using Hexa.NET.ImGui;
using Hexa.NET.SDL3;

using ktsu.ImGui.App.Testing;
using ktsu.ImGui.App.Tests.Windowing;
using ktsu.ImGui.App.Windowing;

using Controller = ktsu.ImGui.App.ImGuiController.ImGuiController;

using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// ImGui only learns that the pointer has gone, or that another app has focus, when the backend
/// tells it. Without that, whatever was under the pointer stays hovered and held buttons stay held.
/// These drive the controller's handlers against a real context through the harness.
/// </summary>
[TestClass]
public sealed class PointerLeaveAndFocusTests
{
	private static HarnessOptions Window() => new() { Width = 400, Height = 300 };

	[TestMethod]
	public void MouseLeave_MakesTheMousePositionInvalidOnTheNextFrame()
	{
		using ImGuiAppHarness harness = ImGuiAppHarness.Start(new ImGuiAppConfig(), Window());
		ImGui.GetIO().AddMousePosEvent(100f, 100f);
		harness.Step(2);
		Assert.IsTrue(ImGui.IsMousePosValid(), "a pointer inside the window has a valid position");

		Controller.OnMouseLeave(null!);
		harness.Step();

		Assert.IsFalse(ImGui.IsMousePosValid(), "after the pointer leaves, ImGui should see no mouse");
	}

	[TestMethod]
	public void MouseLeave_StopsAButtonUnderThePointerBeingHovered()
	{
		bool hovered = false;
		using ImGuiAppHarness harness = ImGuiAppHarness.Start(
			new ImGuiAppConfig
			{
				OnRender = _ =>
				{
					ImGui.SetNextWindowPos(Vector2.Zero);
					ImGui.SetNextWindowSize(new Vector2(300, 200));
					ImGui.Begin("hover", ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove);
					ImGui.SetCursorPos(new Vector2(20, 20));
					ImGui.Button("Target", new Vector2(120, 40));
					hovered = ImGui.IsItemHovered();
					ImGui.End();
				},
			},
			Window());
		harness.Step(2);
		ImGui.GetIO().AddMousePosEvent(60f, 40f);
		harness.Step(2);
		Assert.IsTrue(hovered, "the button under the pointer is hovered");

		Controller.OnMouseLeave(null!);
		harness.Step(2);

		Assert.IsFalse(hovered, "the button should stop being hovered once the pointer has left");
	}

	[TestMethod]
	public void FocusLost_ReleasesTheButtonsImGuiThinksAreHeld()
	{
		using ImGuiAppHarness harness = ImGuiAppHarness.Start(new ImGuiAppConfig(), Window());
		ImGuiIOPtr io = ImGui.GetIO();
		io.AddMousePosEvent(100f, 100f);
		io.AddMouseButtonEvent(0, true);
		io.AddKeyEvent(ImGuiKey.A, true);
		harness.Step(2);
		Assert.IsTrue(ImGui.IsMouseDown(ImGuiMouseButton.Left));
		Assert.IsTrue(ImGui.IsKeyDown(ImGuiKey.A));

		Controller.OnFocusChanged(false);
		harness.Step();

		Assert.IsFalse(ImGui.IsMouseDown(ImGuiMouseButton.Left), "a button released while another app had focus must not stay held");
		Assert.IsFalse(ImGui.IsKeyDown(ImGuiKey.A), "a key released while another app had focus must not stay held");
	}

	[TestMethod]
	public void FocusGained_LeavesInputAlone()
	{
		using ImGuiAppHarness harness = ImGuiAppHarness.Start(new ImGuiAppConfig(), Window());
		ImGuiIOPtr io = ImGui.GetIO();
		io.AddMousePosEvent(100f, 100f);
		io.AddMouseButtonEvent(0, true);
		harness.Step(2);

		Controller.OnFocusChanged(true);
		harness.Step();

		Assert.IsTrue(ImGui.IsMouseDown(ImGuiMouseButton.Left));
	}

	[TestMethod]
	public void TheController_ForwardsTheWindowsLeaveAndFocusEvents_UntilDisposed()
	{
		using ImGuiAppHarness harness = ImGuiAppHarness.Start(new ImGuiAppConfig(), Window());
		using SdlWindow window = new(new SdlWindowOptions { Title = "Wiring", Size = new Vector2D<int>(640, 480) });
		using SdlInputContext input = (SdlInputContext)window.CreateInput();

		// Only the event wiring is under test, so the controller is built without a GL context:
		// BeginFrame and Dispose skip the context host and renderer when they are absent.
		Controller controller = (Controller)RuntimeHelpers.GetUninitializedObject(typeof(Controller));
		controller._view = window;
		controller._input = input;
		controller.BeginFrame();

		ImGuiIOPtr io = ImGui.GetIO();
		io.AddMousePosEvent(100f, 100f);
		harness.Step(2);
		window.HandleEvent(SdlEvents.Of(SDLEventType.WindowMouseLeave));
		harness.Step();
		Assert.IsFalse(ImGui.IsMousePosValid(), "the window's mouse-leave should reach ImGui through the controller");

		io.AddMousePosEvent(100f, 100f);
		io.AddMouseButtonEvent(0, true);
		harness.Step(2);
		window.HandleEvent(SdlEvents.Of(SDLEventType.WindowFocusLost));
		harness.Step();
		Assert.IsFalse(ImGui.IsMouseDown(ImGuiMouseButton.Left), "the window's focus loss should reach ImGui through the controller");

		controller.Dispose();
		io.AddMousePosEvent(100f, 100f);
		io.AddMouseButtonEvent(0, true);
		harness.Step(2);
		window.HandleEvent(SdlEvents.Of(SDLEventType.WindowMouseLeave));
		window.HandleEvent(SdlEvents.Of(SDLEventType.WindowFocusLost));
		harness.Step();
		Assert.IsTrue(ImGui.IsMousePosValid(), "a disposed controller should no longer listen for mouse-leave");
		Assert.IsTrue(ImGui.IsMouseDown(ImGuiMouseButton.Left), "a disposed controller should no longer listen for focus changes");
	}
}
