// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.ImGuiController;

using Hexa.NET.OpenGL;
using ktsu.ImGui.App.Windowing;

/// <summary>
/// Implementation of <see cref="IOpenGLFactory"/> that creates OpenGL contexts from a window.
/// </summary>
/// <param name="window">The window to create OpenGL contexts from.</param>
/// <exception cref="ArgumentNullException">Thrown when window is null.</exception>
internal class WindowOpenGLFactory(IWindow window) : IOpenGLFactory
{
	internal readonly IWindow _window = Ensure.NotNull(window);

	/// <inheritdoc/>
	/// <exception cref="InvalidOperationException">Thrown when the window was created without an OpenGL context.</exception>
	[System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope", Justification = "The GL instance takes ownership of the adapter and disposes it along with itself.")]
	public GL CreateGL() =>
		new(new WindowGLContext(_window.GLContext ?? throw new InvalidOperationException("The window has no OpenGL context.")));
}
