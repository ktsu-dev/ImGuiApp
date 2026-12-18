// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Tests;

using System.Numerics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using ktsu.ImGui.App.Windowing;

/// <summary>
/// Provides helper methods for testing ImGuiApp components.
/// </summary>
public static class TestHelpers
{
	/// <summary>
	/// Creates a mock window with default settings.
	/// </summary>
	/// <returns>A mock IWindow instance.</returns>
	internal static Mock<IWindow> CreateMockWindow()
	{
		Mock<IWindow> mockWindow = new();
		mockWindow.Setup(w => w.Size).Returns(new Vector2D<int>(1280, 720));
		mockWindow.Setup(w => w.Position).Returns(new Vector2D<int>(0, 0));
		mockWindow.Setup(w => w.WindowState).Returns(WindowLayoutState.Normal);

		// Set up window lifecycle events
		WindowEventHandlers handlers = new();

		// Setup event raising capabilities
		mockWindow.SetupAdd(x => x.Load += It.IsAny<Action>())
			.Callback<Action>(handlers.LoadHandlers.Add);
		mockWindow.SetupAdd(x => x.Update += It.IsAny<Action<double>>())
			.Callback<Action<double>>(handlers.UpdateHandlers.Add);
		mockWindow.SetupAdd(x => x.Render += It.IsAny<Action<double>>())
			.Callback<Action<double>>(handlers.RenderHandlers.Add);
		mockWindow.SetupAdd(x => x.Closing += It.IsAny<Action>())
			.Callback<Action>(handlers.CloseHandlers.Add);

		// Store the handlers in a static dictionary
		WindowHandlers[mockWindow.Object] = handlers;

		// Setup IsClosing property
		mockWindow.SetupProperty(w => w.IsClosing, false);

		// Title is read and written by ImGuiApp.SetWindowTitle / WindowTitle.
		mockWindow.SetupProperty(w => w.Title, nameof(ImGuiApp));

		return mockWindow;
	}

	// Static dictionary to store handlers for each mock window
	private static readonly Dictionary<IWindow, WindowEventHandlers> WindowHandlers = [];

	/// <summary>
	/// Creates a test configuration with optional customization.
	/// </summary>
	/// <param name="title">The window title.</param>
	/// <param name="iconPath">The path to the window icon.</param>
	/// <returns>An ImGuiAppConfig instance.</returns>
	public static ImGuiAppConfig CreateTestConfig(string title = "Test Window", string iconPath = "")
	{
		Mock<IWindow> mockWindow = CreateMockWindow();

		return new ImGuiAppConfig
		{
			Title = title,
			IconPath = iconPath,
			TestMode = true,
			TestWindow = mockWindow.Object,
			InitialWindowState = new ImGuiAppWindowState
			{
				Size = new Vector2(800, 600),
				Pos = new Vector2(100, 100),
				LayoutState = WindowLayoutState.Normal
			}
		};
	}

	/// <summary>
	/// Helper class to store window event handlers for testing.
	/// </summary>
	internal sealed class WindowEventHandlers
	{
		public List<Action> LoadHandlers { get; } = [];
		public List<Action<double>> UpdateHandlers { get; } = [];
		public List<Action<double>> RenderHandlers { get; } = [];
		public List<Action> CloseHandlers { get; } = [];
	}

	/// <summary>
	/// Simulates a window lifecycle for testing.
	/// </summary>
	/// <param name="window">The mock window to simulate.</param>
	/// <exception cref="ArgumentNullException">Thrown when window is null.</exception>
	/// <exception cref="ArgumentException">Thrown when window is not a mock window created by CreateMockWindow.</exception>
	internal static void SimulateWindowLifecycle(IWindow window)
	{
		ArgumentNullException.ThrowIfNull(window);

		if (!WindowHandlers.TryGetValue(window, out WindowEventHandlers? handlers))
		{
			throw new ArgumentException("Window is not a mock window created by CreateMockWindow", nameof(window));
		}

		// Trigger Load
		foreach (Action handler in handlers.LoadHandlers)
		{
			handler();
		}

		// Simulate a few frames
		for (int i = 0; i < 3; i++)
		{
			foreach (Action<double> handler in handlers.UpdateHandlers)
			{
				handler(0.016); // ~60 FPS
			}

			foreach (Action<double> handler in handlers.RenderHandlers)
			{
				handler(0.016);
			}
		}

		// Trigger Close
		window.IsClosing = true;
		foreach (Action handler in handlers.CloseHandlers)
		{
			handler();
		}

		// Clean up
		WindowHandlers.Remove(window);
	}

	/// <summary>
	/// Raises just the window's Closing event, without the rest of the lifecycle, and without
	/// unregistering the handlers so it can be raised again.
	/// </summary>
	/// <param name="window">The mock window whose Closing handlers should run.</param>
	/// <exception cref="ArgumentNullException">Thrown when window is null.</exception>
	/// <exception cref="ArgumentException">Thrown when window is not a mock window created by CreateMockWindow.</exception>
	internal static void SimulateClosing(IWindow window)
	{
		ArgumentNullException.ThrowIfNull(window);

		if (!WindowHandlers.TryGetValue(window, out WindowEventHandlers? handlers))
		{
			throw new ArgumentException("Window is not a mock window created by CreateMockWindow", nameof(window));
		}

		// The backend sets this before raising Closing; a cancelling handler clears it again.
		window.IsClosing = true;
		foreach (Action handler in handlers.CloseHandlers)
		{
			handler();
		}
	}

	/// <summary>
	/// Verifies that a window's properties match the expected values.
	/// </summary>
	/// <param name="window">The window to verify.</param>
	/// <param name="expectedSize">The expected window size.</param>
	/// <param name="expectedPosition">The expected window position.</param>
	/// <param name="expectedState">The expected window state.</param>
	/// <exception cref="ArgumentNullException">Thrown when window is null.</exception>
	internal static void VerifyWindowProperties(
		IWindow window,
		Vector2D<int> expectedSize,
		Vector2D<int> expectedPosition,
		WindowLayoutState expectedState)
	{
		ArgumentNullException.ThrowIfNull(window);

		Assert.AreEqual(expectedSize, window.Size);
		Assert.AreEqual(expectedPosition, window.Position);
		Assert.AreEqual(expectedState, window.WindowState);
	}
}
