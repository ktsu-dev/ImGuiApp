// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.Markdown;

using System;

/// <summary>
/// Decides which image sources reach <see cref="MarkdownConfig.ImageResolver"/>. Only local sources do:
/// a remote (<c>http</c> or <c>https</c>) image always renders as a placeholder, so a resolver written
/// for local files is never handed a URL.
/// </summary>
internal static class ImagePolicy
{
	private static readonly string[] RemoteSchemes = ["http://", "https://"];

	/// <summary>Returns whether <paramref name="src"/> is a remote URL that never goes to the resolver.</summary>
	/// <param name="src">The image source as written in the document.</param>
	/// <returns><see langword="true"/> for an <c>http</c> or <c>https</c> URL, in any letter case.</returns>
	public static bool IsRemote(string src)
	{
		if (string.IsNullOrEmpty(src))
		{
			return false;
		}

		string trimmed = src.TrimStart();
		foreach (string scheme in RemoteSchemes)
		{
			if (trimmed.StartsWith(scheme, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}

		return false;
	}

	/// <summary>
	/// Resolves a local image through the configured resolver. Returns <see langword="null"/>, so the
	/// placeholder is drawn, for a remote source, without calling the resolver.
	/// </summary>
	/// <param name="src">The image source as written in the document.</param>
	/// <param name="config">The render configuration that holds the resolver.</param>
	/// <returns>The resolved texture and size, or <see langword="null"/> for a placeholder.</returns>
	public static MarkdownImageResult? Resolve(string src, MarkdownConfig config) =>
		IsRemote(src) ? null : config.ImageResolver?.Invoke(src);
}
