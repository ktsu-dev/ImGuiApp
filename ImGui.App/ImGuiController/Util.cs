// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.ImGuiController;

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Diagnostics.Contracts;
using System.Runtime.InteropServices;

using Hexa.NET.OpenGL;

internal static class Util
{
	[Pure]
	public static float Clamp(float value, float min, float max)
	{
		if (value < min)
		{
			return min;
		}

		return value > max ? max : value;
	}

	[Conditional("DEBUG")]
	[ExcludeFromCodeCoverage(Justification = "Reads a live OpenGL context's error flag, which unit tests do not have.")]
	public static void CheckGlError(this GL gl, string title)
	{
		GLErrorCode error = (GLErrorCode)gl.GetError();
		if (error != GLErrorCode.NoError)
		{
			Debug.Print($"{title}: {error}");
		}
	}

	/// <summary>
	/// Reads one of the driver's description strings, such as the vendor or renderer name.
	/// </summary>
	/// <param name="gl">The OpenGL bindings.</param>
	/// <param name="name">The string to read.</param>
	/// <returns>The string, or null when the driver returns none.</returns>
	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "The driver owns the string, which is copied before the pointer goes out of scope.")]
	[ExcludeFromCodeCoverage(Justification = "Reads a live OpenGL driver's strings, which unit tests do not have.")]
	public static unsafe string? GetStringS(this GL gl, GLStringName name) =>
		Marshal.PtrToStringUTF8((nint)gl.GetString(name));

	/// <summary>
	/// Checks whether the current context supports an OpenGL extension.
	/// </summary>
	/// <param name="gl">The OpenGL bindings.</param>
	/// <param name="extension">The extension's name, such as GL_ATI_meminfo.</param>
	/// <returns>True when the context lists the extension.</returns>
	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "The driver owns each string, which is copied before the pointer goes out of scope.")]
	[ExcludeFromCodeCoverage(Justification = "Reads a live OpenGL driver's extension list, which unit tests do not have.")]
	public static unsafe bool IsExtensionPresent(this GL gl, string extension)
	{
		gl.GetIntegerv(GLGetPName.NumExtensions, out int count);
		for (uint i = 0; i < count; i++)
		{
			if (string.Equals(Marshal.PtrToStringUTF8((nint)gl.GetStringi(GLStringName.Extensions, i)), extension, StringComparison.Ordinal))
			{
				return true;
			}
		}

		return false;
	}
}
