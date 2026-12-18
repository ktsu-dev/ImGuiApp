// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App.Tests;

using HexaGen.Runtime;

using ktsu.ImGui.App.ImGuiController;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using Moq;

/// <summary>
/// Covers the context ImGuiApp hands to Hexa.NET.OpenGL: it acts on the window's own context and
/// leaves that context to the window.
/// </summary>
[TestClass]
public sealed class WindowGLContextTests
{
	private readonly Mock<IGLContext> windowContext = new();

	private WindowGLContext CreateContext() => new(windowContext.Object);

	[TestMethod]
	public void ItReportsTheWindowContextsHandleAndState()
	{
		windowContext.Setup(c => c.Handle).Returns(42);
		windowContext.Setup(c => c.IsCurrent).Returns(true);
		using WindowGLContext context = CreateContext();

		Assert.AreEqual(42, context.Handle);
		Assert.IsTrue(context.IsCurrent);
	}

	[TestMethod]
	public void FunctionLookups_GoToTheWindowContext()
	{
		nint found = 7;
		windowContext.Setup(c => c.GetProcAddress("glClear")).Returns(5);
		windowContext.Setup(c => c.TryGetProcAddress("glFlush", out found)).Returns(true);
		windowContext.Setup(c => c.IsExtensionSupported("GL_ATI_meminfo")).Returns(true);
		using WindowGLContext context = CreateContext();

		Assert.AreEqual(5, context.GetProcAddress("glClear"));
		Assert.IsTrue(context.TryGetProcAddress("glFlush", out nint address));
		Assert.AreEqual(7, address);
		Assert.IsTrue(context.IsExtensionSupported("GL_ATI_meminfo"));
	}

	[TestMethod]
	public void MakingCurrentAndSwapping_ActOnTheWindowContext()
	{
		using WindowGLContext context = CreateContext();

		context.MakeCurrent();
		context.SwapInterval(1);
		context.SwapBuffers();

		windowContext.Verify(c => c.MakeCurrent(), Times.Once);
		windowContext.Verify(c => c.SwapInterval(1), Times.Once);
		windowContext.Verify(c => c.SwapBuffers(), Times.Once);
	}

	[TestMethod]
	public void DisposingIt_LeavesTheWindowContextAlone()
	{
		WindowGLContext context = CreateContext();

		context.Dispose();

		windowContext.Verify(c => c.Dispose(), Times.Never, "The window destroys its own context when it closes.");
	}
}
