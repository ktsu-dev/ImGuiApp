// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Tests.Windowing;

using Hexa.NET.SDL3;

using ktsu.ImGui.App.Windowing;

/// <summary>
/// Makes an <see cref="SdlWindow"/> count as open until this is disposed, so what an open window does
/// can be tested without a display.
/// </summary>
/// <remarks>
/// The handle it stands in with points at nothing, so a test may only use members that never pass it to SDL:
/// <see cref="SdlWindow.Close"/>, <see cref="SdlWindow.BeginEventPump"/> and <see cref="SdlWindow.HandleEvent"/>.
/// Disposing takes it away again before the window's own Dispose would hand it to SDL.
/// </remarks>
internal sealed class OpenWindow : IDisposable
{
	private readonly SdlWindow window;

	internal unsafe OpenWindow(SdlWindow window)
	{
		this.window = window;
		window.Handle = new SDLWindowPtr((SDLWindow*)1);
	}

	public void Dispose() => window.Handle = SDLWindowPtr.Null;
}
