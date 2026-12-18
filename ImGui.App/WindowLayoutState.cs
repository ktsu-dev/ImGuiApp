// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App;

/// <summary>
/// Whether the application window is shown normally, minimized, maximized or fullscreen.
/// </summary>
/// <remarks>
/// ImGuiApp owns this type so that its public surface does not name the windowing library behind
/// it. Code that saves and restores the window's layout uses this in place of the windowing
/// library's own enum.
/// </remarks>
public enum WindowLayoutState
{
	/// <summary>The window is neither minimized, maximized nor fullscreen.</summary>
	Normal = 0,

	/// <summary>The window is minimized.</summary>
	Minimized = 1,

	/// <summary>The window fills the work area of its monitor, with its title bar and borders.</summary>
	Maximized = 2,

	/// <summary>The window covers its whole monitor.</summary>
	Fullscreen = 3,
}
