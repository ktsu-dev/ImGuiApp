// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.Markdown.Tests;

using ktsu.ImGui.Markdown;

using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public sealed class MarkdownParserTests
{
	[TestMethod]
	public void Parse_ArbitraryText_DoesNotThrow()
	{
		Markdig.Syntax.MarkdownDocument doc = MarkdownParser.Parse("*unbalanced [text](");
		Assert.IsNotNull(doc);
	}

	[TestMethod]
	public void Parse_PipeTable_IsRecognized()
	{
		string md = "| a | b |\n|---|---|\n| 1 | 2 |\n";
		Markdig.Syntax.MarkdownDocument doc = MarkdownParser.Parse(md);
		int tables = 0;
		foreach (Markdig.Syntax.Block block in doc)
		{
			if (block is Markdig.Extensions.Tables.Table)
			{
				tables++;
			}
		}

		Assert.AreEqual(1, tables);
	}

	[TestMethod]
	public void GetOrParse_SameSource_ReturnsCachedInstance()
	{
		string md = "# Cached";
		Markdig.Syntax.MarkdownDocument first = MarkdownParser.GetOrParse(md);
		Markdig.Syntax.MarkdownDocument second = MarkdownParser.GetOrParse(md);
		Assert.AreSame(first, second);
	}

	[TestMethod]
	public void GetOrParse_ChangedSource_ReturnsNewInstance()
	{
		Markdig.Syntax.MarkdownDocument first = MarkdownParser.GetOrParse("# One");
		Markdig.Syntax.MarkdownDocument second = MarkdownParser.GetOrParse("# Two");
		Assert.AreNotSame(first, second);
	}

	[TestMethod]
	public void GetOrParse_PastTheCap_EvictsTheOldestAndKeepsTheNewest()
	{
		// Unique sources, so entries other tests cached cannot answer for these.
		string prefix = $"# Evict {System.Guid.NewGuid():N} ";
		Markdig.Syntax.MarkdownDocument oldest = MarkdownParser.GetOrParse(prefix + "0");
		Markdig.Syntax.MarkdownDocument newest = oldest;
		for (int i = 1; i <= MarkdownParser.MaxCacheEntries; i++)
		{
			newest = MarkdownParser.GetOrParse(prefix + i);
			Assert.IsLessThanOrEqualTo(MarkdownParser.MaxCacheEntries, MarkdownParser.CachedCount);
		}

		Assert.AreSame(newest, MarkdownParser.GetOrParse(prefix + MarkdownParser.MaxCacheEntries), "the newest parse should still be cached");
		Assert.AreNotSame(oldest, MarkdownParser.GetOrParse(prefix + "0"), "the oldest parse should have been evicted");
	}

	[TestMethod]
	public void Document_ExposesSource()
	{
		MarkdownDocument document = new("# Title");
		Assert.AreEqual("# Title", document.Source);
	}
}