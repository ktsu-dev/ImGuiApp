// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Tests;

using ktsu.ImGui.App.ImGuiController;
using Hexa.NET.OpenGL;

/// <summary>
/// A test implementation of IOpenGLProvider that returns a mock GL instance.
/// </summary>
internal sealed class TestOpenGLProvider(IGL mockGL) : IOpenGLProvider
{
	private readonly IGL _mockGL = mockGL ?? throw new ArgumentNullException(nameof(mockGL));
	private bool _disposed;

	public IGL GetGL()
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		return _mockGL;
	}

	public void Dispose()
	{
		if (!_disposed)
		{
			_mockGL.Dispose();
			_disposed = true;
		}
	}

	GL IOpenGLProvider.GetGL() => throw new NotImplementedException();
}
