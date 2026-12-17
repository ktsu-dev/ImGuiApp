// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.ImGui.App;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Hexa.NET.ImGui;
#if !IOS
using Silk.NET.OpenGL;
#endif

/// <summary>
/// Provides memory guards and limits for font loading to prevent excessive texture memory allocation
/// on small GPUs or high-resolution displays.
///
/// <para><strong>Scope:</strong></para>
/// <para>This guard once decided how many font sizes to bake into a single fixed atlas. It no longer
/// does: the renderer advertises <c>ImGuiBackendFlags.RendererHasTextures</c>, so each font is
/// registered once and ImGui rasterizes it at whatever size is drawn, growing and repacking the
/// atlas itself. What the estimate still informs is what is requested eagerly -- emoji and the
/// extended Unicode ranges. The size and dimension figures below describe a budget for that
/// up-front request, not a ceiling on what can be drawn.</para>
///
/// <para><strong>Intel &amp; AMD Integrated GPU Support:</strong></para>
/// <para>Special handling for integrated graphics which are the primary targets for memory constraints:</para>
/// <list type="bullet">
/// <item><strong>Intel Graphics:</strong> HD Graphics, UHD Graphics, Iris, Xe Graphics - Often don't expose memory query extensions</item>
/// <item><strong>AMD APUs:</strong> Vega, RDNA integrated graphics - Share system RAM with limited bandwidth</item>
/// <item><strong>Automatic Detection:</strong> Uses renderer string analysis when OpenGL memory extensions aren't available</item>
/// <item><strong>Conservative Limits:</strong> 16-96MB font atlas limits for integrated GPUs vs 64-128MB for discrete</item>
/// <item><strong>Generation-Aware:</strong> Newer integrated GPUs (Xe, RDNA2+) get higher limits than older ones</item>
/// </list>
///
/// <para><strong>Why This Matters:</strong></para>
/// <para>Integrated GPUs share system RAM and have limited memory bandwidth. A 4K display with full Unicode
/// font support can easily create 200MB+ font atlases, which can cause:</para>
/// <list type="bullet">
/// <item>Application crashes due to GPU memory exhaustion</item>
/// <item>Severe performance degradation from memory pressure</item>
/// <item>System-wide slowdowns as integrated GPU competes with CPU for RAM bandwidth</item>
/// </list>
/// </summary>
public static class FontMemoryGuard
{
	/// <summary>
	/// Default maximum font atlas texture size in bytes (64MB).
	/// This is conservative for integrated GPUs and high-DPI displays.
	/// </summary>
	public const long DefaultMaxAtlasMemoryBytes = 64 * 1024 * 1024; // 64MB

	/// <summary>
	/// Minimum font atlas texture size in bytes (8MB).
	/// Below this threshold, basic functionality may be compromised.
	/// </summary>
	public const long MinAtlasMemoryBytes = 8 * 1024 * 1024; // 8MB

	/// <summary>
	/// Default font atlas texture dimension (4096x4096).
	/// Most GPUs support at least this size.
	/// </summary>
	public const int DefaultAtlasTextureDimension = 4096;

	/// <summary>
	/// Maximum font atlas texture dimension for high-end GPUs (8192x8192).
	/// Modern discrete GPUs typically support this size.
	/// </summary>
	public const int MaxAtlasTextureDimension = 8192;

	/// <summary>
	/// Minimum font atlas texture dimension for low-end/integrated GPUs (2048x2048).
	/// Used as a fallback for very constrained environments.
	/// </summary>
	public const int MinAtlasTextureDimension = 2048;

	/// <summary>
	/// Estimated bytes per glyph for memory calculations.
	/// This is a rough estimate based on typical font rasterization.
	/// </summary>
	public const int EstimatedBytesPerGlyph = 128;

	/// <summary>
	/// Calculates the maximum number of glyphs that can be reliably packed into a font atlas
	/// based on the atlas texture dimensions.
	/// </summary>
	/// <param name="atlasDimension">The width/height of the square atlas texture (e.g., 4096, 8192).</param>
	/// <param name="averageFontSize">Average font size in pixels (default 16).</param>
	/// <returns>Estimated maximum glyph count.</returns>
	/// <remarks>
	/// Calculation based on:
	/// - Atlas area: atlasDimension * atlasDimension
	/// - Average glyph size: ~(fontSize * 1.5) squared
	/// - Packing efficiency: ~75% (texture packer overhead)
	/// Note: ImGui uses a SINGLE atlas by default and does not automatically create multiple atlases.
	/// </remarks>
	public static int CalculateMaxGlyphCount(int atlasDimension, int averageFontSize = 16)
	{
		// Calculate atlas area
		long atlasArea = (long)atlasDimension * atlasDimension;

		// Estimate average glyph area (glyphs are typically 1.5x font size with padding)
		int glyphDimension = (int)(averageFontSize * 1.5f);
		long glyphArea = (long)glyphDimension * glyphDimension;

		// Account for packing efficiency (~75% utilization)
		const float packingEfficiency = 0.75f;

		// Calculate max glyphs
		long maxGlyphs = (long)(atlasArea * packingEfficiency / glyphArea);

		// Cap at reasonable maximum and ensure it fits in int
		return (int)Math.Min(maxGlyphs, 100000);
	}

