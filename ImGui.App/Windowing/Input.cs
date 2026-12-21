// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Windowing;

using System.Collections.Generic;
using System.Numerics;

/// <summary>
/// The keyboards and mice of a window.
/// </summary>
internal interface IInputContext : IDisposable
{
	/// <summary>Gets the keyboards. A window has one.</summary>
	public IReadOnlyList<IKeyboard> Keyboards { get; }

	/// <summary>Gets the mice. A window has one.</summary>
	public IReadOnlyList<IMouse> Mice { get; }
}

/// <summary>
/// A keyboard: keys going down and up, and the text they type.
/// </summary>
internal interface IKeyboard
{
	/// <summary>Raised when a key goes down, with the key and its scancode.</summary>
	public event Action<IKeyboard, Key, int>? KeyDown;

	/// <summary>Raised when a key comes up, with the key and its scancode.</summary>
	public event Action<IKeyboard, Key, int>? KeyUp;

	/// <summary>Raised for each character of text typed.</summary>
	public event Action<IKeyboard, char>? KeyChar;
}

/// <summary>
/// A mouse: its pointer, its buttons and its wheel.
/// </summary>
internal interface IMouse
{
	/// <summary>Gets the pointer's position in window units.</summary>
	public Vector2 Position { get; }

	/// <summary>Gets the cursor the pointer shows.</summary>
	public ICursor Cursor { get; }

	/// <summary>Raised when a button goes down.</summary>
	public event Action<IMouse, MouseButton>? MouseDown;

	/// <summary>Raised when a button comes up.</summary>
	public event Action<IMouse, MouseButton>? MouseUp;

	/// <summary>Raised when the pointer moves, with its new position in window units.</summary>
	public event Action<IMouse, Vector2>? MouseMove;

	/// <summary>Raised when the wheel turns.</summary>
	public event Action<IMouse, ScrollWheel>? Scroll;

	/// <summary>Raised when the pointer leaves the window.</summary>
	public event Action<IMouse>? MouseLeave;
}

/// <summary>
/// The pointer's shape and whether it shows.
/// </summary>
internal interface ICursor
{
	/// <summary>Gets or sets whether the pointer shows, hides, or is captured by the window.</summary>
	public CursorMode CursorMode { get; set; }

	/// <summary>Gets or sets the system cursor the pointer shows.</summary>
	public StandardCursor StandardCursor { get; set; }

	/// <summary>Whether the platform has a cursor for this shape.</summary>
	/// <param name="standardCursor">The shape.</param>
	/// <returns><see langword="true"/> when it can be shown.</returns>
	public bool IsSupported(StandardCursor standardCursor);
}

/// <summary>How the wheel turned, in ImGui's <c>AddMouseWheelEvent</c> convention, which it is passed to unchanged.</summary>
/// <param name="X">Horizontal steps: positive scrolls the content left, negative right. This is the opposite sign to SDL's wheel <c>x</c>.</param>
/// <param name="Y">Vertical steps: positive scrolls up, negative down, with the OS natural-scrolling setting already applied.</param>
internal readonly record struct ScrollWheel(float X, float Y);

/// <summary>Whether the pointer shows, and whether the window has captured it.</summary>
internal enum CursorMode
{
	/// <summary>The pointer shows and moves freely.</summary>
	Normal,

	/// <summary>The pointer is hidden over the window.</summary>
	Hidden,

	/// <summary>The pointer is hidden and held in the window, reporting relative motion.</summary>
	Disabled,

	/// <summary>As <see cref="Disabled"/>, with unaccelerated motion where the platform has it.</summary>
	Raw,
}

/// <summary>The system cursor shapes.</summary>
internal enum StandardCursor
{
	/// <summary>The platform's default pointer.</summary>
	Default,

	/// <summary>An arrow.</summary>
	Arrow,

	/// <summary>A text cursor.</summary>
	IBeam,

	/// <summary>A crosshair.</summary>
	Crosshair,

	/// <summary>A pointing hand.</summary>
	Hand,

	/// <summary>A left-right resize arrow.</summary>
	HResize,

	/// <summary>An up-down resize arrow.</summary>
	VResize,

	/// <summary>A top-left to bottom-right resize arrow.</summary>
	NwseResize,

	/// <summary>A top-right to bottom-left resize arrow.</summary>
	NeswResize,

	/// <summary>A four-way move arrow.</summary>
	ResizeAll,

	/// <summary>A no-entry sign.</summary>
	NotAllowed,

	/// <summary>A busy cursor.</summary>
	Wait,

	/// <summary>An arrow with a busy sign.</summary>
	WaitArrow,
}

/// <summary>The mouse buttons.</summary>
internal enum MouseButton
{
	/// <summary>A button with no known meaning.</summary>
	Unknown = -1,

	/// <summary>The primary button.</summary>
	Left = 0,

	/// <summary>The secondary button.</summary>
	Right = 1,

	/// <summary>The wheel button.</summary>
	Middle = 2,

	/// <summary>The first side button.</summary>
	Button4 = 3,

	/// <summary>The second side button.</summary>
	Button5 = 4,
}
