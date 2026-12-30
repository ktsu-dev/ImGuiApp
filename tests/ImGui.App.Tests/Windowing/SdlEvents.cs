// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Tests.Windowing;

using System.Runtime.InteropServices;

using Hexa.NET.SDL3;

/// <summary>
/// Builds the SDL events a window's queue would hold, so the window and its input can be driven
/// without a display.
/// </summary>
internal static unsafe class SdlEvents
{
	internal static SDLEvent Of(SDLEventType type)
	{
		SDLEvent sdlEvent = default;
		sdlEvent.Type = (uint)type;
		return sdlEvent;
	}

	internal static SDLEvent Key(SDLEventType type, int keycode, SDLScancode scancode, bool repeat = false)
	{
		SDLEvent sdlEvent = Of(type);
		sdlEvent.Key.Key = keycode;
		sdlEvent.Key.Scancode = scancode;
		sdlEvent.Key.Repeat = repeat ? (byte)1 : (byte)0;
		return sdlEvent;
	}

	internal static SDLEvent Window(SDLEventType type, int data1, int data2)
	{
		SDLEvent sdlEvent = Of(type);
		sdlEvent.Window.Data1 = data1;
		sdlEvent.Window.Data2 = data2;
		return sdlEvent;
	}

	internal static SDLEvent Motion(float x, float y)
	{
		SDLEvent sdlEvent = Of(SDLEventType.MouseMotion);
		sdlEvent.Motion.X = x;
		sdlEvent.Motion.Y = y;
		return sdlEvent;
	}

	internal static SDLEvent Button(SDLEventType type, byte button)
	{
		SDLEvent sdlEvent = Of(type);
		sdlEvent.Button.Button = button;
		return sdlEvent;
	}

	internal static SDLEvent Wheel(float x, float y, SDLMouseWheelDirection direction)
	{
		SDLEvent sdlEvent = Of(SDLEventType.MouseWheel);
		sdlEvent.Wheel.X = x;
		sdlEvent.Wheel.Y = y;
		sdlEvent.Wheel.Direction = direction;
		return sdlEvent;
	}

	/// <summary>
	/// Runs <paramref name="use"/> with an event that carries <paramref name="text"/> as UTF-8, the
	/// way SDL hands text and dropped paths over, and frees the text afterwards.
	/// </summary>
	internal static void WithUtf8(string? text, Action<nint> use)
	{
		nint utf8 = text is null ? 0 : Marshal.StringToCoTaskMemUTF8(text);
		try
		{
			use(utf8);
		}
		finally
		{
			Marshal.FreeCoTaskMem(utf8);
		}
	}

	internal static SDLEvent Text(nint utf8)
	{
		SDLEvent sdlEvent = Of(SDLEventType.TextInput);
		sdlEvent.Text.Text = (byte*)utf8;
		return sdlEvent;
	}

	internal static SDLEvent DropFile(nint utf8, float x = 0, float y = 0)
	{
		SDLEvent sdlEvent = Of(SDLEventType.DropFile);
		sdlEvent.Drop.Data = (byte*)utf8;
		sdlEvent.Drop.X = x;
		sdlEvent.Drop.Y = y;
		return sdlEvent;
	}
}