	/// <summary>
	/// Calculates the total pixel area required for all glyphs across multiple font sizes.
	/// This provides a more accurate estimate than using average font size because
	/// larger font sizes consume disproportionately more atlas space.
	/// </summary>
	/// <param name="fontSizes">Array of font sizes to load.</param>
	/// <param name="glyphsPerSize">Number of glyphs loaded per font size.</param>
	/// <param name="scaleFactor">DPI scale factor (glyphs are rendered larger at higher DPI).</param>
	/// <returns>Total pixel area required for all glyphs.</returns>
	public static long CalculateTotalGlyphPixelArea(int[] fontSizes, int glyphsPerSize, float scaleFactor = 1.0f)
	{
		Ensure.NotNull(fontSizes);

		long totalPixelArea = 0;

		foreach (int fontSize in fontSizes)
		{
			// Glyphs are typically 1.5x font size with padding, scaled by DPI
			float scaledFontSize = fontSize * scaleFactor;
			int glyphDimension = (int)(scaledFontSize * 1.5f);
			long glyphArea = (long)glyphDimension * glyphDimension;

			totalPixelArea += glyphsPerSize * glyphArea;
		}

		return totalPixelArea;
	}

	/// <summary>
	/// Checks if the requested glyph configuration will fit in the atlas.
	/// </summary>
	/// <param name="fontSizes">Array of font sizes to load.</param>
	/// <param name="glyphsPerSize">Number of glyphs loaded per font size.</param>
	/// <param name="atlasDimension">The atlas texture dimension.</param>
	/// <param name="scaleFactor">DPI scale factor.</param>
	/// <returns>True if the glyphs will fit, false otherwise.</returns>
	public static bool WillGlyphsFitInAtlas(int[] fontSizes, int glyphsPerSize, int atlasDimension, float scaleFactor = 1.0f)
	{
		long requiredArea = CalculateTotalGlyphPixelArea(fontSizes, glyphsPerSize, scaleFactor);
		long atlasArea = (long)atlasDimension * atlasDimension;

		// Account for packing efficiency (~75% utilization)
		const float packingEfficiency = 0.75f;
		long usableArea = (long)(atlasArea * packingEfficiency);

		return requiredArea <= usableArea;
	}

	/// <summary>
	/// Calculates the percentage of atlas space that will be used.
	/// </summary>
	/// <param name="fontSizes">Array of font sizes to load.</param>
	/// <param name="glyphsPerSize">Number of glyphs loaded per font size.</param>
	/// <param name="atlasDimension">The atlas texture dimension.</param>
	/// <param name="scaleFactor">DPI scale factor.</param>
	/// <returns>Percentage of usable atlas space required (can exceed 100%).</returns>
	public static float CalculateAtlasUsagePercentage(int[] fontSizes, int glyphsPerSize, int atlasDimension, float scaleFactor = 1.0f)
	{
		long requiredArea = CalculateTotalGlyphPixelArea(fontSizes, glyphsPerSize, scaleFactor);
		long atlasArea = (long)atlasDimension * atlasDimension;

		// Account for packing efficiency (~75% utilization)
		const float packingEfficiency = 0.75f;
		long usableArea = (long)(atlasArea * packingEfficiency);

		return (float)requiredArea / usableArea * 100f;
	}

	/// <summary>
	/// Stores the reduced Unicode glyph ranges to prevent memory deallocation.
	/// </summary>
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Field is mutated lazily during initialization in GetReducedUnicodeRanges and cannot be readonly.")]
	internal static ImVector<uint> reducedUnicodeRanges;

	/// <summary>
	/// Tracks whether the reduced Unicode ranges have been initialized.
	/// </summary>
	[SuppressMessage("Major Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Field is mutated lazily during initialization in GetReducedUnicodeRanges and cannot be readonly.")]
	internal static bool reducedUnicodeRangesInitialized;

	/// <summary>
	/// Configuration for font memory limits.
	/// </summary>
	public class FontMemoryConfig
	{
		/// <summary>
		/// Maximum memory to allocate for font atlas textures in bytes.
		/// </summary>
		public long MaxAtlasMemoryBytes { get; set; } = DefaultMaxAtlasMemoryBytes;

		/// <summary>
		/// Whether to enable automatic GPU memory detection.
		/// </summary>
		public bool EnableGpuMemoryDetection { get; set; } = true;

		/// <summary>
		/// Maximum percentage of available GPU memory to use for font textures.
		/// Note: Integrated GPUs automatically use lower percentages (3-5%) regardless of this setting.
		/// </summary>
		public float MaxGpuMemoryPercentage { get; set; } = 0.1f; // 10% for discrete GPUs

		/// <summary>
		/// Recommended atlas texture dimension based on GPU capabilities.
		/// Will be set automatically during GPU detection.
		/// </summary>
		public int RecommendedAtlasSize { get; set; } = DefaultAtlasTextureDimension;

		/// <summary>
		/// Whether to enable special handling for Intel integrated GPUs.
		/// Intel GPUs often don't expose memory query extensions, so we use heuristics.
		/// </summary>
		public bool EnableIntelGpuHeuristics { get; set; } = true;

		/// <summary>
		/// Whether to enable special handling for AMD integrated GPUs (APUs).
		/// </summary>
		public bool EnableAmdApuHeuristics { get; set; } = true;

		/// <summary>
		/// Whether to enable fallback strategies when memory limits are exceeded.
		/// </summary>
		public bool EnableFallbackStrategies { get; set; } = true;

		/// <summary>
		/// Minimum number of font sizes to load even under memory constraints.
		/// </summary>
		public int MinFontSizesToLoad { get; set; } = 3; // e.g., 12, 16, 20

		/// <summary>
		/// Whether to disable emoji fonts under memory constraints.
		/// </summary>
		public bool DisableEmojisOnLowMemory { get; set; } = true;

		/// <summary>
		/// Whether to reduce Unicode glyph ranges under memory constraints.
		/// </summary>
		public bool ReduceUnicodeRangesOnLowMemory { get; set; } = true;
	}

	/// <summary>
	/// Result of font memory estimation.
	/// </summary>
	public struct FontMemoryEstimate : IEquatable<FontMemoryEstimate>
	{
		/// <summary>
		/// Estimated memory usage in bytes.
		/// </summary>
		public long EstimatedBytes { get; set; }

		/// <summary>
		/// Number of glyphs estimated.
		/// </summary>
		public int EstimatedGlyphCount { get; set; }

