# ktsu.ImGui.App

> A .NET library that provides application scaffolding for Dear ImGui, using Hexa.NET.SDL3, Hexa.NET.OpenGL and Hexa.NET.ImGui.

[![NuGet](https://img.shields.io/nuget/v/ktsu.ImGui.App?logo=nuget)](https://nuget.org/packages/ktsu.ImGui.App)
[![License](https://img.shields.io/badge/license-MIT-green.svg)](https://github.com/ktsu-dev/ImGuiApp/blob/main/LICENSE.md)

## Introduction

ImGuiApp is a .NET library that provides application scaffolding for [Dear ImGui](https://github.com/ocornut/imgui), using [Hexa.NET.SDL3](https://github.com/HexaEngine/Hexa.NET.SDL) for window management and input, [Hexa.NET.OpenGL](https://github.com/HexaEngine/Hexa.NET.OpenGL) for rendering and [Hexa.NET.ImGui](https://github.com/HexaEngine/Hexa.NET.ImGui) for the ImGui bindings. It simplifies the creation of ImGui-based applications by abstracting away the complexities of window management, rendering, and input handling.

## Features

- **Simple API**: Create ImGui applications with minimal boilerplate code
- **Full Integration**: Seamless integration with SDL3 for windowing and input and OpenGL for rendering
- **Window Management**: Automatic window state, rendering, and input handling
- **Performance Optimization**: Sleep-based throttled rendering with lowest-selection logic when unfocused, idle, or not visible to maximize resource savings
- **PID Frame Limiting**: Precision frame rate control using a PID controller with comprehensive auto-tuning capabilities for highly accurate target FPS achievement
- **DPI Awareness**: Built-in support for high-DPI displays and scaling
- **Font Management**: Flexible font loading system with customization options and dynamic scaling
- **Unicode & Emoji Support**: Built-in support for Unicode characters and emojis (enabled by default)
- **Texture Support**: Built-in texture management with caching and automatic cleanup for ImGui
- **Dependency-Free Image Loading**: PNG, JPEG, BMP and TGA decoding built into the package, so nothing here constrains your licensing
- **Image Clipboard**: Copy and paste pictures through the system clipboard on Windows, Linux (Wayland and X11) and macOS, beside GLFW's text-only clipboard
- **Debug Logging**: Comprehensive debug logging system for troubleshooting crashes and performance issues
- **Context Handling**: Automatic OpenGL context change detection and texture reloading
- **Lifecycle Callbacks**: Customizable delegate callbacks for application events
- **Menu System**: Easy-to-use API for creating application menus
- **Mouse Cursors**: The cursor a frame asks for through `ImGui.SetMouseCursor` (resize, hand, text beam, move) is shown on the system pointer
- **Input Method Placement**: The candidate list of a Chinese, Japanese or Korean input method opens at the caret of a focused text field, or of a custom text widget that reports its caret through `ImeCaret.Set` (Windows; recorded but not placed on Linux and macOS, where GLFW has no input method API)
- **Positioning Guards**: Offscreen positioning checks to keep windows visible
- **Modern .NET**: Supports .NET 8, 9, and 10
- **Active Development**: Open-source and actively maintained

## Getting Started

### Prerequisites

- .NET 8.0 or later

## Installation

### Package Manager Console

```powershell
Install-Package ktsu.ImGui.App
```

### .NET CLI

```bash
dotnet add package ktsu.ImGui.App
```

### Package Reference

```xml
<PackageReference Include="ktsu.ImGui.App" Version="x.y.z" />
```

## Usage Examples

### Basic Application

Create a new class and call `ImGuiApp.Start()` with your application config:

```csharp
using ktsu.ImGui.App;
using Hexa.NET.ImGui;

static class Program
{
    static void Main()
    {
        ImGuiApp.Start(new ImGuiAppConfig()
        {
            Title = "ImGuiApp Demo",
            OnStart = () => { /* Initialization code */ },
            OnUpdate = delta => { /* Logic updates */ },
            OnRender = delta => { ImGui.Text("Hello, ImGuiApp!"); },
            OnAppMenu = () =>
            {
                if (ImGui.BeginMenu("File"))
                {
                    // Menu items
                    if (ImGui.MenuItem("Exit"))
                    {
                        ImGuiApp.Stop();
                    }
                    ImGui.EndMenu();
                }
            }
        });
    }
}
```

### Custom Font Management

Use the resource designer to add font files to your project, then load the fonts:

```csharp
ImGuiApp.Start(new()
{
    Title = "ImGuiApp Demo",
    OnRender = OnRender,
    Fonts = new Dictionary<string, byte[]>
    {
        { nameof(Resources.MY_FONT), Resources.MY_FONT }
    },
});
```

Or load the font data manually:

```csharp
var fontData = File.ReadAllBytes("path/to/font.ttf");
ImGuiApp.Start(new()
{
    Title = "ImGuiApp Demo",
    OnRender = OnRender,
    Fonts = new Dictionary<string, byte[]>
    {
        { "MyFont", fontData }
    },
});
```

Then apply the font to ImGui using the `FontAppearance` class:

```csharp
private static void OnRender(float deltaTime)
{
    ImGui.Text("Hello, I am normal text!");

    using (new FontAppearance("MyFont", 24))
    {
        ImGui.Text("Hello, I am BIG fancy text!");
    }

    using (new FontAppearance(32))
    {
        ImGui.Text("Hello, I am just huge text!");
    }

    using (new FontAppearance("MyFont"))
    {
        ImGui.Text("Hello, I am somewhat fancy!");
    }
}
```

### Unicode and Emoji Support

ImGuiApp automatically includes support for Unicode characters and emojis. This feature is **enabled by default**, so you can use extended characters without any configuration:

```csharp
private static void OnRender(float deltaTime)
{
    ImGui.Text("Basic ASCII: Hello World!");
    ImGui.Text("Accented characters: café, naïve, résumé");
    ImGui.Text("Mathematical symbols: ∞ ≠ ≈ ≤ ≥ ± × ÷ ∂ ∑");
    ImGui.Text("Currency symbols: $ € £ ¥ ₹ ₿");
    ImGui.Text("Arrows: ← → ↑ ↓ ↔ ↕");
    ImGui.Text("Emojis (if font supports): 😀 🚀 🌟 💻 🎨 🌈");
}
```

**Note**: Character display depends on your font's Unicode support. Most modern fonts include extended Latin characters and symbols, but emojis require specialized fonts.

To disable Unicode support (ASCII only), set `EnableUnicodeSupport = false`:

```csharp
ImGuiApp.Start(new()
{
    Title = "ASCII Only App",
    EnableUnicodeSupport = false, // Disables Unicode support
    // ... other settings
});
```

### Texture Management

Load and manage textures with the built-in texture management system:

```csharp
private static void OnRender(float deltaTime)
{
    // Load texture from file path
    var textureInfo = ImGuiApp.GetOrLoadTexture("path/to/texture.png");

    // Use the texture in ImGui (using the new TextureRef API for Hexa.NET.ImGui)
    ImGui.Image(textureInfo.TextureRef, new Vector2(128, 128));

    // Clean up when done (optional - textures are cached and managed automatically)
    ImGuiApp.DeleteTexture(textureInfo);
}
```

### Dynamic Textures from Pixel Buffers

Images you generate yourself (a camera feed, a filter preview, a plot rendered off-screen) do not need
a file. `CreateTexture` uploads a pixel buffer and `UpdateTexture` replaces its contents, reusing the
GPU storage in place when the size is unchanged:

```csharp
private static ImGuiAppTextureInfo? preview;

// Called with tightly packed RGBA8 pixels: width * height * 4 bytes, rows top to bottom.
private static void ShowFrame(ReadOnlySpan<byte> rgba, int width, int height)
{
    if (preview is null)
    {
        preview = ImGuiApp.CreateTexture(rgba, width, height);
    }
    else
    {
        // In place when the size matches; otherwise the texture is recreated and `preview`
        // is updated to carry the new handle and size.
        ImGuiApp.UpdateTexture(preview, rgba, width, height);
    }
}

private static void OnRender(float deltaTime)
{
    if (preview is not null)
    {
        ImGui.Image(preview.TextureRef, new Vector2(preview.Width, preview.Height));
    }
}
```

Things to know:

- **Both take a `ReadOnlySpan<byte>`**, so a `byte[]`, a `Memory<byte>`, a pooled buffer, a slice of a
  larger buffer or `ImagePixels.ReadOnlyPixels` all pass without conversion.
- **The two-size overloads take tightly packed RGBA8**, with no padding at the end of a row, and
  throw `ArgumentException` for anything else.
- **Other layouts and padded rows have their own overloads.** Pass a `PixelLayout` (`Rgba8`,
  `Bgra8`, `Rgb8`, `Bgr8` or `Gray8`) and, if rows are padded, the row stride in bytes:
  `CreateTexture(pixels, width, height, layout, rowStride)` and
  `UpdateTexture(texture, pixels, width, height, layout, rowStride)`. A `rowStride` of 0 means tightly
  packed. The pixels are converted to RGBA8 on the calling thread into a pooled buffer, which goes to
  the GPU with no further copy. The buffer only has to reach the end of the last row's pixels, so a
  region of a larger image can be passed as it sits in memory.
- **Both are safe to call from any thread.** The upload always happens on the window thread: from
  another thread the call copies the pixels, waits for the next frame to upload them, and returns
  afterwards. Called from inside `OnRender`, the pixels go straight to the GPU with no copy.
- **The texture is yours.** It is not added to the path-keyed cache, so call `DeleteTexture` when you
  are done with it, and upload its contents again if the renderer restarts.
- **Enlarged textures are smoothed unless you ask otherwise.** For sprites and other pixel art, call
  `SetTextureFilter(texture, TextureFilter.PixelArt)` once: enlarged pixels stay sharp squares, and the
  texture is still smoothed where it is drawn smaller than its own size. Enlarge by a whole number to
  give every pixel the same size. It works on textures from `GetOrLoadTexture` too, and lasts across
  `UpdateTexture`.
- **Alpha is taken as straight, not premultiplied.** A premultiplied source still displays, but its
  translucent edges come out darker than intended.

Uploading from common imaging libraries:

```csharp
// ImageSharp: Image<Rgba32> is already tightly packed RGBA8.
byte[] rgba = new byte[image.Width * image.Height * 4];
image.CopyPixelDataTo(rgba);
ImGuiApp.UpdateTexture(preview, rgba, image.Width, image.Height);

// OpenCvSharp: an 8-bit Mat is BGR (CV_8UC3), BGRA (CV_8UC4) or grey (CV_8UC1), and its rows can be
// padded, or belong to a larger image when the Mat is a region of interest. Pass it as it is.
PixelLayout layout = mat.Channels() switch
{
    1 => PixelLayout.Gray8,
    3 => PixelLayout.Bgr8,
    _ => PixelLayout.Bgra8,
};
int stride = checked((int)mat.Step());
int length = checked(((mat.Rows - 1) * stride) + (mat.Cols * (int)mat.ElemSize()));
unsafe
{
    ReadOnlySpan<byte> pixels = new((void*)mat.Data, length);
    ImGuiApp.UpdateTexture(preview, pixels, mat.Cols, mat.Rows, layout, stride);
}

// SkiaSharp: the default colour type is platform-dependent, and RowBytes can include padding.
PixelLayout skiaLayout = bitmap.ColorType == SKColorType.Bgra8888 ? PixelLayout.Bgra8 : PixelLayout.Rgba8;
ImGuiApp.UpdateTexture(preview, bitmap.GetPixelSpan(), bitmap.Width, bitmap.Height, skiaLayout, bitmap.RowBytes);
```

### Image Loading

Textures and window icons are decoded by `ktsu.ImGui.App` itself rather than by a third-party imaging
package, so nothing in this library's dependency graph constrains how you licence yours.

| Format | Supported |
| --- | --- |
| PNG | All colour types, bit depths 1 through 16, palettes, `tRNS` transparency, Adam7 interlacing |
| JPEG | Baseline, extended sequential and progressive Huffman; greyscale and colour; any chroma subsampling; restart intervals |
| BMP | 1, 4, 8, 16, 24 and 32 bit; top-down and bottom-up; `BI_RGB` and `BI_BITFIELDS` |
| TGA | Colour-mapped, true-colour and greyscale; 8, 15, 16, 24 and 32 bit; raw and run-length encoded |

Not supported: arithmetic-coded, lossless or CMYK JPEG; run-length encoded BMP; GIF, WebP, TIFF.

The format is detected from the file's own bytes, not its extension, so a mislabelled file still
loads. A file that is malformed or in an unsupported format raises `InvalidImageDataException` with a
message naming what was found.

The decoder is also usable on its own, without starting an application:

```csharp
using ktsu.Imaging;

ImagePixels image = ImageDecoder.Load("photo.jpg");

// Tightly packed RGBA8, four bytes per pixel, row major from the top left.
Console.WriteLine($"{image.Width}x{image.Height}, {image.ByteLength} bytes");
(byte r, byte g, byte b, byte a) = image.GetPixel(0, 0);

// Cropping and scaling, as SetWindowIcon does to build its icon sizes.
ImagePixels icon = image.CropToSquare().Resize(32, 32);
```

### Copying and Pasting Images

GLFW's clipboard carries text only, so `ImageClipboard.ForThisPlatform()` reaches each platform's own:
the Win32 clipboard (the registered `PNG` format, then `CF_DIBV5` and `CF_DIB`), `wl-paste`/`wl-copy`
under Wayland and `xclip` under X11, and the macOS pasteboard through `osascript`. Linux needs
wl-clipboard or xclip installed; when neither is, a read or write fails with a message saying so.

```csharp
using ktsu.ImGui.App.Clipboard;
using ktsu.Imaging;

IImageClipboard clipboard = ImageClipboard.ForThisPlatform();

if (clipboard.TryReadPixels(out ImagePixels? pasted, out string? why))
{
	// Straight-alpha RGBA8, ready for ImGuiApp.CreateTexture.
}
else
{
	Console.WriteLine(why); // "The clipboard doesn't hold an image.", or what to install
}

// Written as a PNG, which keeps transparency, and as a bitmap for older Windows applications.
clipboard.TryWritePixels(pasted!, out _);
```

`TryRead` and `TryWrite` work with encoded files instead, for an application with its own codec: build
a `ClipboardImage` from your own PNG and BGRA rows. `IImageClipboard` is an interface so tests can stand
in a clipboard of their own. Reading starts a short-lived process everywhere but Windows, bounded by a
timeout of a few seconds.

It is tested against the real clipboard on Windows, macOS, X11, and Wayland under GNOME, KDE and
wlroots compositors such as sway, with another program reading what it writes and writing what it reads.

### HDR Output

Set `ImGuiAppConfig.HdrOutput = true` and, on an HDR screen, the window presents in HDR: textures can
hold values brighter than white and the screen shows them that way, up to its peak. The interface
itself looks exactly as it does in an SDR window, at the brightness the system shows SDR content at.

```csharp
ImGuiApp.Start(new ImGuiAppConfig
{
    HdrOutput = true,
    OnRender = delta =>
    {
        HdrDisplayInfo display = ImGuiApp.HdrDisplay;
        ImGui.Text($"HDR: {display.IsHdr}, headroom {display.Headroom:0.00}x");
    },
});

// Half-float pixels in HdrEncoding's space: 1 is SDR white, 2.5 is two and a half times as bright.
Half[] pixels = new Half[width * height * 4];
pixels[0] = (Half)HdrEncoding.Encode(2.5f);
ImGuiAppTextureInfo texture = ImGuiApp.CreateTexture(pixels, width, height);
```

- **Windows** presents through a Direct3D 11 half-float swap chain in scRGB, fed from OpenGL through
  `WGL_NV_DX_interop2`. SDR white follows the system's "SDR content brightness" setting.
- **macOS** presents through an extended dynamic range Metal layer, fed from OpenGL through an
  IOSurface.
- **Linux, iOS and anything else** present in SDR. So does a Windows or macOS machine whose driver
  can't share the frame between the two APIs; the reason is written to the debug log.

`ImGuiApp.HdrDisplay` says what the screen can show: whether it is in HDR, SDR white and peak in nits,
and the headroom between them. It is asked again every second and whenever the window moves, so it
follows the window to another screen and follows HDR being turned on or off; remake anything that
depends on it when it changes. `IsHdrOutputActive` says whether the window presents through the HDR
path at all.

Half-float pixels are encoded with `HdrEncoding.Encode`, sRGB's curve continued past 1 and mirrored
below 0, so a texture blends and filters like an RGBA8 one does. A renderer without half-float
textures gets them converted to RGBA8, which shows them as an SDR screen would. Under
`ImGuiAppHarness`, `HarnessOptions.HdrDisplay` and `harness.HdrDisplay` pretend to be an HDR screen,
and `harness.TryGetHalfFloatPixels` reads back what a half-float texture holds.

### Extensions: ImGuizmo, ImNodes and ImPlot

By default `ImGuiApp` finds whichever of the three extensions your application references and sets
each one up before the first frame. Finding them is reflection, and ImNodes and ImPlot each get a
native context, which costs startup time whether or not you draw with them. Two settings narrow it:

- `Extensions` names the ones to set up at launch. `ImGuiAppExtensions.None` sets up none.
- `AutoDiscoverExtensions = false` also sets up none, and overrides `Extensions`.

Turn auto-discovery off, or set `Extensions` to `None`, when the application draws with none of them
at startup. Then name an extension the first time it is needed:

```csharp
ImGuiApp.Start(new ImGuiAppConfig
{
    AutoDiscoverExtensions = false,
    OnRender = delta =>
    {
        if (nodeEditorOpen)
        {
            // Idempotent; call it on the render thread, before the first ImNodes call.
            ImGuiApp.EnableExtensions(ImGuiAppExtensions.ImNodes);
            DrawNodeEditor();
        }
    },
});
```

`EnableExtensions` returns which of the extensions asked for are ready. One missing from the result
isn't referenced, and drawing with it faults in native code. It throws before launch, where the
config is the setting.

**iOS.** The iOS build leaves the extension manager out entirely, so it never auto-discovers and
`EnableExtensions` doesn't exist there. There is no way to use ImGuizmo, ImNodes or ImPlot on iOS yet.
Three things stand in the way: the manager finds the extensions by reflection, which the trimmer
can't follow; their native libraries aren't built for iOS, the way `scripts/build-cimgui-ios.sh`
builds cimgui; and any of their entry points that are C variadics may crash on the Apple ARM64 ABI
as `igText` does. A trim-safe registration path that calls each extension's entry points directly is
tracked in #583.

### PID Frame Limiting

ImGuiApp features a sophisticated **PID (Proportional-Integral-Derivative) controller** for precise frame rate limiting. This system provides highly accurate target FPS control that learns and adapts to your system's characteristics.

#### Key Features

- **High-Precision Timing**: Hybrid sleep system combining `Thread.Sleep()` for coarse delays with spin-waiting for sub-millisecond accuracy
- **PID Controller**: Advanced control algorithm that learns from frame timing errors and dynamically adjusts sleep times
- **Comprehensive Auto-Tuning**: Multi-phase tuning procedure that automatically finds optimal PID parameters for your system
- **VSync Independence**: Works independently of monitor refresh rates for any target FPS
- **Real-Time Diagnostics**: Built-in performance monitoring and tuning visualization

#### Optimized Defaults

ImGuiApp comes pre-configured with optimal PID parameters derived from comprehensive auto-tuning:

- **Kp: 1.800** - Proportional gain for current error response
- **Ki: 0.048** - Integral gain for accumulated error correction  
- **Kd: 0.237** - Derivative gain for predictive adjustment

These defaults provide excellent frame timing accuracy out-of-the-box for most systems.

#### Configuration

Configure frame limiting through `ImGuiAppPerformanceSettings`:

```csharp
ImGuiApp.Start(new ImGuiAppConfig
{
    Title = "PID Frame Limited App",
    OnRender = OnRender,
    PerformanceSettings = new ImGuiAppPerformanceSettings
    {
        EnableThrottledRendering = true,
        FocusedFps = 30.0,           // Target 30 FPS when focused
        UnfocusedFps = 5.0,          // Target 5 FPS when unfocused
        IdleFps = 10.0,              // Target 10 FPS when idle
        NotVisibleFps = 2.0,         // Target 2 FPS when minimized
        EnableIdleDetection = true,
        IdleTimeoutSeconds = 30.0    // Idle after 30 seconds
    }
});
```

#### Auto-Tuning Procedure

For maximum accuracy, ImGuiApp includes a comprehensive **3-phase auto-tuning system**:

1. **Coarse Phase** (8s per test): Tests 24 parameter combinations to find the general optimal range
2. **Fine Phase** (12s per test): Tests 25 refined parameters around the best coarse result  
3. **Precision Phase** (15s per test): Final optimization with 9 precision-focused parameters

**Total tuning time**: ~12-15 minutes for maximum accuracy

Access auto-tuning through the **Debug > Show Performance Monitor** menu, which provides:
- Real-time tuning progress visualization
- Performance metrics (Average Error, Max Error, Stability, Score)
- Interactive tuning controls and results display
- Live FPS graphs showing PID controller performance

#### Technical Details

The PID controller works by:
- **Measuring** actual frame times vs. target frame times
- **Calculating** error using smoothed measurements to reduce noise
- **Adjusting** sleep duration using PID mathematics: `output = Kp×error + Ki×∫error + Kd×Δerror`
- **Learning** from past performance to minimize future timing errors

The system automatically:
- Disables VSync to prevent interference with custom frame limiting
- Pauses throttling during auto-tuning for accurate measurements  
- Uses integral windup prevention to maintain stability
- Applies high-precision sleep for sub-millisecond timing accuracy

### Full Application with Multiple Windows

```csharp
using ktsu.ImGui.App;
using Hexa.NET.ImGui;
using System.Numerics;

class Program
{
    private static bool _showDemoWindow = true;
    private static bool _showCustomWindow = true;

    static void Main()
    {
        ImGuiApp.Start(new ImGuiAppConfig
        {
            Title = "Advanced ImGuiApp Demo",
            InitialWindowState = new ImGuiAppWindowState
            {
                Size = new Vector2(1280, 720),
                Pos = new Vector2(100, 100)
            },
            OnStart = OnStart,
            OnUpdate = OnUpdate,
            OnRender = OnRender,
            OnAppMenu = OnAppMenu,
        });
    }

    private static void OnStart()
    {
        // Initialize your application state
        Console.WriteLine("Application started");
    }

    private static void OnUpdate(float deltaTime)
    {
        // Update your application state
        // This runs before rendering each frame
    }

    private static void OnRender(float deltaTime)
    {
        // ImGui demo window
        if (_showDemoWindow)
            ImGui.ShowDemoWindow(ref _showDemoWindow);

        // Custom window
        if (_showCustomWindow)
        {
            ImGui.Begin("Custom Window", ref _showCustomWindow);

            ImGui.Text($"Frame time: {deltaTime * 1000:F2} ms");
            ImGui.Text($"FPS: {1.0f / deltaTime:F1}");

            if (ImGui.Button("Click Me"))
                Console.WriteLine("Button clicked!");

            ImGui.ColorEdit3("Background Color", ref _backgroundColor);

            ImGui.End();
        }
    }

    private static void OnAppMenu()
    {
        if (ImGui.BeginMenu("File"))
        {
            if (ImGui.MenuItem("Exit"))
                ImGuiApp.Stop();

            ImGui.EndMenu();
        }

        if (ImGui.BeginMenu("Windows"))
        {
            ImGui.MenuItem("Demo Window", string.Empty, ref _showDemoWindow);
            ImGui.MenuItem("Custom Window", string.Empty, ref _showCustomWindow);
            ImGui.EndMenu();
        }
    }

    private static Vector3 _backgroundColor = new Vector3(0.45f, 0.55f, 0.60f);
}
```

## API Reference

### `ImGuiApp` Static Class

The main entry point for creating and managing ImGui applications.

#### Properties

| Name | Type | Description |
|------|------|-------------|
| `WindowState` | `ImGuiAppWindowState` | Gets the current state of the application window |
| `Invoker` | `Invoker` | Gets an instance to delegate tasks to the window thread |
| `IsFocused` | `bool` | Gets whether the application window is focused |
| `IsVisible` | `bool` | Gets whether the application window is visible |
| `IsIdle` | `bool` | Gets whether the application is currently idle |
| `ScaleFactor` | `float` | Gets the current DPI scale factor |
| `CompositorOwnsWindowGeometry` | `bool` | Gets whether the window manager, rather than the application, owns window position and size |
| `HdrDisplay` | `HdrDisplayInfo` | Gets what the window's screen can show: HDR or not, SDR white, peak and headroom (see [HDR Output](#hdr-output)) |
| `IsHdrOutputActive` | `bool` | Gets whether the window presents through the platform's HDR path |

#### Methods

| Name | Parameters | Return Type | Description |
|------|------------|-------------|-------------|
| `Start` | `ImGuiAppConfig config` | `void` | Starts the ImGui application with the provided configuration |
| `Stop` | | `void` | Stops the running application |
| `GetOrLoadTexture` | `AbsoluteFilePath path` | `ImGuiAppTextureInfo` | Loads a texture from file or returns cached texture info if already loaded |
| `TryGetTexture` | `AbsoluteFilePath path, out ImGuiAppTextureInfo textureInfo` | `bool` | Attempts to get a cached texture by path |
| `CreateTexture` | `ReadOnlySpan<byte> rgba, int width, int height` | `ImGuiAppTextureInfo` | Uploads a tightly packed RGBA8 buffer as a new texture owned by the caller; callable from any thread |
| `UpdateTexture` | `ImGuiAppTextureInfo textureInfo, ReadOnlySpan<byte> rgba, int width, int height` | `void` | Replaces a texture's pixels, in place when the size is unchanged; callable from any thread |
| `CreateTexture` | `ReadOnlySpan<byte> pixels, int width, int height, PixelLayout layout, int rowStride = 0` | `ImGuiAppTextureInfo` | As above, from BGRA, RGB, BGR or greyscale pixels, with optional row padding |
| `UpdateTexture` | `ImGuiAppTextureInfo textureInfo, ReadOnlySpan<byte> pixels, int width, int height, PixelLayout layout, int rowStride = 0` | `void` | As above, from BGRA, RGB, BGR or greyscale pixels, with optional row padding |
| `CreateTexture` | `ReadOnlySpan<Half> rgba, int width, int height` | `ImGuiAppTextureInfo` | Uploads half-float pixels encoded by `HdrEncoding`, which can hold values above white |
| `UpdateTexture` | `ImGuiAppTextureInfo textureInfo, ReadOnlySpan<Half> rgba, int width, int height` | `void` | Replaces a half-float texture's pixels |
| `SetTextureFilter` | `ImGuiAppTextureInfo textureInfo, TextureFilter filter` | `void` | Sets whether a texture is smoothed (`Smooth`, the default) or keeps sharp pixels (`PixelArt`) where it is enlarged; callable from any thread |
| `DeleteTexture` | `nint textureId` | `void` | Deletes a texture and frees its resources |
| `DeleteTexture` | `ImGuiAppTextureInfo textureInfo` | `void` | Deletes a texture and frees its resources (convenience overload) |
| `CleanupAllTextures` | | `void` | Cleans up all loaded textures |
| `SetWindowIcon` | `string iconPath` | `void` | Sets the window icon; on macOS this also updates the application dock icon |
| `EmsToPx` | `float ems` | `int` | Converts a value in ems to pixels based on current font size |
| `PtsToPx` | `int pts` | `int` | Converts a value in points to pixels based on current scale factor |
| `UseImageBytes` | `ImagePixels image, Action<byte[]> action` | `void` | Executes an action with temporary access to image bytes using pooled memory |
| `EnableExtensions` | `ImGuiAppExtensions extensions` | `ImGuiAppExtensions` | Turns on ImGuizmo, ImNodes or ImPlot after launch, adding to those `Extensions` set up; returns which of them are ready to draw with. Call on the render thread, between frames or in `OnRender` before drawing with the extension. Idempotent |

### `ImGuiAppConfig` Class

Configuration for the ImGui application.

#### Properties

| Name | Type | Default | Description |
|------|------|---------|-------------|
| `TestMode` | `bool` | `false` | Whether the application is running in test mode |
| `Title` | `string` | `"ImGuiApp"` | The window title |
| `IconPath` | `string` | `""` | The file path to the application window icon. On Windows it is applied again once the window is shown, because the taskbar button only picks up an icon that changes after the button exists |
| `InitialWindowState` | `ImGuiAppWindowState` | `new()` | The initial state of the application window |
| `WindowGeometry` | `WindowGeometryMode` | `Auto` | Who owns window position and size (see [Tiling window managers](#tiling-window-managers-and-wayland)) |
| `Fonts` | `Dictionary<string, byte[]>` | `[]` | Font name to font data mapping |
| `EnableUnicodeSupport` | `bool` | `true` | Whether to enable Unicode and emoji support |
| `SaveIniSettings` | `bool` | `true` | Whether ImGui should save window settings to imgui.ini |
| `Extensions` | `ImGuiAppExtensions` | `All` | Which of ImGuizmo, ImNodes and ImPlot are set up at launch. One left out costs nothing at startup and can be turned on later with `ImGuiApp.EnableExtensions` |
| `PerformanceSettings` | `ImGuiAppPerformanceSettings` | `new()` | Performance settings for throttled rendering |
| `HdrOutput` | `bool` | `false` | Present in HDR on an HDR screen, on Windows and macOS (see [HDR Output](#hdr-output)) |
| `OnStart` | `Action` | `() => { }` | Called when the application starts |
| `FrameWrapperFactory` | `Func<ScopedAction?>` | `() => null` | Factory for creating frame wrappers |
| `OnUpdate` | `Action<float>` | `(delta) => { }` | Called each frame before rendering (param: delta time) |
| `OnRender` | `Action<float>` | `(delta) => { }` | Called each frame for rendering (param: delta time) |
| `OnAppMenu` | `Action` | `() => { }` | Called each frame for rendering the application menu |
| `OnMoveOrResize` | `Action` | `() => { }` | Called when the application window is moved or resized |
| `OnFilesDropped` | `Action<string[], Vector2>?` | `null` | Called between frames when files are dropped onto the window from the file manager, with the paths and the position they were dropped at, in ImGui screen coordinates |

### `ImGuiAppPerformanceSettings` Class

Configuration for performance optimization and throttled rendering. Uses a sophisticated **PID controller with high-precision timing** to achieve accurate target frame rates while maintaining system resource efficiency. The system combines Thread.Sleep for coarse delays with spin-waiting for sub-millisecond precision, and automatically disables VSync to prevent interference with custom frame limiting.

#### Properties

| Name | Type | Default | Description |
|------|------|---------|-------------|
| `EnableThrottledRendering` | `bool` | `true` | Enables/disables throttled rendering feature |
| `FocusedFps` | `double` | `30.0` | Target frame rate when the window is focused and active |
| `UnfocusedFps` | `double` | `5.0` | Target frame rate when the window is unfocused |
| `IdleFps` | `double` | `10.0` | Target frame rate when the application is idle (no user input) |
| `NotVisibleFps` | `double` | `2.0` | Target frame rate when the window is not visible (minimized or hidden) |
| `EnableIdleDetection` | `bool` | `true` | Enables/disables idle detection based on user input |
| `IdleTimeoutSeconds` | `double` | `30.0` | Time in seconds without user input before considering the app idle |

#### Example Usage

```csharp
ImGuiApp.Start(new ImGuiAppConfig
{
    Title = "My Application",
    OnRender = OnRender,
    PerformanceSettings = new ImGuiAppPerformanceSettings
    {
        EnableThrottledRendering = true,
        FocusedFps = 60.0,           // Custom higher rate when focused
        UnfocusedFps = 15.0,         // Custom rate when unfocused
        IdleFps = 2.0,               // Custom very low rate when idle
        NotVisibleFps = 1.0,         // Custom ultra-low rate when minimized
        EnableIdleDetection = true,
        IdleTimeoutSeconds = 10.0    // Custom idle timeout
    }
    // PID controller uses optimized defaults: Kp=1.8, Ki=0.048, Kd=0.237
    // For fine-tuning, use Debug > Show Performance Monitor > Start Auto-Tuning
});
```

This feature automatically:
- Uses a **PID controller** with optimized defaults for highly accurate frame rate targeting
- Combines **Thread.Sleep** with **spin-waiting** for sub-millisecond timing precision
- Disables **VSync** automatically to prevent interference with custom frame limiting
- Detects when the window loses/gains focus and visibility state (minimized/hidden)
- Tracks user input (keyboard, mouse movement, clicks, scrolling) for idle detection
- Treats a running animation like recent input: a frame in which anything called `AnimationActivity.RequestActiveFrame()` (from `ktsu.ImGui.Probes`) keeps the application out of the idle rate, so a fling or a sliding panel doesn't stutter once the idle timeout passes. `Tween`, `Spring` and `InertialScroll` in `ktsu.ImGui.Widgets` request automatically while they move. It doesn't lift the unfocused or not-visible rates
- Evaluates all applicable throttling conditions and selects the lowest frame rate
- Saves significant CPU and GPU resources without affecting user experience
- Provides instant transitions between different performance states
- Uses conservative defaults: 30 FPS focused, 5 FPS unfocused, 10 FPS idle, 2 FPS not visible

The **PID controller** learns from timing errors and adapts to your system's characteristics, providing much more accurate frame rate control than simple sleep-based methods. The throttling system uses a "lowest wins" approach - if multiple conditions apply (e.g., unfocused + idle), the lowest frame rate is automatically selected for maximum resource savings.

### `FontAppearance` Class

A utility class for applying font styles using a using statement.

#### Constructors

| Constructor | Parameters | Description |
|-------------|------------|-------------|
| `FontAppearance` | `string fontName` | Creates a font appearance with the named font at default size |
| `FontAppearance` | `float fontSize` | Creates a font appearance with the default font at the specified size |
| `FontAppearance` | `string fontName, float fontSize` | Creates a font appearance with the named font at the specified size |

### `ImGuiAppWindowState` Class

Represents the state of the application window.

#### Properties

| Name | Type | Description |
|------|------|-------------|
| `Size` | `Vector2` | The size of the window |
| `Pos` | `Vector2` | The position of the window |
| `LayoutState` | `WindowLayoutState` | The layout state of the window: `Normal`, `Minimized`, `Maximized` or `Fullscreen` |

`WindowLayoutState` belongs to `ktsu.ImGui.App`, so saving and restoring whether the window was
maximized needs no reference to the windowing library behind ImGuiApp.

## Tiling window managers and Wayland

Under a tiling window manager (i3, sway, niri, Hyprland, dwm, …) or any Wayland session, the window
manager — not the client — decides where windows go and how big they are. A Wayland client cannot
even read its own position: the backend reports a placeholder. Applications that place and track
their own window in those environments end up fighting the tiler and persisting garbage geometry.

`ImGuiAppConfig.WindowGeometry` selects who is in charge:

| Value | Behavior |
|-------|-----------|
| `Auto` (default) | Detects Wayland sessions and known tiling window managers, and hands geometry to them; everything else keeps the application in charge |
| `Application` | The application places its own window: the requested position is honoured, off-screen windows are relocated, and the live position is recorded in `ImGuiApp.WindowState` |
| `Compositor` | The application never moves or resizes its own window, and never records the reported position |

```csharp
ImGuiApp.Start(new ImGuiAppConfig
{
    Title = "My App",
    // Override only if auto-detection is wrong for your setup
    WindowGeometry = WindowGeometryMode.Application,
});
```

## Debug Features

ImGuiApp includes comprehensive debug logging capabilities to help troubleshoot crashes and performance issues:

### Debug Logging

The application automatically creates debug logs on the desktop (`ImGuiApp_Debug.log`) when issues occur. These logs include:
- Window initialization steps
- OpenGL context creation
- Font loading progress  
- Error conditions and exceptions

### Built-in Menus

When using the `OnAppMenu` callback, ImGuiApp appends two menus of its own after yours:
- **Accessibility**: UI scale from 75% to 200%, through `ImGuiApp.SetGlobalScale`. The choice is not saved.
- **Debug**: Show ImGui Demo Window, Show ImGui Metrics Window, and Show Performance Monitor
  (real-time FPS graphs and throttling visualization).

An application that ships to users usually wants neither. `ImGuiAppConfig.BuiltInMenus` picks which
are shown, and defaults to `ImGuiAppMenus.All`:

```csharp
ImGuiApp.Start(new ImGuiAppConfig
{
    OnAppMenu = DrawMyMenus,
    BuiltInMenus = ImGuiAppMenus.None,
});
```

### Performance Monitoring

The core library includes a built-in performance monitor accessible via the debug menu. It provides:
- Real-time FPS tracking and visualization
- Throttling state monitoring (focused/unfocused/idle/not visible)
- Performance testing tips and interactive guidance
- Historical performance data graphing

Access it through: **Debug > Show Performance Monitor**

## Demo Application

Check out the included demo project to see a comprehensive working example:

1. Clone or download the repository
2. Open the solution in Visual Studio (or run dotnet build)
3. Start the ImGuiAppDemo project to see a feature-rich ImGui application
4. Explore the different tabs:
   - **Unicode & Emojis**: Test character rendering with extended Unicode support
   - **Widgets & Layout**: Comprehensive ImGui widget demonstrations
   - **Graphics & Plotting**: Custom drawing and data visualization examples
   - **Nerd Font Icons**: Browse and test various icon sets and glyphs
5. Use the debug menu to access additional features:
   - **Debug > Show Performance Monitor**: Real-time FPS graph showing PID controller performance with comprehensive auto-tuning capabilities
   - **Debug > Show ImGui Demo**: Official ImGui demo window
   - **Debug > Show ImGui Metrics**: ImGui internal metrics and debugging info

The **Performance Monitor** includes:
- **Live FPS graphs** that visualize frame rate changes as you focus/unfocus the window, let it go idle, or minimize it
- **PID Controller diagnostics** showing real-time proportional, integral, and derivative values
- **Comprehensive Auto-Tuning** with 3-phase optimization (Coarse, Fine, Precision phases)
- **Performance metrics** including Average Error, Max Error, Stability, and composite Score
- **Interactive tuning controls** to start/stop optimization and view detailed results

Perfect for seeing both the throttling system and PID controller work in real-time!

## Versioning

Check the [CHANGELOG.md](CHANGELOG.md) for detailed release notes and version changes.

## Support

If you encounter any issues or have questions, please [open an issue](https://github.com/ktsu-dev/ImGuiApp/issues).
## Acknowledgments

- [Dear ImGui](https://github.com/ocornut/imgui) - The immediate mode GUI library
- [Hexa.NET.ImGui](https://github.com/HexaEngine/Hexa.NET.ImGui) - .NET bindings for Dear ImGui, and for the ImGuizmo, ImNodes and ImPlot extensions this auto-detects (`Hexa.NET.ImGuizmo`, `Hexa.NET.ImNodes`, `Hexa.NET.ImPlot`, from the same project)
- [HexaGen](https://github.com/JunaMeinhold/HexaGen) - The generator and the `HexaGen.Runtime` those bindings are built on
- [Hexa.NET.SDL3](https://github.com/HexaEngine/Hexa.NET.SDL) - .NET bindings for SDL3 windowing and input
- [Hexa.NET.OpenGL](https://github.com/HexaEngine/Hexa.NET.OpenGL) - .NET bindings for OpenGL
- [ktsu.Invoker](https://github.com/ktsu-dev/Invoker) - Marshals work onto the render thread
- [ktsu.ScopedAction](https://github.com/ktsu-dev/ScopedAction) - The RAII scope type behind the scoped helpers
- [ktsu.Semantics](https://github.com/ktsu-dev/Semantics) - Type-safe path and string types used across the configuration surface
- All contributors and the .NET community for their support

## Contributing

Contributions are welcome! For feature requests, bug reports, or questions, please open an issue on the GitHub repository. If you would like to contribute code, please open a pull request with your changes.

If you are new to the repository, the usual flow is:

1. Fork the repository
2. Create your feature branch (`git checkout -b feature/amazing-feature`)
3. Commit your changes (`git commit -m 'Add some amazing feature'`)
4. Push to the branch (`git push origin feature/amazing-feature`)
5. Open a Pull Request

Please make sure to update tests as appropriate and adhere to the existing coding style.

## License

ImGui.App is licensed under the MIT License. See [LICENSE.md](https://github.com/ktsu-dev/ImGuiApp/blob/main/LICENSE.md) for more information.

