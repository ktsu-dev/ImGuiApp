// Copyright (c) 2023-2026 ktsu-dev contributors

#if !IOS
namespace ktsu.ImGui.App;

using Silk.NET.Windowing;

/// <summary>
/// Converts between <see cref="WindowLayoutState"/> and the windowing library's own state, at the
/// one place the two meet: the desktop window.
/// </summary>
internal static class WindowLayoutStateConversion
{
	/// <summary>Converts the windowing library's state to the public <see cref="WindowLayoutState"/>.</summary>
	/// <param name="state">The window's state as the windowing library reports it.</param>
	/// <returns>The matching layout state.</returns>
	internal static WindowLayoutState ToLayoutState(this WindowState state) => state switch
	{
		WindowState.Minimized => WindowLayoutState.Minimized,
		WindowState.Maximized => WindowLayoutState.Maximized,
		WindowState.Fullscreen => WindowLayoutState.Fullscreen,
		_ => WindowLayoutState.Normal,
	};

	/// <summary>Converts a <see cref="WindowLayoutState"/> to the windowing library's state.</summary>
	/// <param name="state">The layout state to apply.</param>
	/// <returns>The matching windowing library state.</returns>
	internal static WindowState ToWindowState(this WindowLayoutState state) => state switch
	{
		WindowLayoutState.Minimized => WindowState.Minimized,
		WindowLayoutState.Maximized => WindowState.Maximized,
		WindowLayoutState.Fullscreen => WindowState.Fullscreen,
		_ => WindowState.Normal,
	};
}
#endif