		/// <summary>
		/// Whether the estimate exceeds memory limits.
		/// </summary>
		public bool ExceedsLimits { get; set; }

		/// <summary>
		/// Recommended maximum number of font sizes to load.
		/// </summary>
		public int RecommendedMaxSizes { get; set; }

		/// <summary>
		/// Whether emoji fonts should be disabled.
		/// </summary>
		public bool ShouldDisableEmojis { get; set; }

		/// <summary>
		/// Whether Unicode ranges should be reduced.
		/// </summary>
		public bool ShouldReduceUnicodeRanges { get; set; }

		/// <summary>
		/// Determines whether the specified object is equal to the current object.
		/// </summary>
		/// <param name="obj">The object to compare with the current object.</param>
		/// <returns>true if the specified object is equal to the current object; otherwise, false.</returns>
		public override readonly bool Equals(object? obj) => obj is FontMemoryEstimate estimate && Equals(estimate);

		/// <summary>
		/// Indicates whether the current object is equal to another object of the same type.
		/// </summary>
		/// <param name="other">An object to compare with this object.</param>
		/// <returns>true if the current object is equal to the other parameter; otherwise, false.</returns>
		public readonly bool Equals(FontMemoryEstimate other) =>
			EstimatedBytes == other.EstimatedBytes &&
			EstimatedGlyphCount == other.EstimatedGlyphCount &&
			ExceedsLimits == other.ExceedsLimits &&
			RecommendedMaxSizes == other.RecommendedMaxSizes &&
			ShouldDisableEmojis == other.ShouldDisableEmojis &&
			ShouldReduceUnicodeRanges == other.ShouldReduceUnicodeRanges;

		/// <summary>
		/// Serves as the default hash function.
		/// </summary>
		/// <returns>A hash code for the current object.</returns>
		public override readonly int GetHashCode() => HashCode.Combine(EstimatedBytes, EstimatedGlyphCount, ExceedsLimits, RecommendedMaxSizes, ShouldDisableEmojis, ShouldReduceUnicodeRanges);

		/// <summary>
		/// Determines whether two specified instances of FontMemoryEstimate are equal.
		/// </summary>
		/// <param name="left">The first FontMemoryEstimate to compare.</param>
		/// <param name="right">The second FontMemoryEstimate to compare.</param>
		/// <returns>true if the two FontMemoryEstimate instances are equal; otherwise, false.</returns>
		public static bool operator ==(FontMemoryEstimate left, FontMemoryEstimate right) => left.Equals(right);

		/// <summary>
		/// Determines whether two specified instances of FontMemoryEstimate are not equal.
		/// </summary>
		/// <param name="left">The first FontMemoryEstimate to compare.</param>
		/// <param name="right">The second FontMemoryEstimate to compare.</param>
		/// <returns>true if the two FontMemoryEstimate instances are not equal; otherwise, false.</returns>
		public static bool operator !=(FontMemoryEstimate left, FontMemoryEstimate right) => !(left == right);
	}

	/// <summary>
	/// Fallback strategy for font loading under memory constraints.
	/// </summary>
	public enum FallbackStrategy
	{
		/// <summary>
		/// No fallback needed.
		/// </summary>
		None,

		/// <summary>
		/// Reduce number of font sizes.
		/// </summary>
		ReduceFontSizes,

		/// <summary>
		/// Disable emoji fonts.
		/// </summary>
		DisableEmojis,

		/// <summary>
		/// Reduce Unicode glyph ranges.
		/// </summary>
		ReduceUnicodeRanges,

		/// <summary>
		/// Aggressive fallback: minimal fonts only.
		/// </summary>
		MinimalFonts
	}

	/// <summary>
	/// Gets the current font memory configuration.
	/// </summary>
	public static FontMemoryConfig CurrentConfig { get; set; } = new();

