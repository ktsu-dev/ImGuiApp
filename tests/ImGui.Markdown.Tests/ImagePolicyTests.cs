// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.Markdown.Tests;

using System.Collections.Generic;
using System.Numerics;

using ktsu.ImGui.Markdown;

using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public sealed class ImagePolicyTests
{
	[TestMethod]
	public void IsRemote_HttpAndHttps_InAnyCase_AreTrue()
	{
		Assert.IsTrue(ImagePolicy.IsRemote("http://example.com/a.png"));
		Assert.IsTrue(ImagePolicy.IsRemote("https://example.com/a.png"));
		Assert.IsTrue(ImagePolicy.IsRemote("HTTPS://EXAMPLE.COM/A.PNG"));
		Assert.IsTrue(ImagePolicy.IsRemote("Http://example.com/a.png"));
	}

	[TestMethod]
	public void IsRemote_LocalSources_AreFalse()
	{
		Assert.IsFalse(ImagePolicy.IsRemote("logo.png"));
		Assert.IsFalse(ImagePolicy.IsRemote("images/logo.png"));
		Assert.IsFalse(ImagePolicy.IsRemote("./https/logo.png"));
		Assert.IsFalse(ImagePolicy.IsRemote("httpsfile.png"));
		Assert.IsFalse(ImagePolicy.IsRemote(""));
		Assert.IsFalse(ImagePolicy.IsRemote(null!));
	}

	[TestMethod]
	public void Resolve_RemoteSource_NeverCallsTheResolver()
	{
		// #795: every image src went to the resolver, so one written for local files was handed URLs.
		List<string> seen = [];
		MarkdownConfig config = new()
		{
			ImageResolver = src =>
			{
				seen.Add(src);
				return new MarkdownImageResult(1, new Vector2(16));
			},
		};

		Assert.IsNull(ImagePolicy.Resolve("https://example.com/a.png", config));
		Assert.IsNull(ImagePolicy.Resolve("HTTP://example.com/a.png", config));
		Assert.IsEmpty(seen);
	}

	[TestMethod]
	public void Resolve_LocalSource_UsesTheResolver()
	{
		MarkdownConfig config = new()
		{
			ImageResolver = src => src == "logo.png" ? new MarkdownImageResult(7, new Vector2(32)) : null,
		};

		if (ImagePolicy.Resolve("logo.png", config) is not MarkdownImageResult resolved)
		{
			Assert.Fail("A local source should resolve");
			return;
		}

		Assert.AreEqual(new Vector2(32), resolved.Size);
		Assert.IsNull(ImagePolicy.Resolve("missing.png", config));
		Assert.IsNull(ImagePolicy.Resolve("logo.png", new MarkdownConfig()));
	}
}
