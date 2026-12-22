// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Windowing;

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.InteropServices;

using Hexa.NET.SDL3;

/// <summary>
/// The keyboard and mouse of an <see cref="SdlWindow"/>, fed from the window's event loop.
/// </summary>
internal sealed class SdlInputContext : IInputContext
{
	private readonly SdlWindow window;
	private readonly SdlKeyboard keyboard = new();
	private readonly SdlMouse mouse;

	/// <summary>Initializes the input context of a window.</summary>
	/// <param name="window">The window whose events feed it.</param>
	internal SdlInputContext(SdlWindow window)
	{
		this.window = window;
		mouse = new SdlMouse(new SdlCursor(window));
		Keyboards = [keyboard];
		Mice = [mouse];
	}

	/// <inheritdoc/>
	public IReadOnlyList<IKeyboard> Keyboards { get; }

	/// <inheritdoc/>
	public IReadOnlyList<IMouse> Mice { get; }

	/// <summary>Passes one input event to the keyboard or the mouse.</summary>
	/// <param name="sdlEvent">The event.</param>
	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "Reads the UTF-8 text SDL owns for the duration of the event; the string is copied before returning.")]
	internal unsafe void Dispatch(in SDLEvent sdlEvent)
	{
		switch ((SDLEventType)sdlEvent.Type)
		{
			case SDLEventType.KeyDown when sdlEvent.Key.Repeat == 0:
				keyboard.RaiseKey(SdlKeyMap.FromSdl(sdlEvent.Key.Key, sdlEvent.Key.Scancode), (int)sdlEvent.Key.Scancode, down: true);
				break;
			case SDLEventType.KeyUp:
				keyboard.RaiseKey(SdlKeyMap.FromSdl(sdlEvent.Key.Key, sdlEvent.Key.Scancode), (int)sdlEvent.Key.Scancode, down: false);
				break;
			case SDLEventType.TextInput:
				keyboard.RaiseText(Marshal.PtrToStringUTF8((nint)sdlEvent.Text.Text));
				break;
			case SDLEventType.WindowMouseLeave:
				mouse.RaiseLeave();
				break;
			case SDLEventType.MouseMotion:
				mouse.RaiseMove(new Vector2(sdlEvent.Motion.X, sdlEvent.Motion.Y));
				break;
			case SDLEventType.MouseButtonDown:
				mouse.RaiseButton(SdlKeyMap.FromSdlButton(sdlEvent.Button.Button), down: true);
				break;
			case SDLEventType.MouseButtonUp:
				mouse.RaiseButton(SdlKeyMap.FromSdlButton(sdlEvent.Button.Button), down: false);
				break;
			case SDLEventType.MouseWheel:
				// SDL's x is positive to the right; ImGui's wheel_x is positive to the left, so it is
				// negated, as imgui_impl_sdl3.cpp does. Direction is deliberately ignored: SDL has
				// already applied the OS natural-scrolling setting to x and y, and Flipped only reports
				// that it did. Undoing it would scroll against the user's setting.
				mouse.RaiseScroll(new ScrollWheel(-sdlEvent.Wheel.X, sdlEvent.Wheel.Y));
				break;
			default:
				break;
		}
	}

	/// <summary>Stops the window feeding this context.</summary>
	public void Dispose() => window.DetachInput(this);
}

/// <summary>An SDL window's keyboard.</summary>
internal sealed class SdlKeyboard : IKeyboard
{
	/// <inheritdoc/>
	public event Action<IKeyboard, Key, int>? KeyDown;

	/// <inheritdoc/>
	public event Action<IKeyboard, Key, int>? KeyUp;

	/// <inheritdoc/>
	public event Action<IKeyboard, char>? KeyChar;

	/// <summary>Raises <see cref="KeyDown"/> or <see cref="KeyUp"/>.</summary>
	/// <param name="key">The key.</param>
	/// <param name="scancode">The key's scancode.</param>
	/// <param name="down">Whether the key went down.</param>
	internal void RaiseKey(Key key, int scancode, bool down) => (down ? KeyDown : KeyUp)?.Invoke(this, key, scancode);

	/// <summary>Raises <see cref="KeyChar"/> for each UTF-16 unit of typed text.</summary>
	/// <param name="text">The text.</param>
	internal void RaiseText(string? text)
	{
		foreach (char character in text ?? string.Empty)
		{
			KeyChar?.Invoke(this, character);
		}
	}
}

/// <summary>An SDL window's mouse.</summary>
/// <param name="cursor">The window's cursor.</param>
internal sealed class SdlMouse(ICursor cursor) : IMouse
{
	/// <inheritdoc/>
	public Vector2 Position { get; private set; }

	/// <inheritdoc/>
	public ICursor Cursor { get; } = cursor;

	/// <inheritdoc/>
	public event Action<IMouse, MouseButton>? MouseDown;

	/// <inheritdoc/>
	public event Action<IMouse, MouseButton>? MouseUp;

	/// <inheritdoc/>
	public event Action<IMouse, Vector2>? MouseMove;

	/// <inheritdoc/>
	public event Action<IMouse, ScrollWheel>? Scroll;

	/// <inheritdoc/>
	public event Action<IMouse>? MouseLeave;

	/// <summary>Records the pointer's position and raises <see cref="MouseMove"/>.</summary>
	/// <param name="position">The position in window units.</param>
	internal void RaiseMove(Vector2 position)
	{
		Position = position;
		MouseMove?.Invoke(this, position);
	}

	/// <summary>Raises <see cref="MouseDown"/> or <see cref="MouseUp"/>.</summary>
	/// <param name="button">The button.</param>
	/// <param name="down">Whether it went down.</param>
	internal void RaiseButton(MouseButton button, bool down) => (down ? MouseDown : MouseUp)?.Invoke(this, button);

	/// <summary>Raises <see cref="Scroll"/>.</summary>
	/// <param name="wheel">How far the wheel turned.</param>
	internal void RaiseScroll(ScrollWheel wheel) => Scroll?.Invoke(this, wheel);

	/// <summary>Raises <see cref="MouseLeave"/>.</summary>
	internal void RaiseLeave() => MouseLeave?.Invoke(this);
}

/// <summary>An SDL window's pointer.</summary>
/// <param name="window">The window.</param>
[ExcludeFromCodeCoverage(Justification = "Shows and hides the native pointer, which needs a display. The cursor ImGui picks is chosen in PlatformCursor, which is tested.")]
internal sealed class SdlCursor(SdlWindow window) : ICursor
{
	/// <inheritdoc/>
	public CursorMode CursorMode
	{
		get;
		set
		{
			field = value;
			bool captured = value is CursorMode.Disabled or CursorMode.Raw;
			if (!window.Handle.IsNull)
			{
				SDL.SetWindowRelativeMouseMode(window.Handle, captured);
			}

			if (value == CursorMode.Normal)
			{
				SDL.ShowCursor();
			}
			else
			{
				SDL.HideCursor();
			}
		}
	}

	/// <inheritdoc/>
	public StandardCursor StandardCursor
	{
		get;
		set
		{
			field = value;
			SDLCursorPtr cursor = window.SystemCursor(SdlKeyMap.ToSdl(value));
			if (!cursor.IsNull)
			{
				SDL.SetCursor(cursor);
			}
		}
	}

	/// <inheritdoc/>
	public bool IsSupported(StandardCursor standardCursor) => Enum.IsDefined(standardCursor);
}