	/// <summary>
	/// Estimates the memory usage for font loading based on the provided parameters.
	/// </summary>
	/// <param name="fontCount">Number of font files to load. Must be greater than zero.</param>
	/// <param name="fontSizes">Array of font sizes to load. Cannot be null or empty.</param>
	/// <param name="includeEmojis">Whether emoji fonts will be included.</param>
	/// <param name="includeExtendedUnicode">Whether extended Unicode ranges will be included.</param>
	/// <param name="scaleFactor">Current DPI scale factor. Typically between 1.0 and 4.0.</param>
	/// <returns>Font memory estimate.</returns>
	/// <exception cref="ArgumentNullException">Thrown when fontSizes is null.</exception>
	/// <exception cref="ArgumentOutOfRangeException">Thrown when fontCount is less than or equal to zero.</exception>
	public static FontMemoryEstimate EstimateMemoryUsage(
		int fontCount,
		int[] fontSizes,
		bool includeEmojis,
		bool includeExtendedUnicode,
		float scaleFactor)
	{
		Ensure.NotNull(fontSizes);

		if (fontCount <= 0)
		{
			throw new ArgumentOutOfRangeException(nameof(fontCount), fontCount, "Font count must be greater than zero.");
		}

		// Estimate glyph count based on configuration
		int baseGlyphCount = 128; // ASCII
		if (includeExtendedUnicode)
		{
			baseGlyphCount += ExtendedUnicodeGlyphCount;
		}
		if (includeEmojis)
		{
			baseGlyphCount += EmojiGlyphCount;
		}

		// Calculate total glyph count across all fonts and sizes
		int glyphsPerSize = fontCount * baseGlyphCount;
		int totalGlyphCount = glyphsPerSize * fontSizes.Length;

		// Calculate actual pixel area required using per-size calculation
		// This is more accurate than average-based estimation because larger fonts
		// consume disproportionately more atlas space (quadratic with size)
		long totalPixelArea = CalculateTotalGlyphPixelArea(fontSizes, glyphsPerSize, scaleFactor);

		// Estimate memory bytes based on pixel area (RGBA = 4 bytes per pixel for the atlas texture)
		// Plus overhead for glyph metadata
		long estimatedBytes = (totalPixelArea * 4) + (totalGlyphCount * 64); // 64 bytes metadata per glyph

		// Check if glyphs will fit in the atlas using accurate per-size calculation
		bool exceedsAtlasCapacity = !WillGlyphsFitInAtlas(fontSizes, glyphsPerSize, CurrentConfig.RecommendedAtlasSize, scaleFactor);

		// Determine if limits are exceeded
		bool exceedsMemoryLimit = estimatedBytes > CurrentConfig.MaxAtlasMemoryBytes;
		bool exceedsLimits = exceedsMemoryLimit || exceedsAtlasCapacity;

		int recommendedMaxSizes = CalculateRecommendedMaxSizes(fontSizes, glyphsPerSize, scaleFactor);
		bool shouldDisableEmojis = exceedsLimits && CurrentConfig.DisableEmojisOnLowMemory && includeEmojis;
		bool shouldReduceUnicode = exceedsLimits && CurrentConfig.ReduceUnicodeRangesOnLowMemory && includeExtendedUnicode;

		return new FontMemoryEstimate
		{
			EstimatedBytes = estimatedBytes,
			EstimatedGlyphCount = totalGlyphCount,
			ExceedsLimits = exceedsLimits,
			RecommendedMaxSizes = recommendedMaxSizes,
			ShouldDisableEmojis = shouldDisableEmojis,
			ShouldReduceUnicodeRanges = shouldReduceUnicode
		};
	}

#if !IOS
	/// <summary>
	/// Attempts to detect available GPU memory and update configuration accordingly.
	/// Special handling for Intel and AMD integrated GPUs which are primary targets for memory constraints.
	/// </summary>
	/// <param name="gl">OpenGL context for querying GPU information.</param>
	/// <returns>True if GPU memory was successfully detected and configuration updated.</returns>
	internal static bool TryDetectAndConfigureGpuMemory(GL gl)
	{
		if (gl == null || !CurrentConfig.EnableGpuMemoryDetection)
		{
			return false;
		}

		try
		{
			// Get GPU vendor and renderer information
			string vendor = gl.GetStringS(GLEnum.Vendor) ?? "";
			string renderer = gl.GetStringS(GLEnum.Renderer) ?? "";
			bool isIntelGpu = vendor.Contains("Intel", StringComparison.OrdinalIgnoreCase);
			bool isAmdGpu = vendor.Contains("AMD", StringComparison.OrdinalIgnoreCase) || vendor.Contains("ATI", StringComparison.OrdinalIgnoreCase);
			bool isNvidiaGpu = vendor.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase);
			bool isIntegratedGpu = IsIntegratedGpu(renderer);

			DebugLogger.Log($"FontMemoryGuard: Detected GPU - Vendor: {vendor}, Renderer: {renderer}");
			DebugLogger.Log($"FontMemoryGuard: GPU Classification - Intel: {isIntelGpu}, AMD: {isAmdGpu}, NVIDIA: {isNvidiaGpu}, Integrated: {isIntegratedGpu}");

			// Try to get GPU memory information using OpenGL extensions
			long availableMemoryKB = TryQueryGpuMemory(gl, isNvidiaGpu, isAmdGpu);

			// Apply memory-based configuration if detected
			if (availableMemoryKB > 0)
			{
				long recommendedFontMemory = CalculateRecommendedMemoryFromDetection(availableMemoryKB, isIntegratedGpu);
				CurrentConfig.MaxAtlasMemoryBytes = recommendedFontMemory;

				ConfigureRecommendedAtlasSize(availableMemoryKB, isIntegratedGpu);

				DebugLogger.Log($"FontMemoryGuard: Set font memory limit to {recommendedFontMemory / (1024 * 1024)}MB based on GPU memory detection");
				return true;
			}

			// Fallback to heuristic-based configuration for Intel and undetected GPUs
			if (ApplyIntegratedGpuHeuristics(isIntelGpu, isAmdGpu, isIntegratedGpu, renderer))
			{
				return true;
			}
		}
		catch (InvalidOperationException ex)
		{
			DebugLogger.Log($"FontMemoryGuard: GPU memory detection failed with InvalidOperationException: {ex.Message}");
		}
		catch (ArgumentException ex)
		{
			DebugLogger.Log($"FontMemoryGuard: GPU memory detection failed with ArgumentException: {ex.Message}");
		}
		catch (System.ComponentModel.Win32Exception ex)
		{
			DebugLogger.Log($"FontMemoryGuard: GPU memory detection failed with Win32Exception: {ex.Message}");
		}

		return false;
	}

	/// <summary>
	/// Queries GPU memory using vendor-specific OpenGL extensions.
	/// </summary>
	/// <param name="gl">OpenGL context for querying GPU information.</param>
	/// <param name="isNvidiaGpu">Whether this is an NVIDIA GPU.</param>
	/// <param name="isAmdGpu">Whether this is an AMD GPU.</param>
	/// <returns>Available GPU memory in kilobytes, or 0 if it could not be detected.</returns>
	private static long TryQueryGpuMemory(GL gl, bool isNvidiaGpu, bool isAmdGpu)
	{
		// Try NVIDIA extension first (works on discrete NVIDIA GPUs)
		// Note: NVIDIA memory extensions typically aren't available as TryGetExtension in Silk.NET
		// We'll use direct OpenGL calls instead
		if (isNvidiaGpu && gl.IsExtensionPresent("GL_NVX_gpu_memory_info"))
		{
			gl.GetInteger((GLEnum)0x9048, out int totalMemKB); // GL_GPU_MEMORY_TOTAL_AVAILABLE_MEMORY_NVX
			gl.GetInteger((GLEnum)0x9049, out int currentMemKB); // GL_GPU_MEMORY_CURRENT_AVAILABLE_MEMORY_NVX
			DebugLogger.Log($"FontMemoryGuard: NVIDIA GPU memory: {totalMemKB}KB total, {currentMemKB}KB available");
			return currentMemKB;
		}

		// Try ATI extension (works on AMD discrete and some integrated GPUs)
		if (isAmdGpu && gl.IsExtensionPresent("GL_ATI_meminfo"))
		{
			Span<int> memInfo = stackalloc int[4];
			gl.GetInteger((GLEnum)0x87FC, memInfo); // GL_TEXTURE_FREE_MEMORY_ATI
			long availableMemoryKB = memInfo[0];
			DebugLogger.Log($"FontMemoryGuard: AMD GPU texture memory: {availableMemoryKB}KB available");
			return availableMemoryKB;
		}

		return 0;
	}

	/// <summary>
	/// Selects the recommended atlas texture size based on GPU type and available memory.
	/// </summary>
	/// <param name="availableMemoryKB">Detected available GPU memory in kilobytes.</param>
	/// <param name="isIntegratedGpu">Whether this appears to be integrated graphics.</param>
	private static void ConfigureRecommendedAtlasSize(long availableMemoryKB, bool isIntegratedGpu)
	{
		// Set atlas size based on GPU type and memory
		if (isIntegratedGpu)
		{
			// Integrated GPUs: use smaller atlas to reduce memory pressure
			CurrentConfig.RecommendedAtlasSize = MinAtlasTextureDimension; // 2048
			DebugLogger.Log($"FontMemoryGuard: Set atlas size to {CurrentConfig.RecommendedAtlasSize} for integrated GPU");
		}
		else if (availableMemoryKB > 8 * 1024 * 1024) // > 8GB VRAM
		{
			// High-end discrete GPUs: use maximum atlas size
			CurrentConfig.RecommendedAtlasSize = MaxAtlasTextureDimension; // 8192
			DebugLogger.Log($"FontMemoryGuard: Set atlas size to {CurrentConfig.RecommendedAtlasSize} for high-end discrete GPU");
		}
		else if (availableMemoryKB > 4 * 1024 * 1024) // > 4GB VRAM
		{
			// Mid-range discrete GPUs: use larger than default atlas
			CurrentConfig.RecommendedAtlasSize = 6144; // 6144
			DebugLogger.Log($"FontMemoryGuard: Set atlas size to {CurrentConfig.RecommendedAtlasSize} for mid-range discrete GPU");
		}
		else
		{
			// Low-end discrete GPUs: use default atlas size
			CurrentConfig.RecommendedAtlasSize = DefaultAtlasTextureDimension; // 4096
			DebugLogger.Log($"FontMemoryGuard: Set atlas size to {CurrentConfig.RecommendedAtlasSize} for low-end discrete GPU");
		}
	}
#endif

	/// <summary>
	/// Renderer-string fragments that name discrete hardware with its own VRAM.
	/// Intel Arc is in this list deliberately: it is a discrete part that reports the same vendor
	/// string as Intel's integrated graphics, so the renderer is the only thing separating them.
	/// </summary>
	private static readonly string[] DiscreteGpuPatterns = ["arc", "rx 6", "rx 7", "rtx", "geforce"];

	/// <summary>
	/// Determines if a GPU is discrete based on renderer string analysis.
	/// This is the one classification every integrated-GPU heuristic defers to, so a renderer string
	/// cannot be read as discrete in one place and integrated in another.
	/// </summary>
	/// <param name="renderer">GPU renderer string from OpenGL.</param>
	/// <returns>True if the renderer names known discrete hardware.</returns>
	public static bool IsDiscreteGpu(string renderer)
	{
		if (string.IsNullOrEmpty(renderer))
		{
			return false;
		}

		string rendererLower = renderer.ToLowerInvariant();
		return DiscreteGpuPatterns.Any(rendererLower.Contains);
	}

	/// <summary>
	/// Determines if a GPU is integrated based on renderer string analysis.
	/// </summary>
	/// <param name="renderer">GPU renderer string from OpenGL.</param>
	/// <returns>True if the GPU appears to be integrated.</returns>
	public static bool IsIntegratedGpu(string renderer)
	{
		if (string.IsNullOrEmpty(renderer))
		{
			return false;
		}

		// Known discrete hardware is never integrated, whatever else the renderer string says.
		if (IsDiscreteGpu(renderer))
		{
			return false;
		}

		string rendererLower = renderer.ToLowerInvariant();

		// Intel integrated GPU patterns - exclude Arc discrete GPUs
		string[] intelIntegratedPatterns = [
			"hd graphics", "uhd graphics", "iris xe", "xe graphics"
		];

		// AMD integrated GPU patterns - be more specific
		string[] amdIntegratedPatterns = [
			"radeon(tm)", "vega", "apu", "r5 graphics", "r7 graphics", "680m", "780m"
		];

		// General integrated GPU indicators
		string[] integratedPatterns = [
			"integrated", "onboard", "shared"
		];

		return intelIntegratedPatterns.Any(rendererLower.Contains) ||
			   amdIntegratedPatterns.Any(rendererLower.Contains) ||
			   integratedPatterns.Any(rendererLower.Contains);
	}

	/// <summary>
	/// Applies memory configuration heuristics for integrated GPUs when direct memory detection fails.
	/// This is especially important for Intel integrated GPUs which often don't expose memory extensions.
	/// Discrete hardware is excluded up front and keeps the discrete defaults.
	/// </summary>
	/// <param name="isIntelGpu">Whether this is an Intel GPU.</param>
	/// <param name="isAmdGpu">Whether this is an AMD GPU.</param>
	/// <param name="isIntegratedGpu">Whether this appears to be integrated graphics.</param>
	/// <param name="renderer">GPU renderer string for additional analysis.</param>
	/// <returns>True if heuristics were applied and configuration updated.</returns>
	internal static bool ApplyIntegratedGpuHeuristics(bool isIntelGpu, bool isAmdGpu, bool isIntegratedGpu, string renderer)
	{
		// TryQueryGpuMemory attempts no Intel extension, so every Intel GPU reaches this fallback.
		// Without this guard the isIntelGpu branch below fires for a discrete Arc and configures a
		// card with its own 8-16GB of VRAM as if it shared system RAM with the CPU. Leaving the
		// discrete defaults untouched is the intended outcome, not a side effect of no branch matching.
		if (IsDiscreteGpu(renderer))
		{
			return false;
		}

		if (!isIntegratedGpu && !isIntelGpu)
		{
			return false; // Only apply heuristics for suspected integrated GPUs
		}

		long recommendedMemory = DefaultMaxAtlasMemoryBytes; // Default 64MB

		if (isIntelGpu)
		{
			// Intel integrated GPU memory recommendations
			recommendedMemory = GetIntelGpuMemoryLimit(renderer);
			DebugLogger.Log($"FontMemoryGuard: Applied Intel integrated GPU heuristics: {recommendedMemory / (1024 * 1024)}MB limit");
		}
#pragma warning disable S2589 // Boolean expressions should not be gratuitous — Sonar cannot track that entry requires isIntegratedGpu || isIntelGpu; both branches remain reachable at runtime.
		else if (isAmdGpu && isIntegratedGpu)
		{
			// AMD integrated GPU (APU) memory recommendations
			recommendedMemory = GetAmdApuMemoryLimit(renderer);
			DebugLogger.Log($"FontMemoryGuard: Applied AMD integrated GPU heuristics: {recommendedMemory / (1024 * 1024)}MB limit");
		}
		else if (isIntegratedGpu)
		{
			// Generic integrated GPU - be conservative
			recommendedMemory = 32 * 1024 * 1024; // 32MB
			DebugLogger.Log($"FontMemoryGuard: Applied generic integrated GPU heuristics: {recommendedMemory / (1024 * 1024)}MB limit");
		}
#pragma warning restore S2589

		CurrentConfig.MaxAtlasMemoryBytes = recommendedMemory;

		// Enable more aggressive fallbacks for integrated GPUs
		CurrentConfig.DisableEmojisOnLowMemory = true;
		CurrentConfig.ReduceUnicodeRangesOnLowMemory = true;
		CurrentConfig.MaxGpuMemoryPercentage = 0.05f; // Use only 5% for integrated GPUs

		return true;
	}

	/// <summary>
	/// Gets the recommended memory limit for Intel integrated graphics based on the renderer string.
	/// </summary>
	/// <param name="renderer">The Intel GPU renderer string.</param>
	/// <returns>Recommended memory limit in bytes.</returns>
	public static long GetIntelGpuMemoryLimit(string renderer)
	{
		if (string.IsNullOrEmpty(renderer))
		{
			return 32 * 1024 * 1024; // Conservative 32MB for unknown Intel GPU
		}

		// Arc is discrete, and IsIntegratedGpu classifies it that way. Handing back an integrated
		// budget here would make the two classifications disagree for any caller consulting only this one.
		if (IsDiscreteGpu(renderer))
		{
			return DefaultMaxAtlasMemoryBytes * 2; // 128MB - the discrete ceiling CalculateRecommendedMemoryFromDetection uses
		}

		string rendererLower = renderer.ToLowerInvariant();

		// Iris graphics (higher end integrated) - check first before Xe to get correct priority
		if (rendererLower.Contains("iris"))
		{
			return 80 * 1024 * 1024; // 80MB - Iris has better performance
		}

		// Modern Intel integrated GPUs (12th gen+, Xe Graphics). Arc is handled above as discrete.
		if (rendererLower.Contains("xe"))
		{
			return 96 * 1024 * 1024; // 96MB - Modern Intel has better memory bandwidth
		}

		// Recent Intel GPUs (UHD Graphics series)
		if (rendererLower.Contains("uhd"))
		{
			return 64 * 1024 * 1024; // 64MB - Standard limit
		}

		// Older Intel GPUs (HD Graphics series)
		if (rendererLower.Contains("hd graphics"))
		{
			// Extract generation number if possible
			if (rendererLower.Contains("630") || rendererLower.Contains("620") || rendererLower.Contains("610"))
			{
				return 48 * 1024 * 1024; // 48MB - 7th/8th gen
			}
			else if (rendererLower.Contains("530") || rendererLower.Contains("520") || rendererLower.Contains("510"))
			{
				return 32 * 1024 * 1024; // 32MB - 6th gen and older
			}
			else
			{
				return 24 * 1024 * 1024; // 24MB - Very old Intel GPUs
			}
		}

		// Default for unknown Intel GPU
		return 32 * 1024 * 1024; // 32MB conservative
	}

	/// <summary>
	/// Gets the recommended memory limit for AMD APU graphics based on the renderer string.
	/// </summary>
	/// <param name="renderer">The AMD APU renderer string.</param>
	/// <returns>Recommended memory limit in bytes.</returns>
	public static long GetAmdApuMemoryLimit(string renderer)
	{
		if (string.IsNullOrEmpty(renderer))
		{
			return 48 * 1024 * 1024; // Conservative 48MB for unknown AMD APU
		}

		string rendererLower = renderer.ToLowerInvariant();

		// Check more specific patterns first before generic patterns

		// Vega-based APUs (good performance)
		if (rendererLower.Contains("vega"))
		{
			return 96 * 1024 * 1024; // 96MB - Vega integrated graphics are decent
		}

		// Older GCN-based APUs (R5/R7)
		if (rendererLower.Contains("radeon") && (rendererLower.Contains("r5") || rendererLower.Contains("r7")))
		{
			return 48 * 1024 * 1024; // 48MB - Older AMD APUs
		}

		// Modern RDNA2/3 APUs (Ryzen 6000+, Steam Deck, 680M/780M)
		// This includes generic Radeon(TM) Graphics on modern APUs
		if (rendererLower.Contains("680m") || rendererLower.Contains("780m") || rendererLower.Contains("steam deck") ||
			(rendererLower.Contains("radeon(tm)") && rendererLower.Contains("graphics")))
		{
			return 128 * 1024 * 1024; // 128MB - Modern AMD APUs are quite capable
		}

		// Default for unknown AMD APU
		return 64 * 1024 * 1024; // 64MB standard
	}

	/// <summary>
	/// Calculates recommended memory limit based on detected GPU memory and type.
	/// </summary>
	/// <param name="availableMemoryKB">Available memory in KB from GPU detection.</param>
	/// <param name="isIntegratedGpu">Whether this is an integrated GPU.</param>
	/// <returns>Recommended font memory limit in bytes.</returns>
	private static long CalculateRecommendedMemoryFromDetection(long availableMemoryKB, bool isIntegratedGpu)
	{
		// Convert KB to bytes
		long availableMemoryBytes = availableMemoryKB * 1024;

		// Use different percentages for integrated vs discrete GPUs
		float percentage = isIntegratedGpu ? 0.03f : CurrentConfig.MaxGpuMemoryPercentage; // 3% for integrated, configurable for discrete
		long recommendedFontMemory = (long)(availableMemoryBytes * percentage);

		// Apply bounds based on GPU type
		long minMemory = isIntegratedGpu ? 16 * 1024 * 1024 : MinAtlasMemoryBytes; // 16MB min for integrated
		long maxMemory = isIntegratedGpu ? 96 * 1024 * 1024 : DefaultMaxAtlasMemoryBytes * 2; // 96MB max for integrated

		return Math.Clamp(recommendedFontMemory, minMemory, maxMemory);
	}

	/// <summary>
	/// Determines the best fallback strategy based on memory constraints.
	/// </summary>
	/// <param name="estimate">Current memory estimate.</param>
	/// <returns>Recommended fallback strategy.</returns>
	public static FallbackStrategy DetermineFallbackStrategy(FontMemoryEstimate estimate)
	{
		if (!estimate.ExceedsLimits)
		{
			return FallbackStrategy.None;
		}

		// Calculate how much we're over the limit
		double overageRatio = (double)estimate.EstimatedBytes / CurrentConfig.MaxAtlasMemoryBytes;

		if (overageRatio > 4.0) // More than 4x over limit
		{
			return FallbackStrategy.MinimalFonts;
		}
		else if (overageRatio > 2.0) // More than 2x over limit
		{
			return FallbackStrategy.ReduceUnicodeRanges;
		}
		else if (overageRatio > 1.5) // More than 1.5x over limit
		{
			return FallbackStrategy.DisableEmojis;
		}
		else // Less than 1.5x over limit
		{
			return FallbackStrategy.ReduceFontSizes;
		}
	}

	/// <summary>
	/// Gets a reduced set of font sizes based on memory constraints.
	/// </summary>
	/// <param name="originalSizes">Original font sizes to load.</param>
	/// <param name="maxSizes">Maximum number of sizes to include.</param>
	/// <param name="preferredSize">Preferred size to always include (e.g., default font size).</param>
	/// <returns>Reduced array of font sizes.</returns>
	public static int[] GetReducedFontSizes(int[] originalSizes, int maxSizes, int preferredSize = 14)
	{
		Ensure.NotNull(originalSizes);

		if (originalSizes.Length <= maxSizes)
		{
			return originalSizes;
		}

		maxSizes = Math.Max(CurrentConfig.MinFontSizesToLoad, maxSizes);
		List<int> selectedSizes = [];

		// Always include the preferred size
		if (originalSizes.Contains(preferredSize))
		{
			selectedSizes.Add(preferredSize);
		}

		// Add other sizes, prioritizing medium sizes over very large or very small ones
		IEnumerable<int> remainingSizes = originalSizes.Where(s => s != preferredSize)
			.OrderBy(s => Math.Abs(s - preferredSize)) // Sort by distance from preferred size
			.Take(maxSizes - selectedSizes.Count);

		selectedSizes.AddRange(remainingSizes);

		return [.. selectedSizes.OrderBy(s => s)];
	}

	/// <summary>
	/// Gets reduced Unicode glyph ranges for memory-constrained scenarios.
	/// </summary>
	/// <param name="fontAtlasPtr">Font atlas for building ranges.</param>
	/// <returns>Pointer to reduced glyph ranges.</returns>
	[SuppressMessage("Major Code Smell", "S6640:Make sure that using \"unsafe\" is safe here", Justification = "Required for native ImGui interop; unsafe pointer is used only to pass the ranges vector address to the ImGui builder API.")]
	public static unsafe uint* GetReducedUnicodeRanges(ImFontAtlasPtr fontAtlasPtr)
	{
		// Only build ranges once and store them to prevent memory deallocation
		if (!reducedUnicodeRangesInitialized)
		{
			// Create a minimal set of ranges that still provides good functionality
			ImFontGlyphRangesBuilderPtr builder = new(ImGui.ImFontGlyphRangesBuilder());

			// Add default ranges (ASCII) - always needed
			builder.AddRanges(fontAtlasPtr.GetGlyphRangesDefault());

			// Add only the most essential extended ranges
			AddEssentialLatinExtended(builder);
			AddEssentialSymbols(builder);
			AddEssentialNerdFontRanges(builder);

			// Build the ranges and store them in the static field
			reducedUnicodeRanges = new ImVector<uint>();
			fixed (ImVector<uint>* rangesPtr = &reducedUnicodeRanges)
			{
				builder.BuildRanges(rangesPtr);
			}
			reducedUnicodeRangesInitialized = true;
		}

		return reducedUnicodeRanges.Data;
	}

	/// <summary>
	/// Logs memory usage information for debugging.
	/// </summary>
	/// <param name="estimate">Memory estimate to log.</param>
	/// <param name="strategy">Applied fallback strategy.</param>
	public static void LogMemoryUsage(FontMemoryEstimate estimate, FallbackStrategy strategy)
	{
		DebugLogger.Log($"FontMemoryGuard: Estimated font memory usage: {estimate.EstimatedBytes / (1024 * 1024)}MB");
		DebugLogger.Log($"FontMemoryGuard: Memory limit: {CurrentConfig.MaxAtlasMemoryBytes / (1024 * 1024)}MB");
		DebugLogger.Log($"FontMemoryGuard: Estimated glyph count: {estimate.EstimatedGlyphCount:N0}");
		DebugLogger.Log($"FontMemoryGuard: Atlas size: {CurrentConfig.RecommendedAtlasSize}x{CurrentConfig.RecommendedAtlasSize}");

		if (estimate.ExceedsLimits)
		{
			string reason = "";
			if (estimate.EstimatedBytes > CurrentConfig.MaxAtlasMemoryBytes)
			{
				reason = "memory limit exceeded";
			}
			int maxGlyphs = CalculateMaxGlyphCount(CurrentConfig.RecommendedAtlasSize);
			if (estimate.EstimatedGlyphCount > maxGlyphs)
			{
				reason += (reason.Length > 0 ? " and " : "") + "glyph count limit exceeded";
			}
			DebugLogger.Log($"FontMemoryGuard: Limits exceeded ({reason}), applying fallback strategy: {strategy}");
			if (estimate.ShouldDisableEmojis)
			{
				DebugLogger.Log("FontMemoryGuard: Disabling emoji fonts to reduce memory usage");
			}
			if (estimate.ShouldReduceUnicodeRanges)
			{
				DebugLogger.Log("FontMemoryGuard: Reducing Unicode ranges to reduce memory usage");
			}
			if (estimate.RecommendedMaxSizes > 0)
			{
				DebugLogger.Log($"FontMemoryGuard: Recommending maximum {estimate.RecommendedMaxSizes} font sizes");
			}
		}
		else
		{
			DebugLogger.Log("FontMemoryGuard: Memory usage within limits, no restrictions applied");
		}
	}

	#region Private Helper Methods

	// Estimate glyph count for extended Unicode ranges.
	// This is based on the ranges defined in FontHelper.AddSymbolRanges and AddNerdFontRanges.
	private const int ExtendedUnicodeGlyphCount = 2000; // Conservative estimate

	// Estimate glyph count for emoji ranges.
	// This is based on the ranges defined in FontHelper.AddEmojiRanges.
	private const int EmojiGlyphCount = 3000; // Conservative estimate

	private static int CalculateRecommendedMaxSizes(int[] fontSizes, int glyphsPerSize, float scaleFactor)
	{
		// Check if current configuration fits
		if (WillGlyphsFitInAtlas(fontSizes, glyphsPerSize, CurrentConfig.RecommendedAtlasSize, scaleFactor))
		{
			return int.MaxValue; // No limit needed
		}

		// Try progressively fewer font sizes, removing largest sizes first
		// (larger sizes consume quadratically more atlas space)
		int[] sortedSizes = [.. fontSizes.OrderBy(s => s)];

		for (int maxSizes = sortedSizes.Length - 1; maxSizes >= CurrentConfig.MinFontSizesToLoad; maxSizes--)
		{
			// Take the smallest N sizes (remove largest ones first)
			int[] reducedSizes = [.. sortedSizes.Take(maxSizes)];

			if (WillGlyphsFitInAtlas(reducedSizes, glyphsPerSize, CurrentConfig.RecommendedAtlasSize, scaleFactor))
			{
				return maxSizes;
			}
		}

		return CurrentConfig.MinFontSizesToLoad;
	}

	private static void AddEssentialLatinExtended(ImFontGlyphRangesBuilderPtr builder)
	{
		// Add only the most commonly used Latin Extended characters
		// Latin Extended-A (U+0100–U+017F) - partial
		for (uint c = 0x00C0; c <= 0x00FF; c++) // Latin-1 Supplement (most common)
		{
			builder.AddChar(c);
		}
		for (uint c = 0x0100; c <= 0x017F; c += 2) // Every other character in Latin Extended-A
		{
			builder.AddChar(c);
		}
	}

	private static void AddEssentialSymbols(ImFontGlyphRangesBuilderPtr builder)
	{
		// Add only the most essential symbols
		(uint start, uint end)[] essentialRanges = [
			(0x2000, 0x206F), // General Punctuation
			(0x20A0, 0x20CF), // Currency Symbols
			(0x2190, 0x21FF), // Arrows
			(0x2500, 0x257F), // Box Drawing
		];

		foreach ((uint start, uint end) in essentialRanges)
		{
			for (uint c = start; c <= end; c += 2) // Every other character to reduce count
			{
				builder.AddChar(c);
			}
		}

		// The minus sign value sliders write, which the loop above can't reach: it is in Mathematical
		// Operators, not in any of those ranges.
		builder.AddChar(0x2212);
	}

	private static void AddEssentialNerdFontRanges(ImFontGlyphRangesBuilderPtr builder)
	{
		// Add only the most commonly used Nerd Font icons
		(uint start, uint end)[] essentialNerdRanges = [
			(0xE0A0, 0xE0A2), // Powerline symbols
			(0xE0B0, 0xE0B3), // Powerline symbols
			(0xF000, 0xF0FF), // First 256 Font Awesome icons (most common)
		];

		foreach ((uint start, uint end) in essentialNerdRanges)
		{
			for (uint c = start; c <= end; c++)
			{
				builder.AddChar(c);
			}
		}
	}

	#endregion
}
