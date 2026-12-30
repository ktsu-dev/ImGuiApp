# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build Commands

```bash
dotnet restore                                    # Restore dependencies
dotnet build                                      # Build solution
dotnet test                                       # Run all tests
dotnet test --filter "FullyQualifiedName~Name"   # Run specific test
dotnet run --project examples/ImGuiAppDemo        # Run main demo
dotnet run --project examples/ImGuiWidgetsDemo    # Run widgets demo
dotnet run --project examples/ImGuiStylerDemo     # Run styler demo
dotnet run --project examples/ImGuiPopupsDemo     # Run popups demo
dotnet build -c Release                           # Build release configuration
dotnet run -c Release --project tools/WidgetGallery  # Render widget gallery and theme preview images into docs/gallery
```

## Project Structure

This is the **ktsu ImGui Suite**, a collection of .NET libraries for building Dear ImGui applications. The solution (`ImGui.sln`) uses:

- **ktsu.Sdk** - Custom SDK providing shared build configuration
- **MSTest.Sdk** - Test project SDK with Microsoft Testing Platform
- Multi-targeting: `net10.0;net9.0;net8.0` for libraries, `net10.0` for tests

### Libraries

- **ImGui.App** (`ktsu.ImGui.App`) - Application foundation with windowing, rendering, font/texture management, PID frame limiting, DPI awareness. Image decoding comes from `ktsu.Imaging`, a sibling project with no third-party imaging dependency; see [Image decoding](#image-decoding) below.
- **ImGui.Widgets** (`ktsu.ImGui.Widgets`) - Custom UI components, grouped as the README's feature list groups them: input and controls (`Switch`, `SegmentedControl`, `Stepper`, `TimecodeField` over the ImGui-free `Timecode`/`TimecodeRate`, `ValueSlider` (a fill-to-value slider with the number readable in the middle, `ValueSliderOptions` for format, prefix, unit, bipolar fill, logarithmic scale and reset value, the arithmetic in the ImGui-free `ValueSliderState`), `RangeSlider`, `ChannelFader`/`FaderTaper`, `XYPad`, `ColorEdit`/`ColorPicker`/`ColorButton` (linear storage, sRGB display), `ColorWheel`/`LiftGammaGain`, `Knob`/`KnobWithDrag`, `Rating`, `Chip`/`ChipGroup`, `PinInput`, `SearchBox`/`SearchBoxRanked`, `Combo`, `StepGrid`, `PianoKeyboard` over a caller-owned `PianoKeyboardLayout`, `TransportScrubber`); display and status (`Avatar`, `Badge`/`BadgeDot`, `ColorIndicator`, `Icon`, `Text`, `Image`, `PageIndicator`); progress and loading (`RadialProgressBar` with `RadialCountdown`/`RadialCountUp`, `SkeletonLine`/`SkeletonRect`/`SkeletonCircle`); data and signals (`Histogram`, `FrameTimeGraph` over a caller-owned `FrameTimeHistory`, `HandleTrack`, `CurveTrack`, `DbMeter`, `GainReductionMeter`, `CorrelationMeter`/`StereoMetersState`, `Goniometer`, `Scope`, `Waveform` (zoomable over a caller-owned `TimelineView` and a `WaveformPeakSource`/`WaveformPeakCache`), `SpectrumAnalyzer` over a caller-owned `SpectrumAnalyzerState`, `EnvelopeEditor` over an `Envelope`, `ParametricEq` over `EqBand`s with `EqResponse` for the RBJ biquad response, `LogView` (a virtualized console of `LogEntry` rows with a filter, level toggles, repeat collapsing, auto-follow, selection and copy, indexed incrementally by a caller-owned `LogViewState`, which also holds the widget's per-view bookkeeping so nothing is keyed by ImGui id), and image and colour (`LevelsControl` over a caller-owned `LevelsAdjustment`, `AssetBrowser` over a caller-owned `AssetBrowserState`, whose `Apply` is the transfer function the widget draws, `GradientEditor` over a caller-owned list of `GradientStop`, with `SampleGradient` as the evaluator the bar `Toolbar`/`ToolbarSeparator` with `ToolbarButton`/`ToolbarToggleButton` (glyph and label in one frame, `ToolbarButtonLayout` picking leading, above-and-centred, glyph-only or label-only, the arithmetic in the ImGui-free `ToolbarGeometry`; `GlyphSize` on the toolbar or a button draws icons at their own pixel size beside normal-size labels), is drawn with, `SwatchPalette`, `ImageCompare`, `CropOverlay` over an `ImageCanvas` (guides from `CropGuide`, chosen through `CropOverlayOptions`), `TransformBox` (a rectangle with handles in its own frame drawn through a caller's `Matrix3x2`, which moves, resizes and scales it, and skews it on a Ctrl-dragged edge when `TransformBoxOptions.Skew` is on, and moves a Ctrl+Shift-dragged corner alone into a `TransformBoxQuad` when `TransformBoxOptions.Distort` is on, with the hit-testing and drag rules in the ImGui-free `TransformBoxState`), `PixelLoupe` beside an `ImageCanvas`, `Viewport3D` (a 3D view through the host's `IRenderer3D` under a caller-owned `Viewport3DState` orbit camera; see [Viewport3D](#viewport3d))); the `LogFrequencyAxis` both share); layout and containers (`DividerContainer`/`DividerZone`, `Grid`, `TabPanel`, `Card`, `Tree`, `ReorderableTree` (rows the caller draws, dragged to reorder and re-parent; reports a `ReorderableTreeMove` whose index counts the parent's children before the move, resolved by the ImGui-free `ReorderableTreeState`), `ImageCanvas`, `PropertyGrid`, `OverlayHost`/`OverlayLayer`, `ScopedDisable`, `ScopedId`); mobile and navigation (`SwipeableListItem`, `Carousel`, `PickerWheel`, `TimePicker`, `PullToRefresh`, `LongPressMenu`, `FloatingActionButton`/`SpeedDial`, `BottomNavigationBar` (which can drive a `TabPanel` whose `ShowTabStrip` is off), `AppBar`, `ExpandableListItem`/`Accordion`, `InfiniteList`, `StickyHeaderList`, and the overlays `Toaster`, `ActionSheet`, `BottomSheet`, `NavigationDrawer`, `SearchOverlay` and `Tutorial` (coach marks over `CoachMarkStep`s), each an object over an `OverlayHost` the caller renders after the window, opening and closing through the internal `OverlayTransition`, its full-window surface from the internal `OverlaySurface`; each with its arithmetic in an ImGui-free `<Widget>State` class); and motion and gestures (`Tween`, `Spring`, `Easing`, `InertialScroll`, `GestureDetector`/`GestureMachine`). Also thin adapters delegating to `Hexa.NET.ImGui.Widgets`: `Spinner`, `BufferingBar`, `HorizontalSplitter`/`VerticalSplitter`, `ToggleSwitch`/`ToggleButton`/`TransparentButton`/`InlineButton`, `IconTreeNode`, `EnumCombo`, `TextCenteredV`/`TextCenteredH`/`TextCenteredVH`, `ImageCenteredV`/`ImageCenteredH`/`ImageCenteredVH`/`ImageScaleTo`, `Tooltip`, `Breadcrumb`, `DatePicker`/`YearPicker`, `FlameGraph`, `FileTreeView`, `OpenFileDialog`/`SaveFileDialog`/`OpenFolderDialog`, `RenameDialog`, `DialogMessageBox`/`ShowMessageBox`, `DockedWindow`. Seven of these look like duplicates of an existing ktsu widget; most are not, and the two that are have a recommended survivor — see [Hexa-backed vs ktsu widgets](#hexa-backed-vs-ktsu-widgets) below for the pair-by-pair verdict. `DatePicker` and `FileTreeView` need a Material Icons font registered via `FontHelper.AddCustomFont(io, data, size, FontHelper.GetMaterialIconRanges(), mergeWithPrevious: true)` (not `ImGuiAppConfig.Fonts`, which applies the Nerd Font mapping); see `examples/ImGuiAppDemo`. `YearPicker` needs no icon font. `OpenFileDialog`, `SaveFileDialog` and `OpenFolderDialog` need the same Material Icons font, for their toolbar, breadcrumb and file-tree glyphs; `RenameDialog`, `DialogMessageBox` and `ShowMessageBox` need none. `DockedWindow` composes Hexa's `ImWindow` internally rather than inheriting it — subclass it, override `Title` and `DrawContent()`, then call `Show()`/`Close()`. All of the dialogs and `DockedWindow` require a per-frame deferred-drawing pump; see [Deferred Drawing](#deferred-drawing-dialogs-and-docked-windows) below. Also includes callback-driven editors: `Sequencer`, `SequenceSource`, `CurveEditor`, `CurveSource`, `CurveData`, `BezierEditor`. Unlike the dialogs above, none of these need a deferred-drawing pump; see [Callback-driven editors](#callback-driven-editors) below.
- **ImGui.Rendering** (`ktsu.ImGui.Rendering`) - The backend-agnostic 3D contract (`IRenderer3D`, `Vertex3D`, `DrawState3D`, `DepthMode`/`CullMode`/`BlendMode`/`PrimitiveTopology`) and `Renderer3DHost`, where a library that cannot reference `ImGui.App` finds the host's renderer. No dependencies. Referenced by `ImGui.App` (which implements it and installs the resolver) and `ImGui.Widgets` (whose `Viewport3D` draws through it). See [Backend-agnostic 3D](#backend-agnostic-3d)
- **ImGui.Popups** (`ktsu.ImGui.Popups`) - Modal dialogs: MessageOK, Prompt, InputString/Int/Float, FilesystemBrowser, SearchableList. `Prompt.Open` takes `PromptButton`s (per-button probe name, at most one `IsCancel`) and an optional `PromptCheckbox` read through `Checked`; actions run after the popup ends, and a prompt closed without an answer (Escape, its close button, or ImGui closing it because another popup opened at the same level) runs the cancel button's action once. `FilesystemBrowser.ConfirmOverwrite` (off by default) asks before a save picks an existing file, probed as `filesystem-browser/overwrite/replace` and `/cancel`. Every `Modal` centres itself each time it appears, and only the topmost acts on Escape, so Escape on a modal drawn inside another closes just that one. The save box keeps its text as typed and reports a name holding a folder separator when Save is pressed. `SearchableList` highlights the best match while a term is typed, and Enter and OK take that row; Enter does nothing when nothing matches. `FilesystemBrowser` has back/forward/up, clickable breadcrumbs that turn into a path box, search, a sidebar of `Places`, standard folders, `RecentFolders` and drives, a sortable name/size/modified table or a thumbnail grid (`View`), hidden files and New Folder; thumbnails come from the host's `ThumbnailResolver` (`FilesystemBrowserThumbnail`, called per visible tile per frame, so it must be a cache lookup). Its ImGui-free rules (`FilesystemListing`, `FilesystemBrowserHistory`, `PathCrumbs`, `FilesystemPlaces`) live under `ImGui.Popups/FilesystemBrowsing/`. Row probes are the entry's name (folders with a trailing separator), unchanged since before the redesign; the controls are `back`, `forward`, `up`, `refresh`, `crumb/{depth}`, `path`, `search`, `place/{name}`, `recent/{name}`, `drive/{drive}`, `preview`, `empty`, `summary`, `hidden`, `view/list`, `view/thumbnails`, `thumbnail-size`, `new-folder`, `filename`, `confirm` and `cancel`, all under `filesystem-browser/`
- **ImGui.Color** (`ktsu.ImGui.Color`) - Bridge between `ktsu.Semantics.Color` and ImGui. Colors are held as the semantic `Color` (linear) and `Srgb` types and converted only at the ImGui seam: `ColorImGuiExtensions` (`ToImColor`/`FromImColor`, `ToImGuiVector4`, `ToImGuiU32`, `ToImGuiU32Styled`) and `SrgbImGuiExtensions` (`Srgb` → `ImColor`/`ImGuiVector4`/`ImU32`, packed directly with no linear round-trip). The `ImColor` and `Srgb` `ToImGuiU32` apply the global style alpha like `ImGui.GetColorU32`; the linear `Color.ToImGuiU32` is a pure pack matching `ColorConvertFloat4ToU32`. Anything drawing a `Color` into a draw list uses `Color.ToImGuiU32Styled` instead, which applies the style alpha, so the fill dims inside `BeginDisabled`/`ScopedDisable` (#672). `ImColor` extension operations: adjustments (lighten/darken, saturate/desaturate, hue offset, grayscale, invert, alpha), analysis (relative luminance, contrast ratio, perceptual distance), and contrast heuristics (`MostReadableTextColor`, `AdjustForSufficientContrast`). All color math delegates to `ktsu.Semantics.Color`. (There is no `ImColor` factory class — construct via `Color`/`Srgb` and convert.)
- **ImGui.Styler** (`ktsu.ImGui.Styler`) - Theming system with 50+ built-in themes, scoped styling, Button.Alignment, Text.Color semantic colors, Indent utilities, Alignment helpers, theme-aware color palette (`Palette`, e.g. `Palette.Basic.Red`, `Palette.Semantic.Error`), and interactive theme browser. Color construction and manipulation live in `ImGui.Color`.
- **NodeGraph** (`ktsu.NodeGraph`) - UI-agnostic attribute-based node graph metadata: `[Node]`, `[InputPin]`, `[OutputPin]`, `[NodeExecute]`, `[NodeBehavior]`, pin type utilities
- **Imaging** (`ktsu.Imaging`) - ImGui-free image library with no dependencies: `ImageDecoder` (PNG, JPEG, BMP, TGA, sniffed from the bytes) into `ImagePixels`, a straight-alpha RGBA8 buffer with `GetPixel`/`SetPixel`, `GetRow`, `Fill`, `Crop`, `CropToSquare`, `Pad` (centred, unscaled) and `Resize` (Lanczos-3); `PngEncoder` with `PngEncoderOptions` (`CompressionLevel`, `ClearTransparentPixels`); and `PixelConverter`/`PixelLayout` for caller buffers in other layouts. `ImGui.App` references it for textures, window icons and the image clipboard, and ktsu tools use it in place of `SixLabors.ImageSharp`. See [Image decoding](#image-decoding)
- **ForceDirectedLayout** (`ktsu.ForceDirectedLayout`) - Renderer-agnostic graph layout simulation, with no UI dependency and no runtime package dependencies. Bodies repel across the clear space between their bounding boxes (not between their centres — see [Layout benchmarking](#layout-benchmarking)), edges pull like springs between the pins they actually attach at, gravity holds the graph together, edges are pulled towards horizontal, an overlap pass separates any boxes left drawn over one another, and a recentring pass slides the whole arrangement so its drawn box sits on the world origin (see [Placement is not cohesion](#placement-is-not-cohesion)). Three surfaces over one `LayoutCore`: a generic facade over your own types, an id-based `ForceLayout` for bulk POD submission, and the flat core. Also published as a Native AOT shared library with a C ABI. `ImGui.NodeEditor` is one consumer.
- **ImGui.NodeEditor** (`ktsu.ImGui.NodeEditor`) - ImNodes-based visual node editor with `NodeEditorEngine`, `AttributeBasedNodeFactory`, physics-based layout, `NodeEditorRenderer`, `NodeEditorInputHandler`. `PhysicsSettingsPanel.Draw(ref PhysicsSettings)` draws every layout setting grouped by force and captioned, and `DrawDiagnostics(engine)` the live energy and settled state, so a consuming application gets the whole tuning surface rather than reimplementing a subset of it. ImNodes has no zoom of its own, so `NodeEditorRenderer.Zoom` supplies one and `FitToView` centres a graph and picks the zoom it fits at; `NodeEditorHistory` makes every edit undoable over `ktsu.UndoRedo`, `NodeEditorInputHandler` can take its keys from a `ktsu.Keybinding` keymap (`NodeEditorCommands`), `NodeEditorRenderer.SnapToGrid` snaps dragged nodes to the drawn grid, and `CommentBox`es label regions drawn behind the nodes and carry their contents when dragged — see [Undo, snapping and comment boxes](#undo-snapping-and-comment-boxes); the engine's positions and sizes stay at their own scale throughout, since that is the space the layout's lengths are measured in. Hovering is answered by the renderer: `HighlightLinksOnNodeHover` (on) colours the links meeting the hovered node, `HighlightDownstreamOnNodeHover` (off) also colours everything that node's value reaches, and `DrawHoveredLinkOnTop` (on) redraws the hovered link over the nodes ImNodes drew on top of it. See [Hover highlighting](#hover-highlighting) below. A pinned node (`Node.IsPinned`, set with `SetNodePinned` or as one undo step with `NodeEditorHistory.SetNodesPinned`) is held still by the layout while still pushing and pulling the others, and the renderer outlines it in `PinnedNodeColor` (ImNodes' pin colour when null). How many links a pin accepts is the pin's own business: `Pin.AllowsMultipleConnections` defaults to many for an output and one for an input, `[InputPin(AllowMultipleConnections = true)]` / `[OutputPin(AllowMultipleConnections = false)]` override it through the factory, and `NodeEditorEngine.SetPinAllowsMultipleConnections` sets it directly. `GetOutgoingLinks`, `GetIncomingLinks`, `GetDownstream` and `GetUpstream` walk the graph. A node's parameters are editable, not only its pins' connections: `Pin.DataType` carries the .NET type a pin was declared with (null for an untyped pin, which is what the plain-name `CreateNode` overloads still produce), and `PinValueStore` holds a value per pin id, seeded from a `PinSpec.DefaultValue` when `NodeEditorEngine.CreateNodeFromSpecs(Vector2, string, IReadOnlyList<PinSpec>, IReadOnlyList<PinSpec>)` creates the node (`PinSpec` is `(Name, DataType, DefaultValue, AllowMultipleConnections)`). That method is deliberately not a third `CreateNode` overload: a `CreateNode` taking `IReadOnlyList<PinSpec>` is ambiguous against the existing `List<string>` overload for a `[]` collection-expression argument, which broke the build. `PinValueKinds.Classify(Type?)` is the single classifier both editing surfaces consult (`Boolean`, `Int32`, `Single`, `Double`, `String`, `Vector2`, `Vector3`, `Enum`, `Int64`, or `Unsupported`; `Int64` is last so the shipped members keep their values, and since Dear ImGui has no `InputLong` a `long` goes through `DragScalar`/`InputScalar` with `ImGuiDataType.S64`), so a type has an editor on both surfaces or neither, never one and not the other. The two surfaces: `NodeEditorRenderer` draws one inline, on an unconnected input pin's own row, gated on `DrawInlinePinEditors` (on by default) and `InlineEditorWidth`; and `NodeInspectorPanel.Draw(engine, nodeId)` draws every input pin of one node as a `ktsu.ImGui.Widgets.PropertyGrid`, disabled where a pin is connected or unsupported rather than omitted, so the panel never shows less than the node has. The renderer also reports `SelectedNodeIds`, read back from ImNodes the same way hover state is, which is what a host hands to `NodeInspectorPanel` for "inspect whatever is selected." A parameter has exactly one home, and `GetPinValue`/`SetPinValue`/`ResetPinValue` reach it whichever that is. `AttributeBasedNodeFactory.CreateNode` constructs the declared type once per node (recorded as a `NodeBinding(NodeId, Definition, Instance)`, read back with `GetBinding`, `GetNodeDefinition(int)` and `TryGetNodeInstance`) and registers a `PinValueAccessor(Func<object?> Get, Func<object?, bool> Set)` for each input pin backed by a writable property or field, so for those pins **the instance is the value** and an inline editor, an inspector row and `PinDefinition.GetValue` cannot disagree. Everything else falls back to `PinValueStore`: a method node (whose receiver arrives over its `Instance` input pin), a type with no parameterless constructor, a constructor or method parameter pin, an output pin, and any node built through the plain-name `CreateNode` overloads. `SetPinValue` type-checks against the pin's `DataType` first either way, so a refused value reaches neither home; `ResetPinValue` writes the seeded default back through the accessor; and `RemoveNode`/`Clear` unbind. See [Where a value lives](#editing-node-parameters) in the library's README. The engine learns nothing about reflection, `PinDefinition` or `ktsu.NodeGraph` — it holds delegates, and `BindPinValue`/`UnbindPinValue` are public, so a host with its own model can bind its own. One shared coercion (`PinValueStore.Coerce(Type?, object?)`) brings a declared default in line with the pin's type on both paths, so `[InputPin("X", DefaultValue = 50)]` on a `double` means `50.0` wherever it is read; a default that cannot convert at all leaves the member's own initializer standing.
- **ImGui.Monsoon** (`ktsu.ImGui.Monsoon`) - Neon-noir theme and widgets, a sibling of Bulkhead and Phosphor: `MonsoonTheme.Apply()`/`Scoped()`, `MonsoonPalette`, and `MonsoonWidgets` (`GlassPanel` with rain on the glass, `NeonText`, `GlitchText`, `NeonSign`, `DataReadout`, `SegmentedBar`, `StatusLamp`, `NeonButton`, `ScanGrid`, `HexStream`). Katakana are drawn as hand-authored vector strokes (`Effects/KatakanaGlyphs`), so signs and panel titles need no CJK font; kanji and hiragana still need one. `MonsoonEffects.Motion` is `Full`, `Reduced` (no flicker or glitch, for people sensitive to flashing) or `None` (time held at zero, so frames are identical for tests and screenshots). No franchise names or assets.
- **ImGui.Markdown** (`ktsu.ImGui.Markdown`) - CommonMark markdown renderer built on Markdig (pipe tables, task lists, autolinks), layered on `ImGui.Color` only, with no dependency on `ImGui.App`. Static `ImGuiMarkdown.Render(string, MarkdownConfig?)` parses with an internal source-keyed cache; `MarkdownDocument` parses once for hot render paths. `MarkdownConfig` exposes `FontResolver`, `OnLinkClicked`, `ImageResolver`, `HeadingScales`, `WrapWidth`, `ListIndentPixels`, `ParagraphSpacingPixels`, and `LinkColor`. Heading sizes derive from the live font size, so DPI and `ImGuiApp.GlobalScale` are respected automatically. Bold/italic use real glyphs when the host app registers named font variants via `FontResolver`, otherwise faux styling (faux-bold double-draw, faux-italic renders upright). Fenced and indented code blocks go to `MarkdownConfig.CodeBlockRenderer` (`Action<string?, string>?` — the fence's info string and the block text) when one is supplied, which takes over drawing *and* reserving the block's layout space; `ImGui.SyntaxHighlighting` plugs into it, and neither library references the other. Pipe-table columns honour their `:-:`/`--:` alignment markers (`InlineLayout.AlignmentOffset` places each wrapped line), and the built-in code block scrolls sideways in a child window (`##mdcode` under the block's source offset) instead of spilling past its panel. v1 has no built-in code-block syntax highlighting, no async remote image download, and renders HTML as escaped text.
- **ImGui.Bulkhead** (`ktsu.ImGui.Bulkhead`) - An LCARS-inspired theme and widgets. `BulkheadStyle.Apply`/`Scope` (a `BulkheadStyleScope`), `BulkheadTheme` (an `ISemanticTheme`), `BulkheadPalette`, and on `ImGuiBulkhead`: `Bar`, `Button`, `Toggle`, `Elbow`, `Header`, `Gauge` and `Panel` (a `BulkheadPanel` scope whose `Sidebar()`/`Content()` return `BulkheadPanelRegion` scopes; every Begin/End pair is a `ScopedAction`), all drawn on the window draw list and marked for probes. The arithmetic is in the internal, ImGui-free `BulkheadDraw` and `PanelLayout`. Keep trademarked names out of type names, package ids and assets; "LCARS-inspired" in prose is fine. `examples/ImGuiBulkheadDemo` draws straight into ImGuiApp's own full-viewport window (a second full-screen window would sit behind it), and `tests/ImGui.Bulkhead.UITests` covers the geometry, each widget and the demo
- **SyntaxHighlighting** (`ktsu.SyntaxHighlighting`) - Renderer-agnostic tokenizing: no ImGui, no graphics API, no third-party parser, so it can move to its own repository unchanged. `SyntaxHighlighter.Highlight(code, language, tabWidth)` returns the classified `HighlightedLine`/`HighlightedToken` runs; `SyntaxHighlighter.HighlightCached` goes through a bounded cache keyed by source, language and tab width; `HighlightedCode` tokenizes once for hot render paths. Languages are data (`LanguageDefinition`: line/block comment, string, keyword, type, constant, operator, identifier and embedded-language rules) held in `LanguageRegistry`, which resolves names and aliases case-insensitively and falls back to plain text for unknown names rather than throwing. Fifteen built-ins in `BuiltInLanguages`: text, csharp, c, cpp, javascript, typescript, python, json, yaml, xml, html, css, sql, shell, lua. Two tokenizers back them — the general `CodeTokenizer`, and `MarkupTokenizer` for definitions with `IsMarkup` (XML/HTML), which classify structurally rather than by keyword. `SyntaxTheme` holds one `ktsu.Semantics.Color.Color` per `TokenKind`, with `Dark`/`Light` built in and `Background`/`Plain`/`LineNumber` left unset for the host to fill. Comments and strings are searched for an embedded language; see [Embedded languages](#embedded-languages) below. Highlighting is lexical.
- **ImGui.SyntaxHighlighting** (`ktsu.ImGui.SyntaxHighlighting`) - The Dear ImGui drawing layer over `ktsu.SyntaxHighlighting`, layered on `ImGui.Color` only, with no dependency on `ImGui.App`. Static `ImGuiSyntaxHighlighting.Render(code, language, SyntaxHighlightConfig?)` tokenizes through the shared cache and draws; `Render(HighlightedCode, config)` draws pre-tokenized code, and `HighlightedCodeExtensions` re-adds `code.Render(config)` as an extension since the tokenized type itself knows nothing about ImGui. `Highlight` forwards to `SyntaxHighlighter.Highlight`. Leaving `SyntaxHighlightConfig.Theme` null picks between `SyntaxTheme.Dark`/`Light` per frame from the window background's luminance, and unset `Background`/`Plain`/`LineNumber` come from `FrameBg`/`Text`/`TextDisabled`. Code is never wrapped: a block is as wide as its longest line (measured once per block and font), so a horizontally scrolling child reaches its end, and only the lines inside the clip rectangle are laid out each frame. There is no scrolling of its own, selection or editing. `ImGui.Markdown`'s `CodeBlockRenderer` plugs into this, and neither library references the other.
- **ImGui.Sortie** (`ktsu.ImGui.Sortie`) - A command-room theme and widget set in orange and red on black: `EmergencyBanner`, `Countdown`, `SyncGauge`, `HexGrid` (over a caller's `HexCell` → `SortieLamp` dictionary), `Panel` (a `ScopedAction` scope, used in `using`), `StatusLamp`, `Readout`, `PatternMonitor`, `HeavyText` and `Button`, all on `ImGuiSortie`. `SortieStyle.Apply(SortieCondition)` sets the ImGui style for standby or emergency and `SortieStyle.Scope` overrides it for a block; every widget reads `SortieStyle.Palette`, so one call recolours the screen. `SortieTheme` is the standby palette as an `ISemanticTheme`. Heavy lettering is the current font squeezed horizontally and over-struck, so no font ships. An original homage: keep franchise names, logos, fonts and artwork out of code, docs and assets.
- **ImGui.Phosphor** (`ktsu.ImGui.Phosphor`) - Retro CRT theme and widgets inspired by late-70s science-fiction ship computers; an original homage, so no franchise names, fonts or artwork in code, docs or package names. `PhosphorStyle.Apply(PhosphorTint)` installs the green or amber theme and `PhosphorStyle.Scope` draws a region in the other tint; `PhosphorPalette.For` gives the five shades (`PhosphorShade`). Widgets on `ImGuiPhosphor`: `Frame` (a `ScopedAction` panel, disposed to close, with `IsVisible`; like `PhosphorStyle.Scope`, there is no Begin/End pair), `Button`, `StatusLight`, `SegmentBar`, `GlowText`, `Readout`, `AlertBanner`, `Oscilloscope`, `RadarSweep` (over `RadarContact`s), `VectorGrid`, and `CrtOverlay` (scanlines, vignette, optional flicker via `CrtOptions`; call it last). `PhosphorTerminal` types queued lines behind a block cursor, with its timing in `Advance`/`VisibleLines` so tests need no frames. Sizes follow `PhosphorDraw.Resolve`: zero takes the default, a negative height fills what is left. Animated widgets request active frames; `CrtOverlay` with `Flicker` at zero does not.

### Examples

- `examples/ImGuiAppDemo/` - Main application demo
- `examples/ImGuiWidgetsDemo/` - Widget showcase
- `examples/ImGuiStylerDemo/` - Theme gallery
- `examples/ImGuiPopupsDemo/` - Popup demonstrations
- `examples/ImGuiMarkdownDemo/` - Markdown rendering demo
- `examples/ImGuiMonsoonDemo/` - Neon-noir operator console showing every Monsoon widget
- `examples/ImGuiPhosphorDemo/` - One ship's-console screen showing every Phosphor widget, with tint and CRT toggles
- `examples/ImGuiSyntaxHighlightingDemo/` - Syntax highlighting demo, including markdown code blocks routed through the highlighter
- `examples/ImGuiSortieDemo/` - Every `ktsu.ImGui.Sortie` widget on one command-room screen, with buttons that raise and stand down the emergency

### Tools

- `tools/WidgetGallery/` - Renders every widget in `ktsu.ImGui.Widgets` headlessly, one tile per
  widget, and composites them into captioned gallery images under `docs/gallery/`. Tiles live in
  `Catalog/`, one file per README feature group; `--check` fails when an `ImGuiWidgets` member has no
  tile, so **a new widget needs a gallery entry as well as a demo and an isolation suite**. It also
  renders one preview per built-in `ImGui.Styler` theme into `docs/gallery/themes/` and a sheet of
  them, `docs/gallery/themes.png` (`--themes` renders only those), and a screen of each themed widget
  package into `docs/gallery/looks/` (`--looks`): the Sortie, Phosphor and Monsoon demos through their
  `BuildConfig`, and a Bulkhead panel of its own. See its README for cropping, fonts and dialog cleanup.

### Tests

- `tests/ImGui.App.Tests/` - App framework tests with mock OpenGL provider, plus the image clipboard.
  It links `tests/Imaging.Tests/TestImageBuilder.cs` for the clipboard's BMP and PNG fixtures.
- `tests/Imaging.Tests/` - The PNG, JPEG, BMP and TGA decoders, the resampler, the pixel operations,
  `PixelConverter` and `PngEncoder`. `TestImageBuilder` encodes PNG, BMP and TGA files in memory so the
  decoders can be driven over their whole feature matrix without binary fixtures; the JPEG cases, which
  need a real encoder, are small base64 constants in `JpegDecoderTests`.
- `tests/ForceDirectedLayout.Tests/` - The layout simulation: per-force unit tests, the overlap pass,
  repulsion, and `Bench/` — the benchmark harness every layout claim is measured with. See
  [Layout benchmarking](#layout-benchmarking) below.
- `tests/NodeGraph.Tests/` - Node graph attribute and type utility tests
- `tests/ImGui.NodeEditor.Tests/` - Engine, factory and rendering tests for the node editor. The
  engine and factory ones need no context; `NodeRenderingTests`, `ZoomTests` and
  `HoverHighlightTests` drive real frames through `ImGuiAppHarness`, since zoom and hover are made
  of what the renderer writes into ImNodes and reads back out, and neither exists without drawing.
  `NodeEditorHistoryTests` and `CommentBoxTests` cover undo/redo and comment boxes against the
  engine alone; `NodeEditorGestureTests` drives drags, snapping, the undo keys, a keymap and the
  comment box gestures through real frames.
  `PinValueBindingTests` covers the seam between the two homes a parameter can have, and
  `InlinePinEditorKindTests`/`NodeInspectorPanelKindTests` drive one test per `PinValueKind` on each
  editing surface, which is what turns "a type has an editor on both surfaces or on neither" into
  something the suite checks
- `tests/<Demo>.UITests/` - One headless UI test project per example, driving the demo's real
  `BuildConfig()` through `ImGuiAppHarness`: `ImGuiAppDemo.UITests`, `ImGuiWidgetsDemo.UITests`,
  `ImGuiStylerDemo.UITests`, `ImGuiPopupsDemo.UITests`, `ImGuiMarkdownDemo.UITests`,
  `ImGuiSyntaxHighlightingDemo.UITests`, `ImGuiMonsoonDemo.UITests`, `ImGuiSortieDemo.UITests` (which writes standby and emergency screenshots when `IMGUI_SORTIE_SHOTS` names a folder), and `ImGuiPhosphorDemo.UITests` (which also
  covers `PhosphorTerminal` and writes screenshots when `IMGUI_PHOSPHOR_SHOTS` names a folder). See
  [Demo UI tests](#demo-ui-tests) below.
- `tests/ImGui.Widgets.UITests/` - One headless UI test class per widget, each driving that widget
  alone with nothing else on screen. See [Widget UI tests](#widget-ui-tests) below.
- `tests/WidgetGallery.UITests/` - Runs `tools/WidgetGallery` end to end into a temporary folder:
  `--check`, argument parsing, `--only`, and a full render asserting every tile and composite is
  written, so a tile that throws or asserts natively fails here rather than at the next regeneration.
- `tests/ImGui.Monsoon.Tests/` - Monsoon's effects (katakana layout, flicker, glitch, rain, segments), palette and theme
- `tests/SyntaxHighlighting.Tests/` - Tokenizer, line-splitter, registry, embedded-language, theme and
  cache tests. These are pure unit tests against `ktsu.SyntaxHighlighting`, which has no ImGui
  dependency at all; the ImGui drawing layer is covered by `ImGuiSyntaxHighlightingDemo.UITests`.

### Key Files

- `ImGui.App/ImGuiApp.cs` - Main static entry point (`ImGuiApp.Start()`, `ImGuiApp.Stop()`)
- `ImGui.App/ImGuiAppConfig.cs` - Application configuration record
- `ImGui.App/PidFrameLimiter.cs` - PID-controlled frame rate limiter with auto-tuning
- `ImGui.App/FontMemoryGuard.cs` - GPU memory management for font atlases
- `ImGui.App/FontHelper.cs` - Unicode, emoji, and Nerd Font character range support
- `ImGui.App/ForceDpiAware.cs` - Multi-platform DPI detection
- `ImGui.App/WindowingEnvironment.cs` - Wayland / tiling window manager detection driving `ImGuiAppConfig.WindowGeometry`
- `ImGui.App/ImGuiExtensionManager.cs` - Detection of ImGuizmo, ImNodes, ImPlot, limited to the ones `ImGuiAppConfig.Extensions` asks for; see [Extensions](#extensions)
- `ImGui.Rendering/IRenderer3D.cs` - The optional 3D extension a backend may implement, in its own package so `ImGui.Widgets` can use it; see [Backend-agnostic 3D](#backend-agnostic-3d)
- `ImGui.Rendering/Renderer3DHost.cs` - Where a library finds the host's 3D renderer; `ImGui.App/Renderer3DRegistration.cs` installs the host's resolver from a module initializer
- `ImGui.Widgets/Viewport3D.cs` - `ImGuiWidgets.Viewport3D`, the widget that owns a render target and drives a `Viewport3DState` camera; see [Viewport3D](#viewport3d)
- `ImGui.App/ImGuiController/ImGuiContextHost.cs` - The ImGui context and frame cycle with no window or graphics API, shared by the desktop controller and the headless harness; see [Context host and renderers](#context-host-and-renderers)
- `ImGui.App/ImGuiController/OpenGLRenderer.cs` - The OpenGL `IRendererBackend`/`IRenderer3D`: shader, buffers, textures, draw-data rendering
- `ImGui.App/ImGuiController/ImGuiController.cs` - The window glue: input, size, cursor and input method around a host and an `OpenGLRenderer`
- `ImGui.App/Windowing/` - The desktop window and its input on Hexa.NET.SDL3 (`SdlWindow`, `SdlInputContext`), behind the internal `IWindow` and `IInputContext` the rest of `ImGui.App` and its tests use. Left out of the iOS head, which has its own view and touch input
- `ImGui.App/ImGuiController/GLRenderer3D.cs` - The OpenGL implementation: framebuffer targets, a second shader program, and full state restore
- `ImGui.App.Testing/SoftwareRasterizer.ThreeD.cs` - The 3D fill: near clipping, depth, perspective-correct interpolation
- `ImGui.App.Testing/DepthBuffer.cs` - The depth attachment, 0 near to 1 far, matching `Matrix4x4.CreatePerspectiveFieldOfView`
- `Imaging/ImageDecoder.cs` - Front door for image loading; sniffs the format from the file's own bytes
- `Imaging/ImagePixels.cs` - The decoded RGBA8 buffer every decoder produces and the texture cache uploads, with the crop, pad, fill and resize operations
- `Imaging/PngEncoder.cs` - Eight-bit RGBA PNG writer, options in `PngEncoderOptions`
- `Imaging/PngDecoder.cs` - PNG, including every colour type and bit depth, `tRNS`, Adam7 and all five filters
- `Imaging/JpegDecoder.cs` - Baseline, extended sequential and progressive Huffman JPEG
- `Imaging/BmpDecoder.cs` - BMP: core and info headers, 1/4/8/16/24/32 bit, `BI_RGB` and `BI_BITFIELDS`
- `Imaging/TgaDecoder.cs` - TGA: colour-mapped, true-colour and greyscale, raw and run-length encoded
- `Imaging/PixelConverter.cs` - Converts caller buffers in any `PixelLayout` (RGBA/BGRA/RGB/BGR/grey, optional row stride) to the RGBA8 behind the layout overloads of `ImGuiApp.CreateTexture`/`UpdateTexture`
- `ImGui.App/Clipboard/ImageClipboard.cs` - Image copy and paste through the system clipboard; see [Image clipboard](#image-clipboard)
- `Imaging/ImageResampler.cs` - Separable Lanczos-3 scaling on premultiplied alpha, behind `SetWindowIcon`
- `ImGui.Widgets/PropertyGrid.cs` - Two-column property grid: options, the path-browse request, and the table/row plumbing (`PropertyGridRows.cs` holds the typed rows, `PropertyGridLists.cs` the list rows). See [Property grid](#property-grid) below
- `ImGui.Widgets/Waveform.cs` - Waveform overview: draws a caller-supplied min/max peak overview reduced to the box's pixel width (every peak kept, so sub-pixel transients show), a playhead, and a loop region. `TimelineGestureState.cs` holds the gestures (scrub, loop edge, Shift-drag loop, pan, scrollbar thumb) with no ImGui dependency, shared with any widget over a `TimelineView`, and delegates the loop edges to `HandleTrackState`, so they stay ordered and `minLoopLength` apart by the same rules as a `HandleTrack`. A loop whose ends are equal is "no loop": not drawn, not grabbable, and a press there seeks
- `ImGui.Widgets/TimelineView.cs` - The caller-owned window onto a timeline (duration, view start and length, follow-playhead) that the zoomable `Waveform` draws through. No ImGui dependency; two widgets over one clip share one instance, so zooming one zooms the other. `TimelineViewChrome.cs` holds the wheel handling and scrollbar drawing every such widget uses
- `ImGui.Widgets/WaveformPeakCache.cs` - A min/max pyramid (blocks of 16, 64, 256… samples) answering any window in O(columns). Each column reduces every block its sample range touches, so its extremes are never narrower than the true ones and a one-sample spike shows at every zoom. Immutable, so it can be built on a worker thread. `WaveformPeakSource.cs` is the base a caller subclasses to serve peaks from its own store
- `ImGui.Widgets/DividerZone.cs` - Resizable split pane layout
- `ImGui.Widgets/DividerContainerLayout.cs` - The divider container's arithmetic with no ImGui dependency: a whole gap between zones and half of one at each end, every edge rounded once from its exact position, and each divider in the middle of its gap (#724)
- `ImGui.Widgets/ResizableInputText.cs` - The one way the suite edits a `string` in a text field: Hexa's managed overload with a capacity worked out every frame from the value's UTF-8 length plus headroom (1024 bytes or the value's length, whichever is larger), so no value is too long to activate. Dear ImGui fixes the capacity when a field is activated, so one edit can add at most the headroom; text past it is cut, and the next edit has room again. It is managed on purpose: a `CallbackResize` native buffer would lift that limit but is pointer code, which SonarCloud's security rating fails even under an S6640 suppression. Hexa's `InputText(label, ref string, maxLength)` tells ImGui the buffer is `maxLength` bytes whatever the string's length, and activating a field holding more aborts the process (#553), so do not call it with a fixed capacity. Linked into `ImGui.Popups`, which does not reference `ImGui.Widgets`
- `ImGui.Widgets/TabPanel.cs` - Tabbed interface with drag-and-drop
- `ImGui.Widgets/FlameGraph.cs` - Hexa-backed flame graph with managed sample marshaling
- `ImGui.Widgets/Splitter.cs` - Hexa-backed horizontal/vertical draggable splitters
- `ImGui.Widgets/DeferredDrawing.cs` - `DrawDeferred()`/`DrawDeferredDocked()` per-frame pumps, and the `ToggleSwitch` animation-clock fallback used when neither has ever run
- `ImGui.Widgets/DockedWindow.cs` - Abstract base for windows drawn by `DrawDeferredDocked()`; composes Hexa's `ImWindow` via a private adapter instead of inheriting it
- `ImGui.Widgets/Dialogs/` - Hexa-backed dialog wrappers: `FileDialogs.cs` (`OpenFileDialog`/`SaveFileDialog`/`OpenFolderDialog`), `RenameDialog.cs`, `MessageDialogs.cs` (`DialogMessageBox`/`ShowMessageBox`), `DialogOutcome.cs` (shared `DialogOutcome` enum and result mapping)
- `SyntaxHighlighting/SyntaxHighlighter.cs` - The renderer-agnostic entry point (`Highlight`, `HighlightCached`)
- `SyntaxHighlighting/Tokenizing/CodeTokenizer.cs` - Single-pass lexer driven by a `LanguageDefinition`; emits tokens over the whole source, so block comments and multi-line strings stay whole
- `SyntaxHighlighting/Tokenizing/LineSplitter.cs` - Cuts those tokens into lines, normalizes CRLF, and expands tabs against the column they start at
- `SyntaxHighlighting/Tokenizing/EmbeddedExpander.cs` - Replaces a comment or string token with the token run of the language written inside it, and reads `lang=` hint comments
- `SyntaxHighlighting/Languages/BuiltInLanguages.cs` - The fifteen built-in language definitions
- `SyntaxHighlighting/Languages/EmbeddedContent.cs` - The recognizers behind the embedded-language rules (`LooksLikeJson` parses, it does not pattern match)
- `ImGui.SyntaxHighlighting/Rendering/CodeRenderer.cs` - Draws the background, gutter and colored token runs, then reserves the footprint as one item
- `ImGui.Color/ColorImGuiExtensions.cs` - `Color` ↔ ImColor/ImU32/Vector4 conversions (`ImColor.ToImGuiU32` applies global alpha; `Color.ToImGuiU32` is pure)
- `ImGui.Color/SrgbImGuiExtensions.cs` - Direct `Srgb` → ImColor/ImGuiVector4/ImU32 conversions (no linear round-trip)
- `ImGui.Color/ImColorExtensions.cs` - ImColor adjustment, analysis, and contrast operations
- `ImGui.Styler/Palette.cs` - Theme-aware color palette (`Palette.Basic`, `Palette.Semantic`, `Palette.Neutral`, …) and theme color lookups
- `ImGui.Styler/Theme.cs` - Theme management, browser, and selector
- `ImGui.Styler/ScopedColor.cs` - RAII-pattern color styling (`ImColor`/`Color`/`Srgb` overloads; `ScopedTextColor` too)
- `NodeGraph/NodeAttribute.cs` - Core node attributes
- `NodeGraph/PinAttribute.cs` - Pin declaration attributes
- `ImGui.NodeEditor/NodeEditorEngine.cs` - Node graph business logic (`NodeEditorEngine.CommentBoxes.cs` holds comment boxes, `NodeEditorEngine.Snapshots.cs` the internal capture/restore primitives the history uses)
- `ImGui.NodeEditor/NodeEditorHistory.cs` - Undo/redo over `ktsu.UndoRedo`; see [Undo, snapping and comment boxes](#undo-snapping-and-comment-boxes)
- `ImGui.NodeEditor/NodeEditorRenderer.CommentBoxes.cs` - Comment box drawing and gestures
- `ImGui.NodeEditor/NodeEditorCommands.cs` - The keyboard commands as `ktsu.Keybinding` commands
- `ImGui.Widgets/KeyChordMatcher.cs` - Public. The chord-to-ImGui matcher shared by the node editor and the data table, with optional key repeat and optional Shift, plus `TryCapture` (the chord the keyboard pressed this frame, modifiers alone never count), `Compose(KeyChordModifiers, ImGuiKey)` (names symbol keys by their symbol, so `TryMapKey` reads them back) and `Display`/`DisplayName` (Ctrl, Alt, Shift, Super, then the key: `Ctrl+]`, `Alt+Up`, `F6`; arrows are named for their direction alone). ImageGui's `ChordKeys` was the source of the capture and naming tables
- `ImGui.Widgets/InterfaceScale.cs` - Public. `Current` is the font size over 14 px (one with no context), `Pixels(n)` scales a reference length by it
- `ImGui.Widgets/LinearColorEdit.cs` - `ColorEdit`/`ColorPicker`/`ColorButton` over linear colours, converting at the seam through `ktsu.Semantics.Color`; `LinearColor` holds the conversions with no ImGui dependency
- `ImGui.Widgets/CropGuides.cs` - `CropGuide` and the lines each draws (`CropGuides.For`), with `Draw` over an upright rectangle or a turned crop's corners. `CropOverlay` draws them through `CropOverlayOptions`
- `ImGui.Widgets/DataTableState.cs` - The data table's state, split across `DataTableState.Navigation.cs` and `DataTableState.Editing.cs`, with no ImGui calls. `DataTable.cs` and `DataTable.Input.cs` draw it
- `examples/ImGuiWidgetsDemo/DemoSections.cs` - The widgets demo's section registry: one `DemoSection` line per `<Widget>Demo` class, in the order the Widget Demos and Advanced Demos tabs draw them

### Dependencies

- **Hexa.NET.ImGui** (2.2.9) - Dear ImGui .NET bindings
- **Hexa.NET.ImGuizmo** (2.2.9) - ImGuizmo gizmo extension
- **Hexa.NET.ImNodes** (2.2.9) - ImNodes node editor extension
- **Hexa.NET.ImPlot** (2.2.9) - ImPlot charting extension
- **Hexa.NET.SDL3** (1.2.17) - Cross-platform windowing and input, with native SDL3 for Windows, Linux and macOS
- **Hexa.NET.OpenGL4** (1.1.0) - OpenGL bindings for the renderer
- **ktsu.ThemeProvider** (1.0.11) - Semantic theming foundation
- **ktsu.ThemeProvider.ImGui** (1.0.11) - ImGui theming integration
- **ktsu.TextFilter** (1.5.4) - Text filtering (Glob/Regex/Fuzzy)
- **ktsu.FuzzySearch** (1.2.2) - Fuzzy search matching
- **ktsu.Extensions** (1.5.9) - Collection extension methods
- **ktsu.CaseConverter** (1.3.6) - String case conversion
- **ktsu.Semantics.Color** (2.7.0) - Physically-grounded color type (linear RGB, Oklab, HSL/HSV, WCAG accessibility, adjustment operations); backs `ImGui.Color`
- **ktsu.Semantics.Paths** (1.0.28) - Type-safe path handling
- **ktsu.Semantics.Strings** (1.0.28) - Type-safe string wrappers
- **ktsu.Semantics.Quantities** (1.0.29) - Typed quantity calculations
- **Hexa.NET.ImGui.Widgets** (1.2.18) - Upstream widget collection backing the Hexa-delegated widgets in `ImGui.Widgets`
- **Hexa.NET.Math** - Curve sampling behind `CurveData`. `Hexa.NET.ImGui.Widgets.Extras` used to supply the single-curve `CurveEditor` and `BezierEditor`, and with them the Roslyn compiler and scripting host (5 packages, ~107 MB unpacked) in every consumer's restore and publish. #384 reimplemented both against ImGui (`Editors/CurveField.cs`, `Editors/BezierEditor.cs`, picking and dragging in the ImGui-free `CurveFieldGeometry`) and dropped the package; do not add it back for a feature, since a package cannot prune its dependency's dependencies for its consumers.
- **ktsu.Invoker** (1.1.2) - Delegate invocation utilities
- **ktsu.ScopedAction** (1.1.6) - RAII-pattern scoped actions
- **ktsu.UndoRedo** (2.0.3) - Undo/redo stack backing `NodeEditorHistory` in `ImGui.NodeEditor`
- **ktsu.Keybinding** (2.0.3) - Keymap `NodeEditorInputHandler` and `DataTable` read their commands from (`NodeEditorCommands`, `DataTableCommands`). Referenced by `ImGui.Widgets` since the data table, so every consumer of `ktsu.ImGui.Widgets` restores it, and with it `Microsoft.Extensions.DependencyInjection.Abstractions` on every target framework, plus `System.Text.Json` on net8.0 and net9.0 only. Accepted because it's small and the table's keys have to follow the host's keymap.
- **Polyfill** (9.7.7) - Backport newer .NET APIs
- **Markdig** - CommonMark markdown parser backing `ImGui.Markdown`

## Architecture

### Static Entry Points with Nested Classes

Each library exposes a static class as its main entry point, with nested public classes for components:

- `ImGuiApp.Start()` / `ImGuiApp.Stop()` - Application lifecycle
- `ImGuiWidgets.SearchBox()`, `ImGuiWidgets.Knob()`, `ImGuiWidgets.Combo()`, `ImGuiWidgets.RadialProgressBar()` - Widget methods
- `new ImGuiWidgets.TabPanel()`, `new ImGuiWidgets.DividerContainer()` - Widget instances
- `new ImGuiPopups.InputString()`, `new ImGuiPopups.FilesystemBrowser()` - Popup instances
- `Theme.Apply()`, `Theme.ShowThemeSelector()` - Theme management
- `Button.Alignment.Center()`, `Text.Color.Error()`, `Indent.ByDefault()` - Styling utilities

### Configuration Pattern

```csharp
ImGuiApp.Start(new ImGuiAppConfig
{
    Title = "App",
    OnRender = delta => { /* render code */ },
    OnStart = () => { /* init code */ },
    PerformanceSettings = new() { FocusedFps = 60.0 }
});
```

### Font Configuration

The `ImGuiAppConfig.OnConfigureFonts` callback fires during font atlas initialization, after fonts configured via the `Fonts` property have been added but immediately before the atlas is built. This is the correct — and only — place to register custom fonts with custom glyph ranges, using `FontHelper.AddCustomFont(io, fontData, size, glyphRange, mergeWithPrevious: true)`. For example, Material Icons requires this:

```csharp
OnConfigureFonts = () =>
{
    ImGuiIOPtr io = ImGui.GetIO();
    byte[] fontData = File.ReadAllBytes("MaterialIcons-Regular.ttf");
    unsafe
    {
        FontHelper.AddCustomFont(io, fontData, 16f, FontHelper.GetMaterialIconRanges(), mergeWithPrevious: true);
    }
}
```

Do not register custom fonts from `OnStart` — that runs after the atlas has already built, so glyphs silently fail to rasterize. Routing via `ImGuiAppConfig.Fonts` also does not work for fonts with custom glyph ranges, since that path applies the Nerd Font ranges instead. The callback fires on every atlas rebuild — that means startup plus any DPI change greater than 5%, but *not* `SetGlobalScale`, which does not rebuild the atlas — so handlers must be safe to run repeatedly and re-register fonts each time. `InitFonts` releases the previous run's pinned font data before invoking the callback, so re-registering does not accumulate pinned memory.

To draw the interface in a proportional face, set `ImGuiAppConfig.InterfaceFont` to its bytes. It becomes the default font, with the bundled Nerd Font merged beneath it and emoji beneath that; the Nerd Font is also registered alone under `FontAppearance.MonospaceFontName` (`"mono"`). A merged font answers each character from the first source that has a glyph for it, so the face wins wherever it has one, Private Use Area included: strip a face's PUA glyphs (Inter has some) or they hide Nerd Font icons. `FontHelper.AddInterfaceFont(io, face, pixels)` builds the same layered font for a harness or tool that never runs `InitFonts`. For the same first-source-wins reason, the emoji ranges include Miscellaneous Technical, Miscellaneous Symbols, Dingbats and Miscellaneous Symbols and Arrows, so ☃ or ❄ falls through to emoji wherever the text face has nothing.

Note that `FontHelper.GetMaterialIconRanges()` claims the entire Private Use Area (U+E000–U+F8FF), which subsumes every Nerd Font range. Merging Material Icons last therefore replaces Nerd Font glyphs across Powerline, Font Awesome, Devicons, Octicons and the rest — not just one narrow span.

### Extensions

`ImGuiAppConfig.Extensions` (an `ImGuiAppExtensions` flags value) says which of ImGuizmo, ImNodes
and ImPlot `ImGuiExtensionManager` sets up. The default, `All`, sets up whichever are referenced,
which is what every application got before the setting existed. An extension left out is never
loaded, reflected over or given a context: about 40 ms of startup for an application that draws none
of them (measured in ImageGui, ktsu-dev/ImageGui#253). Drawing with one that was left out faults in
native code, and `ImGui.NodeEditor` needs `ImNodes`.

`AutoDiscoverExtensions = false` still means none and overrides `Extensions`; `EffectiveExtensions`
combines the two, and `ImGuiContextHost`, which both `ImGuiController` and `ImGuiAppHarness` run, honours it, so a UI test sets up
what the application does. Detection is cached per extension, so a later `Initialize` asking for one
that an earlier call left out still finds it. Hexa's ImNodes and ImPlot bindings have no
`BeginFrame`, so their `Is...Available` is answered by `CreateContext`.

`ImGuiApp.EnableExtensions(ImGuiAppExtensions)` turns extensions on after launch, for an
application that launches with `None` and wants ImNodes the first time a node editor opens. It goes
through `ImGuiExtensionManager.Enable`, which **adds** to `Enabled` where `Initialize` replaces it,
so an extension already on keeps its context; it probes, hands over the ImGui context and creates
the dark-styled context exactly as launch does, and is idempotent. It returns which of the requested
extensions are ready (ImGuizmo found; ImNodes and ImPlot with a context). Call it on the render
thread, between frames or inside `OnRender` before the extension is drawn with; it throws before
launch, where `ImGuiAppConfig.Extensions` is the setting and launch would replace anything enabled
earlier. One trap: ImGuizmo draws into the window its `BeginFrame` opens, and inside a frame the
per-frame `BeginFrame` has already run, so `Enable` begins ImGuizmo itself when the ImGui context is
`WithinFrameScope`. Without that, `Manipulate` in the same frame segfaults (verified by
`EnableExtensionsTests`). ImNodes and ImPlot have no `BeginFrame` and need nothing extra. The
harness shares its context the same way the controller does, so it works there unchanged;
`tests/ImGui.App.Testing.Tests/EnableExtensionsTests.cs` drives it through real frames.

On iOS the extension manager isn't compiled, so no extension can be used there yet; a trim-safe
registration path is #583. `AutoDiscoverExtensions = false` plus `EnableExtensions` is the desktop
pattern, documented under "Extensions" in `ImGui.App/README.md`.

### Touch scrolling

Dear ImGui scrolls only through the wheel, so on a touch screen `TouchScrollGesture`
(`ImGui.App/Platform/`) keeps one finger as the mouse and turns two or more moving together into wheel
steps, scaled by `TouchScrollWheel` from the hovered window's `FontRefSize` and inner size (two lines
across, five down, at most two thirds of the window) so the content follows the fingers. The second
finger releases the first's press with the mouse at `Offscreen`, which is what stops a tap-turned-pan
clicking the button under it, and the mouse stays where the pan began. The gesture knows nothing of
ImGui or UIKit; `ImGuiAppViewController` feeds it every touch. `TouchScrollGestureTests` in
`ImGui.App.Tests` covers the rules and drives a harness window, which is why that project references
`ImGui.App.Testing`.

### Built-in menus

`ImGuiApp.RenderAppMenu` appends an Accessibility menu (UI scale) and a Debug menu (ImGui demo,
metrics, performance monitor) after `OnAppMenu`. `ImGuiAppConfig.BuiltInMenus` (an `ImGuiAppMenus`
flags value, default `All`) picks which; an application with its own interface size setting or a
product menu bar sets `None`, since the Accessibility scale is never saved and would contradict the
application's own. The menu bar is drawn only when `OnAppMenu` is set, so the flags do nothing
without it. The iOS build has no Debug menu and honours the Accessibility flag. `BuiltInMenuTests`
in `ImGui.App.Testing.Tests` reads `MenusIdSubmittedThisFrame` to check which menus a frame drew.

### Image decoding

`ktsu.Imaging` (`Imaging/`) decodes, edits and writes image files without a third-party imaging
library, and has no ImGui dependency so command-line tools can use it too. It used to live in
`ImGui.App/Images/` under `ktsu.ImGui.App.Images`; moving it renamed the namespace, so consumers write
`using ktsu.Imaging;`. That is deliberate:
`SixLabors.ImageSharp` moved to a split licence at 4.0, which broke the build for anyone who let the
version float (#230) and left the package pinned to 3.1.x indefinitely. Issue #354 asked whether the
dependency could be replaced with something more permissive or with code that only does what this
library needs; this is that code, and `ktsu.ImGui.App` now has no imaging dependency at all.
ImageSharp 3.1.x later started failing restore on NU1902/NU1903 advisories and 3.2.0 wants a licence
key, which is why the code moved into its own package: IconHelper and KtsuTools use it too.

`ImageDecoder.Load(path)` / `Load(stream)` / `Decode(bytes)` return an `ImagePixels`: a tightly
packed, straight-alpha RGBA8 buffer with no row padding, which is exactly what
`UploadTextureRGBA` wants. The format is chosen by `ImageDecoder.Identify` from the file's own
leading bytes, never from its extension, so a mislabelled file still loads. Anything unrecognised or
malformed raises `InvalidImageDataException` naming what was found.

What each decoder covers:

| Format | Covered | Not covered |
|---|---|---|
| PNG | All five colour types, bit depths 1/2/4/8/16, palettes, `tRNS` in all three forms, Adam7 interlacing, all five scanline filters | Nothing in the base format. Ancillary chunks are skipped, so there is no colour management: `gAMA` and `iCCP` are ignored and pixels are taken at face value |
| JPEG | Baseline and extended sequential (SOF0/SOF1) and progressive (SOF2) Huffman, any sampling factors, restart intervals, greyscale and three-component colour, the Adobe transform flag | Arithmetic coding, lossless and hierarchical modes, four-component CMYK/YCCK, 12-bit samples |
| BMP | Core and info headers of every version, 1/4/8/16/24/32 bit, top-down and bottom-up, `BI_RGB` and `BI_BITFIELDS` | `BI_RLE4`/`BI_RLE8`, and headers embedding a PNG or JPEG payload |
| TGA | Colour-mapped, true-colour and greyscale at 8/15/16/24/32 bit, raw and run-length encoded, the descriptor's origin and attribute-bit flags | Nothing in common use |

Three details worth knowing before changing any of it:

- **16-bit PNG samples are truncated to their high byte.** The destination is an RGBA8 texture, so
  the low byte has nowhere to go.
- **A 32-bit BMP or TGA whose alpha channel is entirely zero is treated as opaque.** `BI_RGB` leaves
  the fourth byte undefined and plenty of encoders write zero there; taking that literally would make
  the whole image invisible. An image with *any* non-zero alpha keeps its alpha as written.
- **JPEG holds every coefficient until the last scan.** Progressive coding requires it, and sharing
  the path with baseline keeps one block decoder rather than two. The cost is roughly two bytes per
  sample of transient memory for the duration of the decode.

Chroma is upsampled by bilinear interpolation on half-offset sample centres, which for the usual 2x
factors is the same triangle filter a reference decoder applies. Against libjpeg the decoder lands
within about three units per channel — the range such decoders differ by among themselves.

`ImagePixels.Resize` (and so `ImGuiApp.SetWindowIcon`) goes through `ImageResampler`: a separable
Lanczos-3 filter whose support widens by the reduction factor when downscaling, so shrinking averages
rather than point-samples. It resamples premultiplied alpha and unpremultiplies afterwards, so the
colour of fully transparent pixels does not bleed into their visible neighbours. ImageSharp's default
resampler is bicubic, so output ported from it differs slightly; regenerate gold masters rather than
chase byte equality.

`PngEncoder` writes only eight-bit RGBA. `PngEncoderOptions.ClearTransparentPixels` zeroes the colour
of fully transparent pixels in the written file (ImageSharp's `TransparentColorMode.Clear`) without
touching the source buffer. There are no JPEG, BMP or TGA encoders and no async API; tests that need
such files build them in memory as `TestImageBuilder` does.

### Image clipboard

`ImGui.App/Clipboard/` puts pictures on the system clipboard and reads them back, since the GLFW
clipboard the app used then carried text only. It came from ImageGui (#630), where it was built for Paste as New Layer.
`ImageClipboard.ForThisPlatform()` picks the implementation; everything behind it is internal and
covered by `tests/ImGui.App.Tests/Clipboard/`.

- **Windows** goes through `user32`/`kernel32` with `LibraryImport` and `Marshal.Copy`, no `unsafe`
  (Sonar fails new pointer code). It reads `PNG`, then `CF_DIBV5`, then `CF_DIB`, putting a BMP file
  header back on a DIB so `ImageDecoder` reads it, and writes both PNG and a bottom-up `CF_DIB`.
- **Linux and macOS** run `wl-paste`/`wl-copy`, `xclip` or `osascript` through `IClipboardProcesses`,
  found in fixed system folders rather than on the path (Sonar S4036), with a five-second timeout. A
  writer's standard output is never read: `xclip` and `wl-copy` leave a child serving the clipboard,
  which holds it open until something else is copied. For the same reason a tool's standard output and
  error are always redirected, never inherited, and a writer's are closed straight after it starts:
  `xclip`'s child keeps whatever it was given, so an inherited one held the application's own output
  open and a script reading it hung until the next copy.
- **iOS** gets the unsupported clipboard, and `SystemClipboardProcesses.cs` isn't compiled there.

`RealClipboardTests` runs against each desktop's real clipboard with another program on the other end
(`xclip`, wl-clipboard, PowerShell's Windows Forms clipboard, AppleScript with `sips`). It is opt-in through
`IMGUI_REAL_CLIPBOARD=1`, since it replaces what was last copied, and skips otherwise.
`.github/workflows/real-clipboard.yml` runs it on X11 (Xvfb), sway, GNOME's mutter and KDE's KWin, all
headless, and on the Windows and macOS runners. Two things that bite reproducing it: mutter gives
wl-clipboard focus only through a keyboard, which a headless session lacks until a
`org.gnome.Mutter.RemoteDesktop` session creates a virtual one and is held open; and `kwin_wayland` has
file capabilities that a container refuses to exec, so `setcap -r` it there.

`ClipboardImage.FromPixels` builds the PNG form through `ktsu.Imaging.PngEncoder`: eight-bit RGBA, the
Sub filter on every row, no ancillary chunks.

### Backend-agnostic 3D

`IRenderer3D` is an **optional extension** a renderer backend may also implement, discovered with
`ImGuiApp.TryGetRenderer3D(out IRenderer3D?)`, or `Renderer3DHost.TryGet` from a library that does
not reference `ImGui.App`. It and its types (`Vertex3D`, `DrawState3D`, the mode enums) live in
`ktsu.ImGui.Rendering`, namespace `ktsu.ImGui.Rendering`, which `ImGui.App` and `ImGui.Widgets` both
reference (#417, option A). A caller that gets `false` falls back to rasterizing
on the CPU and uploading pixels through `CreateTexture`, which is what it had to do before.

**It is not a rendering engine.** `IRendererBackend.RenderDrawData` already takes vertex and index
buffers with a texture id and a clip rect and draws them, so every backend here is already a
textured-triangle rasterizer; the 2D-ness lives in exactly three places — the projection is
orthographic, there is no depth buffer, and the position is a `Vector2`. Making those three things
parameters is the whole of it. Shaders, materials, lighting, instancing, MSAA and mipmaps are
deliberately absent: that list is where a rendering abstraction goes to die, because each item forces
a backend-specific escape hatch. **One target format beyond RGBA8 is the exception:**
`RenderTargetFormat.Rgba16F`, with `BlendMode.Additive` and `IRenderer3D.ToneMap` (a fixed
exposure/power/`ToneCurve` pass, per channel or hue-preserving (`PreserveHue`), whose arithmetic is `ToneMap3D.Apply`, so a test can state the
expected pixel without a context). It exists because thousands of overlapping, mostly transparent
draws cannot be composited in eight bits — each faint contribution rounds per channel, which drifts
the hue, and additive light saturates — and it needs no shader from the caller. The three members
(`SupportsFormat`, the four-argument `CreateRenderTarget`, `ToneMap`) have **default implementations
that refuse**, so an implementation written before them keeps compiling; a backend that supports them
must declare them, and `OpenGLRenderer` must forward them explicitly, or the defaults silently hide
the support (`OpenGLRenderer_ForwardsTheHighRangeMembersRatherThanLeavingThemToTheDefaults`). On the
software renderer a float target keeps an `HdrBuffer` beside its bitmap, which mirrors it clamped, as
sampling an unmapped float target does on a GPU. **The second exception is emissive volumes**:
`CreateVolumeTexture` (one or four half floats per voxel, an R16F or RGBA16F 3D texture on OpenGL)
and `DrawVolume`, a fixed full-screen ray-march pass (`VolumeDrawState`: view-projection, a box
matrix for the texture, a colour per channel, per-channel extinction, an eye-distance fade, samples
per voxel). It is still not a shader hook: the pass does one thing, front-to-back emission with
absorption, and `VolumeRay` is its per-pixel arithmetic, which the GL
shader mirrors line for line (unprojection with the target's first row at NDC y = +1, slab clip,
sample count from voxels crossed, interleaved-gradient-noise jitter, smoothstep fade) and the software
renderer calls directly, so `VolumeTests` can state expected pixels. It exists for glowing media made
of more points than can be drawn (unresolved stars, gas), which splatted sprites render with lattice
and interference artifacts. On OpenGL the pass binds a 3D texture on unit 0, so `SavedState` restores
`TextureBinding3D` too. `Vertex3D` has **no normal** —
the caller bakes shading into its colour, because a caller who wants real lighting wants shaders,
and shaders cannot be made backend-agnostic without inventing a shading language.

`SoftwareRenderer` implements it, and that is a first-class deliverable rather than polish: six
headless UI suites, the one-class-per-widget isolation rule and `WidgetTest`'s
`Snapshot`/`PixelsChangedSince`/`BoundsOfDifference` all rest on that renderer, so a 3D path that
only worked on OpenGL would be the first thing in the suite that could not be rendered headlessly.
`SoftwareRasterizer.ThreeD.cs` adds the 3D fill beside the 2D one, and `DepthBuffer` the attachment.

Four things to know before changing any of it:

- **Near-plane clipping is not optional and is the part most likely to be left out.** A vertex
  behind the eye has a non-positive `w`, and dividing by it sends the vertex to the *wrong side* of
  the screen — so a triangle straddling the eye draws as a wildly wrong shape covering the target
  rather than as the wedge it is. The polygon is clipped against `w >= 1e-5` before any divide.
  `ATriangleStraddlingTheEyeIsClippedRatherThanSmearedAcrossTheTarget` fails by the target being
  *more* covered, not less.
- **Depth interpolates linearly in screen space; attributes do not.** NDC z is already projective,
  so perspective-correcting it would be wrong. Colour and UV are not, so they go through `1/w`.
  `InterpolationIsPerspectiveCorrect` pins this against a **derived** number rather than an
  observed one: with the near edge at view depth 4.5 and the far edge at 11,
  `(1/7.75 − 1/11) / (1/4.5 − 1/11) = 0.290`, against affine interpolation's 0.500. The two are
  0.21 apart, which is what lets the test be tight. Perspective compresses the *far* end, so the
  halfway attribute lands near the horizon — the checkerboard argument. That test was first written
  asserting the shift ran the other way.
- **Front-facing is a negative signed area**, because the y axis points down in target space. Get
  it backwards and culling discards exactly the geometry meant to be drawn, which looks like
  nothing rendering at all; `CullingDiscardsExactlyOneFacing` checks both modes against one
  triangle rather than inferring one from the other.
- **A render target's texture id is not a deletable texture.** `GetTargetTexture` returns something
  usable as an ImGui texture id, and on OpenGL that is a name from the same namespace
  `CreateTexture` draws from — so passing it to `DeleteTexture` would free a live target's colour
  attachment out from under it. `SoftwareRenderer.DeleteTexture` throws on one, and
  `IsRenderTargetTexture` answers the question, so the CPU backend reproduces the contract a GPU
  backend has to keep and a test can pin it. A resize keeps the id, so a caller need not rebind.

**The OpenGL backend implements it** (`ImGui.App/ImGuiController/GLRenderer3D.cs`, reached
through `OpenGLRenderer`), so `TryGetRenderer3D` answers `true` in a desktop application as well
as under a headless harness. Three things to know before changing it:

- **A target's handle is its colour texture's name**, and `GetTargetTexture` returns it unchanged.
  That is the only value guaranteed not to collide with a live `CreateTexture` name, which is what
  makes both delete guards sound: `OpenGLRenderer.DeleteTexture` refuses a target, and
  `DeleteRenderTarget` refuses anything that is not one, freeing nothing either way.
- **The shader adapts OpenGL to the software renderer's conventions, not the reverse.** It maps
  clip z from `[0, w]` (what `Matrix4x4.CreatePerspectiveFieldOfView` produces) onto OpenGL's
  `[-w, w]`, and negates clip y so the target's first row is its top, as `ImGui.Image` shows it.
  Negating y reverses winding, so front-facing is `GL_CW` while it draws. One matrix therefore
  draws the same picture on both backends.
- **Every call restores what it touched**, including the bound draw and read framebuffers (to
  whatever they were, not zero), the depth test, mask and function, face culling with its mode and
  winding, the viewport, the scissor test and the clear values. The calls go through the internal
  `IGL3D` seam, and `GLRenderer3DTests` checks the restore against a stateful stand-in left in
  deliberately unusual state.

**Not yet implemented: the Metal backend** (#413 sub-issue 3, #416), which needs a Mac.

### Viewport3D

`ImGuiWidgets.Viewport3D(label, size, state, draw)` owns a render target per viewport, clears it,
calls `draw` with a `Viewport3DFrame` (renderer, target, view-projection, pixel size), shows the
result, and turns the mouse into `Viewport3DState` camera moves: left-drag orbits, middle-drag or
Shift+left-drag pans so the scene follows the pointer, the wheel dollies. It returns `false` and draws
an empty frame of the clear colour when the host has no 3D renderer. `Viewport3DTests` covers it
through the software renderer. With `Viewport3DState.Format = RenderTargetFormat.Rgba16F` (and a
renderer whose `SupportsFormat` agrees; otherwise it quietly draws in eight bits) the entry holds a
second, eight-bit `Display` target: the callback draws into the float one, which is tone-mapped
through `Viewport3DState.ToneMap` into the display one each frame, and that is what is shown. A format
change replaces both targets rather than resizing them, and the sweep releases both. Four things to
know:

- **Why `ImGui.Widgets` does not reference `ImGui.App`, and must not.** Adding that reference (option
  C on #417) was explicitly ruled out: it would put SDL3, windowing and the image decoders under
  every consumer of `ktsu.ImGui.Widgets`. `PropertyGrid`'s `ThumbnailResolver` is the same rule for a
  single texture id; for `IRenderer3D` the contract moved into `ktsu.ImGui.Rendering` instead, and
  `Renderer3DHost` carries the host's renderer across.
- **Targets are rounded up to 64 pixels** and reallocated only when that bucket changes, so dragging
  a splitter does not reallocate per pixel. `Viewport3DFrame.ViewProjection` therefore includes a
  clip-space squeeze (`Viewport3DTargets.ShownPart`) onto the shown top-left part of the target;
  draw with it, not with `Viewport3DState.ViewProjection` directly, or the scene is drawn too large
  and off centre. `TheCubeIsCentredWhenTheTargetIsRoundedUpPastTheViewport` fails without it.
- **Targets are released by a sweep**, since immediate mode never says a widget stopped being drawn:
  a target not drawn for `ReleaseAfterFrames` (60) frames is deleted on a later `Viewport3D` call, and
  one made by a different renderer (a previous harness) is forgotten, not deleted through the wrong
  renderer.
- **Size is in ImGui units times `DisplayFramebufferScale`.** ImGui units are already pixels here,
  because the DPI scale reaches a frame through the font, so this only matters on a backend that
  reports a framebuffer scale. A scale change changes the pixel size, which the bucket check picks up.

### HDR output

`ImGuiAppConfig.HdrOutput` presents in HDR on Windows and macOS (`ImGui.App/ImGuiApp.Hdr.cs`,
`ImGui.App/ImGuiController/Hdr/`). Every frame is drawn as before, in sRGB-encoded values, into an
RGBA16F framebuffer (`HdrCompositor`), so blending, filtering and the interface's look are unchanged;
the only difference is that a half-float texture's values above 1 survive. A last pass decodes each
pixel with `HdrEncoding`'s curve (sRGB continued past 1 and mirrored below 0), scales and limits it,
and writes it into a platform presenter's framebuffer (`IHdrPresenter`):

- **`DxgiHdrPresenter`** (Windows): a D3D11 FLIP_DISCARD R16G16B16A16_FLOAT swap chain in scRGB on
  the window's HWND, its back buffer copied from a shared texture OpenGL draws into through
  `WGL_NV_DX_interop2`. scRGB's 1.0 is 80 nits, so the scale is SDR white / 80, SDR white read from
  `DisplayConfigGetDeviceInfo` (`WindowsDisplayConfig`), and the limit is the output's peak / 80. COM
  is called through vtable slots by index; the indices are commented where declared.
- **`MetalEdrPresenter`** (macOS): a `CAMetalLayer` in RGBA16Float with extended linear sRGB and
  `wantsExtendedDynamicRangeContent`, over the content view; OpenGL draws into an IOSurface a Metal
  texture shares, blitted to the drawable. EDR's 1.0 is SDR white, so the scale is 1 and the limit is
  `NSScreen`'s maximum potential EDR value.

Both flip rows, since Direct3D and Metal put a texture's first row at the top. While HDR is active the
window stops swapping its own buffers (`ShouldSwapAutomatically`); three refused presents in a row and
it goes back to SDR for good. Anything that fails while setting up leaves the window in SDR with the
reason in the debug log. `HdrDisplay` is polled once a second and on every move.

None of this has a test host: both presenters and the compositor are excluded from coverage, and the
pure parts (`HdrEncoding`, `HdrDisplayInfo`, `WindowsDisplayConfig`'s packets, the OpenGL renderer's
half-float textures) are tested in `HdrOutputTests`. `SoftwareRenderer` implements the internal
`IHalfFloatTextures` by keeping the halves beside an RGBA8 conversion, so `HdrTextureTests` and the
demo's HDR tab test check what a texture holds through `harness.TryGetHalfFloatPixels`, and
`HarnessOptions.HdrDisplay` stands in for the screen. `ImGuiApp.Hdr.cs` is not compiled for iOS.

### Context host and renderers

Running ImGui on the desktop is three pieces in `ImGui.App/ImGuiController/` (#313):

- **`ImGuiContextHost`** owns the context: creating it, the backend flags (`RendererHasTextures`,
  `RendererHasVtxOffset`, `HasMouseCursors`), the extensions, `NewFrame`/`EndFrame`, and texture
  reconciliation. It knows the renderer only through an `ITextureUploader`, because since
  `RendererHasTextures` ImGui owns the atlas pixels and a renderer owns only texture handles.
- **`OpenGLRenderer`** draws: it is the `IRendererBackend` and `IRenderer3D` that `ImGuiApp.renderer`
  holds, and its `TextureUploader` writes ImGui's dirty rectangles straight into GL textures. Its
  OpenGL calls go through the internal `IGLRenderer` seam, as `GLRenderer3D`'s go through `IGL3D`:
  `GLRendererWrapper` forwards to a live context and is excluded from coverage, and
  `OpenGLRendererTests` drive the renderer with real frames from an `ImGuiContextHost` over
  `FakeGLRenderer`, which models the state it saves and restores.
- **`ImGuiController`** is what is left: the SDL3 window's input, size, cursor and input method,
  wired around the other two.

`ImGuiAppHarness` runs the same host with `BackendTextureUploader` over the `SoftwareRenderer`, which
re-uploads a whole texture where GL writes a rectangle. That is why `ImGui.App` grants
`ktsu.ImGui.App.Testing` `InternalsVisibleTo` and sets `PolyUseEmbeddedAttribute`: without it the two
assemblies' Polyfill copies make every polyfilled call ambiguous. Before the split the harness kept a
copy of the context setup, which had already drifted (it never declared `RendererHasVtxOffset`); a
change to how the context is set up now reaches the application and every UI suite at once. The
iOS head still sets its context up itself.

### Mouse cursors

Dear ImGui only records which cursor a frame wants; a platform backend has to show it. Until
`PlatformCursor` (in `ImGui.App/ImGuiController/`), nothing did, so every `ImGui.SetMouseCursor` a
widget made was dropped and the pointer stayed an arrow everywhere. `ImGuiController.Render` now
hands `ImGui.GetMouseCursor()` to the window's `ICursor` after each frame, and declares
`ImGuiBackendFlags.HasMouseCursors`, which is also what turns on ImGui's resize-from-window-edges.
It writes only when the cursor changes, honours `ImGuiConfigFlags.NoMouseCursorChange` and
`io.MouseDrawCursor`, and leaves a pointer the application has captured (`CursorMode.Disabled` or
`Raw`) alone.

The harness runs the same `ImGuiContextHost`, so it declares the same flag, and `ImGuiAppHarness.MouseCursor` reports what the
last frame asked for, so a widget's cursor is a UI-test assertion like anything else.

Widgets choose by what a press does, through `WidgetCursor.OnLastItem`: `Hand` for a custom click
target (switch, chip, segment, star, key, step cell, page dot, an icon with a click handler),
`ResizeEw`/`ResizeNs` for a one-axis drag (range slider, handle track, fader, knob, the colour
wheel's master bar), and `ResizeAll` for a free drag (XY pad, colour wheel, a curve point, a
canvas pan). Plain `ImGui.Button`s, including `ToolbarButton`, keep the arrow, as ImGui's own
buttons do, and a read-only or click-less instance keeps it too. Text fields get the beam from
ImGui itself.

### Interface scale

`ImGuiApp.SetGlobalScale` reaches a frame through the font: `CalculateOptimalPixelSize` multiplies
the point size by the DPI `ScaleFactor` and `GlobalScale`, and `RenderWithScaling` scales the style's
spacing by that font's size over 14 px. It must not multiply by `GlobalScale` again; it used to, which
made every padding four times its size at 200%. `InterfaceScaleTests` pins the font and the spacing to
the same factor.

A widget that draws or hit-tests in fixed screen pixels multiplies them by `InterfaceScale.Current`
(the font size over 14), so its handles grow with the text around them. `TransformBox` and
`GradientEditor` do; prefer lengths derived from `ImGui.GetFrameHeight()` or the line height, as
`HandleTrack` and `CurveTrack` already are, when writing a new one.

### Input method placement

Dear ImGui records where text is being typed (`PlatformImeData` in its context) so an input method
for Chinese, Japanese or Korean can open its candidate list at the caret, and offers
`PlatformSetImeDataFn` for a backend to act on it. Setting that callback means handing ImGui a
native function pointer, which needs `unsafe`, so `PlatformIme` (in `ImGui.App/ImGuiController/`)
instead reads the recorded request after `ImGui.Render()` in `ImGuiController.Render`, the same data
at the same moment, and writes to the platform only when it changed. On Windows,
`Win32ImeTarget` moves the window's composition window to the caret (`CFS_FORCE_POSITION`) and keeps
the candidate list off the caret's line (`CFS_EXCLUDE`) through `imm32.dll`. On Linux and macOS
nothing passes the request on yet (SDL3's `SDL_SetTextInputArea` could), so there it is recorded and goes no further, and pre-edit text is
never shown inline on any platform.

ImGui's own text fields fill the request themselves. A widget that edits text without
`ImGui.InputText` calls `ImeCaret.Set(screenPosition, lineHeight)` each frame its caret shows. It
leaves `io.WantTextInput` alone on purpose: a custom editor that gives way to a focused ImGui text
field by reading that flag would otherwise give way to itself. `ImeCaret.Requested`
and `ImGuiAppHarness.ImePlacement` report what a frame asked for, so a UI test asserts a caret there.

### Deferred Drawing (dialogs and docked windows)

Hexa's dialogs and `DockedWindow` are stateful: `Show()` registers the instance with a static
manager, and it is only drawn by a per-frame pump. Call one of these once per frame, at the end of
`OnRender`:

- `ImGuiWidgets.DrawDeferred()` — draws every open dialog, message box and popup, and advances
  Hexa's animation clock. No layout opinion.
- `ImGuiWidgets.DrawDeferredDocked()` — additionally creates a dockspace over the main viewport and
  draws every registered `DockedWindow`. It **requires** `ImGuiConfigFlags.DockingEnable`, which is
  set by `ImGuiAppConfig.EnableDocking = true`; without it the pump throws
  `InvalidOperationException`. The flag cannot be turned on from the pump: ImGui only accepts it
  before the first `NewFrame()`, and changing it mid-frame aborts the process on the *next* frame
  with `"Please set DockingEnable before the first call to NewFrame()!"`. Hexa's
  `WidgetManager.Draw()` calls `DockSpaceOverViewport` without checking the flag, so without it the
  dockspace would silently do nothing anyway. Internally it does
  everything `DrawDeferred()` does (via Hexa's `WidgetManager.Draw()`, which itself calls Hexa's
  `DialogManager.Draw()`, `MessageBoxes.Draw()`, `PopupManager.Draw()` and `AnimationManager.Tick()`),
  so `DrawDeferred()` must not also be called. `DockedWindow` only renders under this pump — under
  `DrawDeferred()` a `DockedWindow` is registered but never drawn, because Hexa's widget manager is
  only driven by that pump. A `DockedWindow` is dockable but **not** auto-docked: it opens floating
  and stays there until the user drags it into the dockspace. Collapsing a `DockedWindow` or
  tabbing it behind another keeps it registered: Hexa treats any `ImGui.Begin` returning false as a
  close, so the adapter vetoes every close except the one from the close button (#600).

They are mutually exclusive: calling both in the same frame draws every dialog twice.
`ImGuiWidgets` detects this (via the ImGui frame counter) and logs a `Trace.TraceWarning`, but does
not throw.

A pump that skips frames while a dialog is open (one behind an early `return`, a tab or an
`if (showTools)` block) leaves the dialog undrawn on those frames, so it flickers or vanishes. The
next pump notices the gap in the frame counter and logs a `Trace.TraceWarning` naming the skipped
pump, once per process so a deliberate pause does not flood the log. A gap with no dialog open, or a
frame counter that went backwards (a recreated context), is not reported. The pure check is
`ImGuiWidgets.EvaluateSkippedPump`, fed `OpenDialogProbes.AnyOpen`.

Showing a dialog (`OpenFileDialog`, `SaveFileDialog`, `OpenFolderDialog`, `RenameDialog`,
`DialogMessageBox`, or `ShowMessageBox`) before any pump has ever run throws
`InvalidOperationException` — otherwise it would never appear, and the manager's internal
collections would grow for the life of the process.

Calling `Show()` on a dialog instance that is already shown also throws `InvalidOperationException`.
Hexa's `Dialog.Show()` adds the instance to its manager unconditionally, so a second `Show()`
registers the same instance twice; closing removes one entry and the survivor is never drawn, never
closed and never removed, which latches `WidgetManager.BlockInput` on for the life of the process.
Wait for the close callback, or create a new instance per showing. The guard lives in
`ImGuiWidgets.DialogShowGuard` and is cleared from the close callback, which Hexa invokes on every
close path including the window's X button.

A pump is not required just to keep animated Hexa-backed widgets correct: `ToggleSwitch` ticks
Hexa's animation clock itself once per frame whenever no pump has ever run, so it animates
correctly even in an application that never calls `DrawDeferred()` or `DrawDeferredDocked()`. Once
either pump runs for the first time, it owns the clock exclusively and the fallback stops ticking.
The pump is required for dialogs, not for animation.

The file dialogs' underlying `Close()` briefly blocks the UI thread while its async directory-scan
task unwinds (`refreshTask?.Wait()`).

### Property grid

`ImGuiWidgets.PropertyGrid` is a two-column ImGui table opened in a `using` statement, one row per
property, each editing a variable by reference. One overloaded `Value` row covers bool, int, long,
float, double, string, `Vector2`/`Vector3` and their `DoubleVector2`/`DoubleVector3` counterparts,
and the semantic `Color`; `Enum`, `FilePath`/`DirectoryPath`/`ImagePath` and `List` cover the rest.

Five things are worth knowing before changing any of it:

- **A collapsed section holds its own rows back.** `Section` returns a `SectionScope` disposable
  rather than a bool, and rows are written inside its `using` with no test around them: while the
  section is collapsed the scope raises the grid's `suppressDepth`, and every row returns false
  without drawing, exactly as it does when the table never opened. It is a depth rather than a flag
  so a section nested inside a collapsed one stays balanced on its own. `SectionScope.IsOpen` is
  there only for skipping work that costs something to prepare before a row can be called.

- **A path row never opens a dialog itself.** `ktsu.ImGui.Widgets` has no business knowing how the
  host picks files, and Hexa's own dialogs would drag the deferred-drawing pump in as a hard
  requirement. The browse button instead raises `PropertyGridOptions.OnBrowse` with a
  `PropertyPathRequest`, and because a dialog outlives the frame that opened it, the request carries
  no reference to the value: `Complete` records the answer under the row's ImGui id and the row
  adopts it on its next draw. Entries whose row never draws again are swept on a later completion, so
  the table cannot grow for the life of the process.
- **Thumbnails come from the host too.** Texture upload lives in `ktsu.ImGui.App`, which this library
  deliberately does not reference, so an image row asks `PropertyGridOptions.ThumbnailResolver` for a
  texture id and draws an empty frame when there is none. The resolver is called with whatever is in
  the row, including half-typed paths, so it must not throw — the demo checks `File.Exists` first.
- **Every button's id carries its row's label.** Each row draws into one id stack, so a constant
  `"...##browse"` or `"+##add"` would make every browse button in the grid — and the add buttons of
  two different lists — the same item to ImGui, and clicks would land on the wrong one. This was a
  real bug caught by `PropertyGridTests`; keep the label in the id.
- **List elements are labelled `[i]` inside a `ScopedId` for the list.** That is what makes their
  probe names `<list>/[0]` rather than a bare `[0]` shared by every list in the grid, and a bare one
  is ambiguous to `ItemProbe`, so tests address elements as `Tags/[0]` and their remove buttons as
  `Tags/[0]/remove`.

### Data table

`DataTable` is two pieces. `DataTableState<TRow>` holds the view (source indices, filtered and then sorted, with ties broken by source index), the active cell, the selection, and the one edit session, and makes no ImGui calls, so its rules are unit tests. The renderer draws a frame from it and turns input into its commands.

Rows are always addressed by source index. The view rebuilds only when the sort, a filter, or the row count changes, or when the caller calls `Refresh()`, so an edited row stays put. A change in row count clears the selection and cancels an edit, because the table can't tell which rows the old indices meant.

Edits are reported, never applied. The session is cleared before `OnEdit` runs, so a callback can apply the edit and call `Refresh()`.

Tab stops are off inside the table (`ImGuiItemFlags.NoTabStop`), because Tab is the table's own command and ImGui's tabbing would otherwise hand the keyboard to a filter box.

`ImGui.Widgets.csproj` sets `PolyUseEmbeddedAttribute` because `NodeEditorInputHandler` needs internal access to the shared `KeyChordMatcher`, and giving `ImGui.NodeEditor` that access through `InternalsVisibleTo` would otherwise make Polyfill's generated extension methods ambiguous between the two assemblies.

### Hexa-backed vs ktsu widgets

Seven widget pairs were recorded as deliberate duplication pending a verdict (#338). The verdict:
**five of the seven are not duplicates at all**, and the two that are have a clear survivor. Nothing
is obsoleted yet — that is a breaking change and the call is the maintainer's — but do not add a
third implementation of any of these, and prefer the survivor column when writing new code.

| Pair | Verdict | Why |
|---|---|---|
| `DividerContainer` vs `HorizontalSplitter`/`VerticalSplitter` | **Keep both** | Not the same thing. `DividerContainer` is a retained layout container that owns a list of `DividerZone`s, each with its own draw callback, lays them out across the content region, persists sizes (`GetSizes`/`SetSizesFromList`), fires `onResized`, and nests. A `Splitter` is one stateless drag handle mutating a single `ref float`. The comparison tab cannot even show them side by side — its splitter row points at the Advanced Demos tab for the container. |
| `Tree` vs `IconTreeNode` | **Keep both** | Not the same thing, and they compose. `Tree` is a `ScopedAction` that draws connector lines around whatever is nested inside it: no label, no collapsing, no ID-stack interaction. `IconTreeNode` is a real collapsible node with an icon glyph and `ImGuiTreeNodeFlags`, and the caller must `TreePop()`. `TreeTests` drives both in one class for exactly that reason. |
| `RadialProgressBar`/`SkeletonLoader` vs `BufferingBar`/`Spinner` | **Keep all four** | Four different widgets, not two pairs: determinate radial (with text modes plus `RadialCountdown`/`RadialCountUp`), determinate linear, indeterminate spinner, and a shimmering placeholder block. The only overlap is "determinate progress", where radial versus linear is a visual choice. |
| `TextCentered` vs `TextCenteredV`/`H`/`VH` | **Keep all** | Only one true pair. `Alignment.Center` builds a container of `(ContentRegionAvail.X, contentSize.Y)`, so its vertical extent is the content's own height and vertical centring is a no-op — `TextCentered` is horizontal-only, making it equivalent to `TextCenteredH`. `TextCenteredV` and `TextCenteredVH` have no ktsu equivalent, and `TextCenteredWithin(text, size, clip)` with its ellipsis clipping has no Hexa equivalent. Splitting either family to retire one member costs more than the overlap does. |
| `ImageCentered` vs `ImageCenteredV`/`H`/`VH` | **Keep all** | Same shape as the text pair, plus one hard difference: `ImageCentered` returns `bool` for a click, the Hexa three return `void`. `ImageCenteredWithin` has no Hexa equivalent and `ImageScaleTo` has no ktsu one. |
| `Switch` vs `ToggleSwitch` | **Genuine duplicate — prefer `Switch`** | Identical signature, `(string label, ref bool value) -> bool`. Two differences, both favouring `Switch`: it animates from `ImGui.GetIO().DeltaTime` rather than Hexa's animation clock, so it needs none of the `TickAnimationClockIfUnpumped` machinery `ToggleSwitch` requires to avoid rendering inverted after its first click in a pumpless app; and it draws the visible portion of the label itself. |
| `Combo` vs `EnumCombo` | **Overlap on one overload — prefer `Combo` unless you need Hexa's display names** | Only `Combo<TEnum>` overlaps; the `ISemanticString` and `string` collection overloads are unique. The enum overloads differ in two ways: `Combo` shows raw `Enum.GetNames` while `EnumCombo` routes through Hexa's `ComboEnumHelper<T>.GetName` (where a display-name override would come from), and the constraints differ (`where TEnum : Enum` vs `where T : struct, Enum`). If nothing depends on Hexa's naming, `EnumCombo` is the one to retire. |

Every widget in both families marks itself for probes (maintainer decision, 2026-09-29), so probe
visibility no longer separates them. A widget with a label or id is addressed by that string; an
id-less one by a fixed kind name (`badge`, `image`, `spinner`, …), separated with `ScopedId` when
there are two in a window. Hexa's dialogs are marked from the deferred-drawing pump, because nothing
inside a sealed Hexa dialog can be hooked. What still separates `Switch` from `ToggleSwitch` is the
animation clock, not the probe.

### CurveTrack, and why it is not one of the curve editors

`ImGuiWidgets.CurveTrack` is a tone-curve control and is unrelated to the `CurveEditor` overloads
below, which edit animation keyframes through Hexa. Both are kept: they are different tools, and
measurement is what separated them. Against `CurveData.Sample`, the editors' evaluator:

- returns **255** distinct values across 0..1 — a 256-entry cache read with a truncating index;
- is off the identity by up to **0.003920**, one 8-bit step, biased downward;
- is **not monotone** — a four-point curve decreases by 0.00078 near the middle;
- returns **0 everywhere** for `CurveShape.Freehand`.

None of that matters on a keyframe track, where overshoot is expressive and 8-bit sampling is
invisible. All of it matters on a curve applied to pixels, where a curve that dips inverts the image
and a neutral curve that is off by a step darkens it.

Two things to know before changing `CurveTrack`:

- **It does not own the interpolation.** The caller passes a `Func<float, float>` and the widget
  plots that. A curve editor is the one control whose drawing is its specification, so taking the
  function in makes the drawn curve and the applied curve the same function rather than two that
  agree today. `CurveTrackState` holds the interaction — picking, dragging, adding, removing — with
  no ImGui dependency, tested without a context, exactly as `HandleTrackState` is.
- **It overlays a rectangle rather than reserving one**, like `HandleTrack` and for the same reason:
  it is designed to sit on a `Histogram` drawn into the same rectangle. It paints no background and
  restores the cursor, so a caller with nothing underneath reserves the box with a degenerate
  `Histogram` call, which is defined to draw exactly the empty frame. Because it restores the cursor,
  ImGui asserts if a window's last act is a `CurveTrack` and nothing follows it — submit something
  afterwards, as any real layout already does.

### Callback-driven editors

`ImGuiWidgets.Sequencer` and the multi-curve `ImGuiWidgets.CurveEditor(CurveSource, Vector2, string)`
take a source object they interrogate while drawing, rather than a value:

- Subclass `ImGuiWidgets.SequenceSource` for a timeline: implement `FrameMin`, `FrameMax`, `ItemCount`,
  `GetItem(int)`, and `SetItemRange(int index, int start, int endFrame)` (the third parameter is the
  clip's new *end* frame, not a generic "end" value), which receives drag edits. `GetItemLabel`,
  `ItemTypeNames`, `AddItem`, `DeleteItem`, `DuplicateItem`, `Copy`, `Paste`, `GetCustomHeight`,
  `DoubleClick`, `BeginEdit` and `EndEdit` are virtual with no-op/empty defaults.
- Subclass `ImGuiWidgets.CurveSource` for a multi-curve graph: implement `CurveCount`, `ViewMin`,
  `ViewMax`, `GetPointCount(int)`, `GetPoints(int)`, `GetCurveColor(int)`, `EditPoint(int, int, Vector2)`
  and `AddPoint(int, Vector2)`. `IsVisible`, `GetInterpolation`, `BackgroundColor`, `BeginEdit` and
  `EndEdit` are virtual with sensible defaults.

Neither entry point calls or requires `DrawDeferred()`/`DrawDeferredDocked()` — they are immediate-mode
calls that happen to take a callback object, drawn inline wherever you call them. `SequenceSource` and
`CurveSource` themselves are plain abstract classes with managed members only; no vendor type and no
`unsafe` appears in either class's public surface (the `unsafe` in `Sequencer`'s and the multi-curve
`CurveEditor`'s own signatures is confined to the adapters that marshal to Hexa internally).

`ImGuiWidgets.CurveEditor` also has a single-curve overload — distinguished from the `CurveSource`
overload by its first parameter's type and the overload's arity — that edits a `CurveData` value:
`CurveEditor(CurveData curve, Vector2 size, Vector2 rangeMin, Vector2 rangeMax, ref int selection,
string label)`. `ImGuiWidgets.BezierEditor(string label, ref BezierControlPoints points, float size =
128f)` edits a `BezierControlPoints` pair (`First`/`Second`) directly, with no source object.

`CurveData` wraps the curve representation the widget expects, exposing `PointCount`, a mutable `Shape`
(`CurveShape.Smooth` or `.Freehand`), and `GetPoint`/`AddPoint`/`SetPoint`/`RemovePoint`/`Clear` over
`CurveKnot` values (a `Position` plus a `CurvePointKind` of `.Smooth` or `.Corner`). It tracks a dirty
flag internally: every one of those mutators, the `Shape` setter, and an edit made through the
`CurveEditor(CurveData, ...)` overload all mark it dirty, so `Sample(float t)` recomputes the
underlying sample cache on its next call rather than returning a stale value.

### Embedded languages

`ktsu.SyntaxHighlighting` looks inside comments and strings for another language, because XML doc
comments, JSON fixtures and SQL queries are all written inside a host language's literals. Each
`LanguageDefinition` carries `EmbeddedLanguages`, a list of `EmbeddedLanguageRule` tried in order,
first match wins; an empty list turns the feature off for that language. The built-ins use
`BuiltInEmbeddedRules.Default` (JSON, markup, SQL) for programming languages and `.Data` (JSON,
markup) for JSON, YAML and SQL, plus `XmlDocComments` for C# only.

Four properties are what make this safe to leave on by default, and are worth preserving when
adding a rule:

- **Recognition is strict.** `EmbeddedContent.LooksLikeJson` *parses* — a fragment, a trailing word,
  or a brace-heavy sentence is rejected. Markup must open with a tag and end with `>`. SQL must open
  with a statement keyword *and* use a second one, and its rule is `EmbeddedHosts.StringLiteral`
  only, so "Update the cache and carry on" in a comment is never a query.
- **Unclassified embedded text keeps its host's kind.** A `TokenKind.Plain` token from the inner
  tokenizer is re-emitted as `Comment`, `DocComment` or `StringLiteral`, which is why prose between
  doc comment tags still reads as a comment and why a false positive costs a few punctuation glyphs
  rather than a paragraph.
- **The rendered text is never rewritten.** Escapes are resolved so the inner tokenizer sees
  `{"a": 1}` where the source holds `{\"a\": 1}`, but each token is re-sliced from the original
  through an index map, and `EmbeddedExpander` verifies the run reconstructs the host token before
  keeping it — falling back to the unexpanded token if it ever did not.
- **Embedding is one level deep.** Expansion tokenizes with `expandEmbedded: false`, so definitions
  cannot cycle however they refer to each other.

A `// lang=json` or `/* language=sql */` comment names the language of the **next string literal**
outright, for snippets no recognizer can catch. Hints are only read when the host language has at
least one embedded rule, and each is spent on one literal.

Two consequences to know: a `///` doc comment is a separate token per line, so an XML construct
split across lines is classified per line; and the markup tokenizer ignores `EmbeddedLanguages`
entirely, so `<script>` and `<style>` bodies in HTML are still markup text.

### Scoped Styling (RAII Pattern)

```csharp
// ScopedColor accepts a semantic Color, an Srgb, or an ImColor
using (new ScopedColor(ImGuiCol.Text, Color.FromHex("#ff6b6b")))
{
    ImGui.Text("Styled text");  // Auto-restored after block
}

// Theme-aware palette entries are ImColor values
using (new ScopedColor(ImGuiCol.Button, Palette.Semantic.Success))
{
    ImGui.Button("Themed button");
}

using (Text.Color.Error())
{
    ImGui.Text("Error message");
}

using (new ScopedDisable(true))
{
    ImGui.Button("Disabled button");
}

using (Button.Alignment.Center())
{
    ImGui.Button("Centered text", new Vector2(200, 30));
}
```

### Node Graph Architecture

The node graph system follows a clean separation of concerns:

- **NodeGraph** (UI-agnostic): Attribute-based metadata for declaring nodes, pins, execution modes, and type compatibility. No dependency on any rendering library.
- **ImGui.NodeEditor**: Renders and interacts with the graph using ImNodes. Split into:
  - `NodeEditorEngine` - Business logic (nodes, links, physics)
  - `AttributeBasedNodeFactory` - Creates nodes from attribute-decorated types
  - `NodeEditorRenderer` - Pure ImNodes rendering, and the view: `Zoom` and `FitToView`
  - `NodeEditorInputHandler` - Input event processing

  The renderer writes each node's position into ImNodes on the frame it draws it, so the view is
  made of node positions rather than of panning: a pan is undone as soon as it is read back, which
  is why `FitToView` moves the nodes. Zoom is applied on the way into ImNodes and undone on the way
  back out, so nothing zoomed ever reaches the engine.

### Undo, snapping and comment boxes

`NodeEditorHistory` (issue #467) records onto a `ktsu.UndoRedo` `IUndoRedoService`. A step is the
*difference* a change made — captured before and after `Record(...)` runs it — never a copy of the
graph, so undoing a deletion restores that node and leaves every node the layout moved since where
it is. Things to know before changing it:

- **Restoring is by original id.** `NodeEditorEngine.RestoreNode`/`RestoreLink` (internal, in
  `NodeEditorEngine.Snapshots.cs`) put a node back under its old id with its pins, values, seeded
  defaults, bound accessors and measured offsets, and raise the id counters past it. Anything keyed
  by id — factory bindings, a host's selection — depends on that. `AttributeBasedNodeFactory.RestoreBinding`
  reattaches the instance, which is why the history takes the factory.
- **`Clear` reissues ids.** Outside a recording it empties the history. Inside one (a "reset"
  button) the diff is read as "everything before was removed, everything after was added", because
  id 1 on both sides may name two unrelated nodes.
- **Pin value edits merge by gesture, not by time.** `SetPinValue(int, object?, long?)` carries an
  edit gesture; `PinEditGestures` issues a new one each time the editing widget is *activated*, and
  must be called on every frame the widget draws, not only on change — a checkbox activates on
  press and changes on release. Enum picks carry no gesture.
- **The renderer forgets nodes it did not draw.** ImNodes drops a node it was not given for a frame,
  so a node restored by an undo is new to ImNodes; remembering its last drawn position would skip
  the position write and read ImNodes' default back as a drag. `ForgetNodesNotRendered` is that fix.
- **A drag is a selected node moving while the left button is down**, recorded once on release
  (`CompletedNodeMoves`). A node moving any other way has been panned.

Grid snapping (issue #468) is ImNodes' own `GridSnapping` style flag, pushed for the duration of
`Render`, so the lattice is the grid on screen and a selection keeps its shape. `SnapPositionToGrid`
reproduces the same lattice (grid space = editor space less panning, spacing scaled by zoom) for
comment boxes and `SnapNodesToGrid`.

Comment boxes are drawn into ImNodes' background channel — right after `BeginNodeEditor`, before
the first node — which puts them over the grid and under every node and link; `ACommentBox_IsDrawnUnderTheNodes`
pins this with pixels. Their gestures are ImGui `InvisibleButton`s, which also stop ImNodes starting
a box selection (it checks `IsAnyItemHovered`); they are not submitted while ImNodes reports a
hovered node or link, so a node overlapping a title bar keeps its own drag. Containment is geometric
and decided when a drag starts. Screen position is `canvasOrigin + ToView(p)`, where `canvasOrigin`
is the cursor right after `BeginNodeEditor`. That has no panning term, while a pan comes back from
`GetNodePositionUpdates` as every node moving, so `GetNodePositionUpdates` also shifts every box by
the panning delta since its last call (over `Zoom`), through the engine's internal
`OffsetCommentBoxes`, which carries nothing. `FitToView` measures and offsets the boxes along with
the nodes for the same reason. `CommentBoxViewTests` pins both through real frames.

### Hover highlighting

ImNodes only answers what the pointer is over once the editor has ended, so `NodeEditorRenderer`
asks after `EndNodeEditor` and highlights on the next frame. A frame's lag on a pointer that has to
rest on a node to mean anything is not one anybody sees, and it is what lets the colours be pushed
per node and per link: ImNodes copies a link's three colours, and a node's outline colour and border
thickness, out of the style as each is submitted, so `PushColorStyle` around one submission colours
that one thing.

Two consequences worth knowing:

- **A hovered link is drawn twice.** ImNodes puts every link in a channel below the nodes and offers
  no way to lift one out, so `DrawHoveredLinkOnTop` draws the same cubic bezier again — between the
  same two pin positions, with control points a quarter of the straight-line distance to either
  side, which is the curve ImNodes itself draws — on the **foreground draw list**, clipped to the
  editor. It has to be the foreground list: the editor is a child window, and a child window's
  drawing is composited over its parent's, so an overlay on the window draw list ends up underneath
  the nodes. `RenderDebugOverlays` draws there for the same reason.
- **ImNodes resolves a hovered node before a hovered link.** The part of a link that passes behind a
  node cannot be pointed at, only the part in the open, which is why the overlay is about following
  a link you have already caught hold of rather than about grabbing one.

### Key Technical Details

- **PID frame limiter** with auto-tuning (Coarse/Fine/Precision phases)
- **Throttled rendering**: Different FPS for focused/unfocused/idle/minimized states. A widget that animates calls `AnimationActivity.RequestActiveFrame()` (in `ImGui.Probes`, the one package both `ImGui.App` and `ImGui.Widgets` reference) on each frame it still moves, and `UpdateWindowPerformance` takes the request once per frame and treats it like recent input, so the app is not idle mid-animation. `Tween`, `Spring`, `InertialScroll`, `Switch` and `SegmentedControl` request on their own; a new animated widget built on those primitives needs nothing more
- **Font memory management** via `FontMemoryGuard` with GCHandle pinning and GPU detection
- **Texture caching** with concurrent dictionary, auto-cleanup on context change
- **ImGui extension auto-detection** via reflection for ImGuizmo, ImNodes, ImPlot
- **Physics-based node layout** with force-directed simulation, spring links, and stability detection
- **Dear ImGui paradigm**: Immediate mode - render every frame, no retained state

## Testing

Tests use **MSTest.Sdk** with the Microsoft Testing Platform. The ImGui.App tests use a mock OpenGL provider (`MockGL`, `TestOpenGLProvider`) to test rendering logic without a real GPU. NodeGraph tests validate attribute scanning, pin type utilities, and node factory behavior.

```bash
dotnet test                                          # Run all tests
dotnet test --filter "FullyQualifiedName~TestGL"    # Run specific test class
```

Do **not** pass `--nologo` to `dotnet test`. On Microsoft Testing Platform projects it reports
`Zero tests ran` and exit code 5 instead of running anything, which looks exactly like a broken test
project (dotnet/sdk#55309). Running the produced test executable directly is the way to confirm.

### Layout benchmarking

Iterating on a force in `ktsu.ForceDirectedLayout` by running a graph once and looking at the result
does not work: the simulation is chaotic, so which local minimum one starting arrangement falls into
says nothing about the change that was made. A single-start assertion flips between passing and
failing across parameter values that are all perfectly reasonable — `Repulsion_IsWhatSpreadsAGraphOut`
used to, passing at repulsion 1,200,000 and 600,000, failing at 800,000, and passing again at 400,000.

`tests/ForceDirectedLayout.Tests/Bench/` is the harness that replaces that:

- **`GraphCorpus`** — six graphs that break a layout differently. `Counter` is a real twenty-node
  document with sizes running from a 60-wide literal to a 118x180 function; `TwoClasses` is a
  thirty-four-node document with two roots and calls crossing between them, which is where a link gets
  drawn through a body parked in the middle; `Chain` is the shape that most wants to be a horizontal
  row; `FanIn` is eight sources arriving at eight pins on one target, which is where crossings come
  from; `MixedSizes` alternates 400-wide slabs with 50-wide literals; `Disconnected` is three
  components with no link between them, the only shape that measures what gravity is for.
  Node sizes and pin rows are not decoration — repulsion measures clear space between boxes, every
  angle force measures between pins, and a graph of equal-sized points exercises none of it.
- **`LayoutMetrics`** — settled area, mean edge angle, links drawn across a body they are no end of,
  tightest and mean clear gap, worst overlap, twisted link pairs, and whether it settled. Read them as
  a row: a collapse into a crushed ribbon flatters both the area and the angle while being the worst
  outcome available.
- **`LayoutBench.Run` / `.Sweep` / `.Compare` / `.Table`** — settles a configuration over several
  starting arrangements (walked from nodes piled on top of each other to nodes flung a thousand units
  apart) and renders the rows as a fixed-width table. Deterministic: the same settings measure the
  same twice, so the difference between two rows is the setting and nothing else.
- **`LayoutSvg`** — writes a settled graph to SVG, links drawn first as the cubic the renderer
  actually draws and nodes over them, so a link hidden in the picture is a link hidden in the editor.
  Overlapping bodies are outlined in red. No window, no GPU, no ImGui context.
- **`LayoutScore` / `LayoutTuner`** — one weighted number per configuration, and a coordinate descent
  over it. The score is a judgement call written down, and its weights are the thing to argue with
  first if you disagree with a tuned default.

**The corpus score is a random variable, and it is noisier than the gains a tuning run chases.**
Measured over independent families of starting arrangements (`BenchOptions.StartOffset`), the same
settings score with a standard deviation of 0.317 at twelve starts, 0.096 at twenty-four and 0.032 at
forty-eight. Two descents run at eight and twelve starts, keeping every improvement, reached values
that disagreed on six settings out of fifteen and scored within 0.01 of each other — both were fitting
the arrangements they were handed. Raise `Starts` until the deviation is small against the gain being
claimed, keep `LayoutTuner.DefaultMinimumGain` a few times above it, and validate the result on a
`StartOffset` family it was not chosen on.

To iterate: add a scratch `[TestMethod]` that prints a sweep, run the suite, read the column that
should have moved.

```csharp
Console.WriteLine(LayoutBench.Table(LayoutBench.Sweep(
    GraphCorpus.Counter, LayoutSettings.Defaults, "repulsion",
    [300_000, 600_000, 1_200_000],
    (s, v) => s with { RepulsionStrength = v })));

LayoutCore core = GraphCorpus.Counter.Start(LayoutSettings.Defaults, seed: 1, spread: 0.5);
core.Solve(maxIterations: 6000, tolerance: 0);
LayoutSvg.Write(core, "/tmp/counter.svg");
```

Two things that bite:

- **Console output only shows for tests the runner renders a block for**, which by default is failing
  ones. Pass `--show-stdout All --show-test-results all` to the test executable to see a sweep printed
  by a passing test.
- **The analyzers apply to scratch tests too.** `IDE0005` (unused using), `IDE2001` (embedded
  statement on one line) and `IDE0055` (formatting) are errors here, so a quick `{ s.X = v; return s; }`
  lambda will not build. Use a `with` expression, or put the body on its own lines.

`Corpus_SettlesIntoAReadableShape_UnderTheDefaults` is the quality gate a layout change is expected to
break if it makes things worse. Its per-graph thresholds are current behaviour with headroom, not
targets.

### Tuned defaults

`LayoutSettings.Defaults` is measured, not inherited. A coordinate descent over the corpus
(`LayoutTuner`, scored by `LayoutScore`) moved six of the fifteen settings and left the other nine
where they were; the corpus score went from 3.25 to 1.19 and held at 1.22–1.28 on three families of
starting arrangements the values were never chosen on.

| setting | was | is |
|---|---|---|
| `RepulsionStrength` | 600,000 | 900,000 |
| `MinRepulsionDistance` | 50 | 5 |
| `LinkSpringStrength` | 0.5 | 0.1 |
| `RestLinkLength` | 225 | 50 |
| `DirectionalBias` | 0.5 | 4 |
| `LinkFlatteningStrength` | 0.5 | 3 |

That fixed the defect this corpus was built to expose. **Centre gravity used to coil a long chain**: a
plain twelve-node chain settled at about 53 degrees mean edge angle with two starts in six reading
left to right, and it was not a settling-time problem (4000, 12000 and 30000 frames all landed on
52.6). It now settles at 0.1 degrees, twelve starts in twelve, and `MixedSizes` — a chain too — went
from 50 degrees and 1/12 readable to 2.1 degrees and 12/12.

**Gravity is not what fixed it.** Weakening `GravityStrength` did straighten the chain, but at the
cost of the one thing gravity is for, and the descent left it at 50 untouched. `LinkFlatteningStrength`
at six times its old value simply outcompetes the coil: a force pulling each edge towards horizontal
beats one pulling every body towards a point, and neither has to be turned off for that to be true.

Four things to know before changing any of it:

- **Flattening hides links, monotonically.** Links drawn across a body they are no end of go from 0.10
  to 0.40 (normalised) as the setting goes 0 → 12, and roughly double on `TwoClasses`, whose
  cross-class calls are the long edges that have to cross whatever is parked between them. That is the
  price of everything above. The score's minimum is a shallow basin — 2 and 3 land within half a
  standard deviation of each other, 2 hiding fewer links and settling slightly less reliably — so that
  particular choice is a judgement call and not a measurement.
- **`MinRepulsionDistance` does nothing below `sqrt(RepulsionStrength / MaxForce)`**, which is about
  13 under these defaults. `MaxForce` caps the total force at 5,000 while the law's own cap is 36,000,
  so close-range repulsion is a constant 5,000 and the law only reappears past 13 units of clear space.
  Sweeping the setting across 0, 2, 5 and 10 measures the same layout four times. What it really
  controls is whether that floor is hard or soft: set it high enough that the law's cap falls below
  `MaxForce` and repulsion goes soft at close range, which is what used to let bodies crowd.
- **Zero is not a valid `MinRepulsionDistance`, and the library now floors it.** It is itself the clamp
  keeping the inverse-square law finite where boxes touch, so zero used to yield infinity and then NaN
  positions — a layout that stops being numbers rather than one that is merely bad.
- **A mechanism test must pin the settings its mechanism depends on.** Three tests in
  `ForceLayoutTests` broke on this tuning without anything being wrong: the flattening splay stopped
  splaying because the pair now levels completely, and the untwist's overlap-pass exemption became
  unobservable because flattening decides that geometry outright. Their fixtures now name every input
  they rely on.

### Placement is not cohesion

Gravity holds a graph together; it does **not** decide where the graph sits. A separate pass does
that, and the split is not incidental — the two obvious ways of merging them both fail, in ways worth
knowing before touching either.

Gravity pulls every body the same amount whichever side of the target it sits and however far out.
Summed over a graph that is a step function of position: it counts bodies rather than measuring them,
so anywhere the counts balance it is exactly zero and nothing holds the graph anywhere at all. A
twelve-node chain settled 79 units to one side and stayed; pushed 600 the other way it came to rest 79
units to the **other** side — the same distance out, on whichever side it arrived from, because both
are edges of the same dead band. And where the counts do balance is the median of the body centres,
which for a document with a dense cluster of literals on one side and a few large functions on the
other is nowhere near the middle of what is drawn: 200 units apart on `GraphCorpus.Counter`.

Making gravity proportional to distance fixes both of those and costs something worse. A body further
out is then pulled harder, so wide nodes are squeezed closer together than narrow ones and settled
spacing depends on node size again — which is precisely what measuring repulsion across clear space
rather than between centres was for. Measured, a 400-wide pair settled 160 apart against a 60-wide
pair's 224, and `SettledPairs_KeepTheSameClearSpace_WhateverTheirSize` fails.

So `LayoutCore.RecentreOnOrigin` slides the whole arrangement instead, positionally, after
integration. Every body moves by the same vector, so no distance between any two of them changes.
Three details:

- **It is positional, not a force.** As a force it was clamped per body by `MaxForce`, and a body
  already at the ceiling lost its share while its neighbour kept theirs — which reshaped the graph,
  the one thing the design exists to avoid.
- **It stands down when any body is pinned or frozen**, since whoever pinned it is saying where the
  graph goes.
- **It is gated on `OriginAnchorWeight`**, so a test isolating one force should set that to zero or a
  position it asserts will include the slide.

Measured over the corpus: mean offset from the origin 62.7 → 5.4 units, worst 172 → 19.5, with the
corpus score unchanged (1.194 → 1.166, inside noise). `RecentringTests` covers it, and a re-sweep of
all fifteen settings afterwards moved none of them — `GravityStrength` included, which stays at 50.

### Demo UI tests

Each example has a headless UI test project under `tests/<Demo>.UITests/`, built on
`ktsu.ImGui.App.Testing`. They render through the CPU rasterizer with no window and no GPU, inject
input straight into ImGui, and advance frames under the test's control, so they neither steal focus
nor need a display.

The pattern each suite follows:

```csharp
[assembly: DoNotParallelize]   // ImGui contexts are global; only one harness may be live

[TestInitialize]
public void SetUp()
{
    ImGuiPopupsDemo.ResetState();   // demo state lives in statics that outlive a harness
    harness = ImGuiAppHarness.Start(ImGuiPopupsDemo.BuildConfig(), DemoViewport);
    harness.Step(2);
}

harness.Click("Show Custom Prompt");
harness.Step(2);
harness.Click("prompt/Maybe");
Assert.AreEqual("User clicked Maybe", ImGuiPopupsDemo.lastPromptResult);
```

Things that bite when writing these:

- **A failing test leaves its last frame behind.** Every harness suite's `[TestCleanup]` calls
  `TestContext.KeepFailureFrame(harness)` before disposing the harness. That is
  `tests/Shared/FailureFrameCleanup.cs`, linked into each harness project, over
  `ImGui.App.Testing`'s framework-free `FailureFrames`: the PNG goes to
  `bin/Release/net10.0/test-artifacts/<class>/<test>.png` (or under `IMGUI_TEST_ARTIFACTS`) and is
  attached to the result. A new harness suite links the file and makes the same call, and a cleanup
  that steps frames (dismissing a dialog) calls it first; `WidgetTest` does both for its subclasses.
- **Each demo exposes `BuildConfig()`** (internal, with `InternalsVisibleTo` for its UITests
  assembly) so a test drives the real configuration rather than a copy, plus `ResetState()` because
  demo state is static and outlives the harness.
- **Use `WasSeenInFrame`, not `Rect`, to ask "is this on screen now".** `ItemProbe.Rect` returns the
  last position an item *ever* occupied and never expires, so it cannot tell a closed popup from an
  open one. Every suite wraps this as
  `IsVisible(name) => harness.Probe.WasSeenInFrame(name, harness.FrameCount - 1)`.
- **Give the harness a viewport tall enough for the whole demo.** Items below the fold are still
  recorded by the probe, but clicking their recorded position lands on whatever is actually there,
  so the click silently does nothing. The tabbed demos use 1600x1200 or larger.
- **Run in Release.** The software rasterizer is roughly 17x faster there — about 180 ms per frame
  versus 3 s in Debug. Only a frame whose pixels are read (`Capture()`, `Target`) is
  rasterized, so stepping is cheap and each read pays for one frame; hold no `Bitmap32` from
  `Target` across a step, since it is drawn on read.
- **The demos mark their own controls.** `ktsu.ImGui.Widgets` and `ktsu.ImGui.Popups` mark items
  themselves; the plain ImGui buttons, headers, tabs and sliders the demos draw go through a small
  `DemoProbe` helper (or a local `DemoButton`/`DemoHeader`/`DemoTab`) that calls
  `ImGuiProbes.MarkItem` right after submitting the widget.
- **Names are qualified by window and scope**, and lookups match trailing segments. A leaf name that
  appears in two windows is ambiguous and `Rect` throws rather than guessing, so qualify it
  (`harness.Probe.Matches("Username").Single(n => n.Contains("FormExample"))`) or pick a distinct one.

### Widget UI tests

`tests/ImGui.Widgets.UITests/` covers every widget in `ktsu.ImGui.Widgets` **in isolation**: one
test class per widget, whose harness renders that widget and nothing else. The per-demo suites above
prove the examples work; these prove each widget works whether or not any example happens to use it,
and a failure names the widget rather than a demo page containing it.

Tests derive from `WidgetTest`, which starts a harness around a bare `ImGuiAppConfig` whose
`OnRender` is the widget under test, and disposes it on cleanup:

```csharp
[TestClass]
public sealed class SwitchTests : WidgetTest
{
    private bool value;

    [TestMethod]
    public void Switch_ClickTogglesOn()
    {
        Start(() => ImGuiWidgets.Switch("Wi-Fi", ref value));
        Click("Wi-Fi");
        Assert.IsTrue(value);
    }
}
```

`WidgetTest` offers `Start`/`Step`, `Click`/`ClickFraction`/`DragAcross`/`Hover`, `IsVisible`,
`RectOf`/`CenterOf`, `AssertMarksItself`, `Mark`/`MarkSpan`, `Snapshot`/`PixelsChangedSince`/`BoundsOfDifference`,
`CreateTestTexture`, and the dialog helpers `FindDialogButtons`/`ClickDialogButton`/
`DismissOpenDialogs`.

Things that bite here, beyond the demo-suite list above:

- **Alignment helpers mark inside their scope.** `TextCentered`, `ImageCenteredWithin` and the rest
  leave a zero-width spacer as the last submitted item, so each marks its inner item before the
  scope closes, and a test measures them with `RectOf` like anything else. Hexa's
  `TextCenteredV/H/VH` submit no clean item, so their mark is the bounding box of the vertices they
  added. Keep `BoundsOfDifference` for asserting what was painted, not for finding a widget.
- **Every widget marks itself; `Mark` and `MarkSpan` are for caller content.** A test addresses a
  widget by its own name (its label or id, `{label}/{part}` for parts such as `Quantity/increment`,
  or a kind name such as `spinner` for an id-less one) and marks only what it draws itself: a
  card's body, a tree's leaves, a badge's host. Widgets that paint outside their last item go
  through the internal `DrawListProbe`: `BufferingBar` submits no item at all, and the Hexa
  breadcrumb, bezier editor and sequencer paint past the item they end on, so their mark takes in
  every vertex they added. `AssertMarksItself` is the check a new widget's suite starts with: every
  pixel the widget painted lies inside its own mark.
- **Latch return values.** A widget reports a click for the single frame it happens on, and `Click`
  renders a further frame after the release, so capture with `clicked |= ImGuiWidgets.Chip(...)`
  rather than a plain assignment.
- **Hexa's dialog managers are process-static.** A dialog left unanswered outlives the harness that
  showed it and is drawn again over the next test. Any suite that opens one calls
  `DismissOpenDialogs()` from a `[TestCleanup]`.
- **Some state is process-global and cannot be tested from here.** The pumpless animation-clock
  fallback (`TickAnimationClockIfUnpumped`) latches off as soon as any test in the assembly runs a
  pump, so it is covered by the unit tests around `EvaluateFallbackTick` instead.
- **The rasterizer follows a GPU's rules wherever Dear ImGui relies on them.** A pixel centre on
  an edge two triangles share goes to one of them (the top-left rule), and textures are sampled
  bilinearly with clamp-to-edge, which is how every `ktsu.ImGui.App` backend configures them unless
  an application calls `ImGuiApp.SetTextureFilter` with `TextureFilter.PixelArt`. ImGui
  draws every rectangle as two triangles and anti-aliases thick lines through its texture, so
  without the first a translucent rectangle shows its diagonal, and without the second a thick
  line comes out as a staircase with hard edges. The widget gallery is the quickest way to see a
  regression in either.
- **Dialog buttons are reached by geometry, not by name.** The dialog windows are marked (under
  `OpenFileDialog`, `RenameDialog` or a message box's title), but the buttons inside Hexa's sealed
  dialogs are not: `FindDialogButtons()` locates a message box's buttons by finding the lowest run of theme-blue
  pixels, and the file pickers — whose action row is not blue enough to find that way — are
  cancelled at a fixed offset from the picker window's corner, which is stable because the harness
  pins the viewport.
- **Where a click has to land was measured, not assumed.** The flame graph's bars sit in a band near
  the top of the graph rather than filling it; the sequencer's clips sit just under its header; the
  page indicator's dots do not divide its row into equal columns. Those coordinates are commented
  where they appear.

## Adding Components

### New Widget

1. Add class to `ImGui.Widgets/`
2. Follow existing widget patterns (static methods or instance classes)
3. Add a demo section to `examples/ImGuiWidgetsDemo/` as its own `<Widget>Demo.cs`:
   - The class owns its state, a parameterless static `Show()` and `ResetState()`, and an `Initialize()`
     only if it has start-up work. `ResetState()` restores every field a UI test can disturb, because
     the demo's statics outlive a harness.
   - Register it with one `new DemoSection(...)` line in `DemoSections.cs`, in the list for its tab.
     Do not touch `ImGuiWidgetsDemo.cs`: it is at the analyzers' class-coupling limit, which is why the
     registry exists. `DemoSectionRegistryTests` fails for a section class that is not registered.
   - Plain ImGui controls go through `DemoProbe` so tests can click them by name, and any accessor a
     test reads lives on the section's own class.
   - One section per class. No grouping classes that hold several unrelated sections.
4. Add an isolation suite to `tests/ImGui.Widgets.UITests/`
5. Add a tile to `tools/WidgetGallery/Catalog/` (`--check` reports widgets without one)

### New Language (Syntax Highlighting)

1. Add a `LanguageDefinition` to `SyntaxHighlighting/Languages/BuiltInLanguages.cs` and list it in `All`
2. Reuse the shared comment/string rule fields rather than re-declaring equivalent rules
3. Set `EmbeddedLanguages` to `BuiltInEmbeddedRules.Default` for a programming language, or `.Data` for a
   data format (no SQL rule); leave it empty only when the language has no comments or strings worth looking in
4. Add tokenizer tests to `tests/SyntaxHighlighting.Tests/CodeTokenizerTests.cs`
5. Add a snippet to `examples/ImGuiSyntaxHighlightingDemo/` if the language shows off something new

### New Embedded-Language Rule

1. Add the recognizer to `SyntaxHighlighting/Languages/EmbeddedContent.cs` — strict enough that prose is
   rejected, since a false positive recolors text that is not code
2. Add the `EmbeddedLanguageRule` to `BuiltInEmbeddedRules` and list it in `Default`/`Data` as appropriate
3. Choose `Hosts` deliberately: a rule whose recognizer could fire on English belongs in
   `EmbeddedHosts.StringLiteral` only, the way the SQL rule does
4. Add tests to `tests/SyntaxHighlighting.Tests/EmbeddedLanguageTests.cs`, including a negative one

### New Theme

1. Add theme definition to `ImGui.Styler/`
2. Test in `examples/ImGuiStylerDemo/`

### New Node Type

1. Decorate a class/struct with `[Node]` attribute
2. Add `[InputPin]` / `[OutputPin]` to properties/fields
3. Add `[NodeExecute]` to the execution method
4. Register with `AttributeBasedNodeFactory.RegisterNodeType<T>()`

Registration makes the node *drawable*, not runnable. Neither `ktsu.NodeGraph` nor `ktsu.ImGui.NodeEditor` invokes `[NodeExecute]` or `[NodeValidate]` — there is no evaluator, scheduler or dispatcher in either, and `[NodeBehavior]`'s execution mode, async, determinism and cacheability flags are read so an editor can display them. Running a graph is the host's job; see "Running a graph" in `NodeGraph/README.md`.

### Modifying ImGui.App

Changes affect all consumers. Test with all example applications.

## Code Style

- **Tabs** for indentation (not spaces)
- **File-scoped namespaces** with using directives inside
- **Explicit types** - no `var`
- **No `this.` qualifier**
- **Always use braces** for control flow
- **Primary constructors** when appropriate

All C# files require this header:

```csharp
// Copyright (c) ktsu.dev
// All rights reserved.
// Licensed under the MIT license.
```

## CI/CD

The iOS target framework is opt-in. `ImGui.App`, `ImGuiAppDemo.iOS` and `ImGui.App.iOS.SmokeTest`
add their `net10.0-ios` head only when `IncludeIosTargets` is `true` **and** the host is macOS;
otherwise `ImGui.App` cross-targets `net10.0;net9.0;net8.0` and the two app projects degrade to a
plain `net10.0` console exe. Only `.github/workflows/ios.yml` opts in, at job level, and it is the
only workflow that runs `dotnet workload install ios`. Without the gate, every macOS build widened
itself to `net10.0-ios` and failed with `NETSDK1147` before reaching a test, which is why macOS was
excluded from the test matrix (#327). If you add a step that has to build the iOS head, set
`IncludeIosTargets` — an environment variable works, MSBuild reads it as a property.

The test matrix in `dotnet.yml` fans out over Linux, Windows and macOS. The six UI suites run on
Linux only: they are the whole cost of the job, and the CPU rasterizer they drive measures the same
on either host. The `Test` step tests for Linux rather than against Windows, so any platform added
later gets that cheap treatment by default.

`.github/workflows/widget-gallery.yml` regenerates `docs/gallery/` once CI has passed on a push to
`main` (a `widget-gallery` job in `ci.yml` that `needs` the pipeline) and commits the images back as `[bot][skip ci] Regenerate the
widget gallery`. It pushes with `GITHUB_TOKEN`, which starts no workflow run, and the
`[bot][skip ci]` prefix keeps KtsuBuild from versioning it, so the commit neither loops nor cuts a
release. It must not go back to triggering on the push itself: the release job pushes its metadata
commit with a plain `git push` from the commit CI started on, so a gallery commit landing first
makes that push non-fast-forward and the release fails, which is what the first version did. It
must not become a `workflow_run` workflow either: that runs with the repository's token after a
fork's pull request too, which SonarCloud rejects as githubactions:S7631 and which failed the main
quality gate once already. The gallery only ever builds main.

Uses `scripts/PSBuild.psm1` PowerShell module for CI pipeline. Version increments are controlled by commit message tags: `[major]`, `[minor]`, `[patch]`, `[pre]`. Auto-generated files (VERSION.md, CHANGELOG.md, LICENSE.md) should not be manually edited. CI runs on Windows, publishes to NuGet, uses SonarQube for analysis.

A release that fails after its push to nuget.org leaves that version published but not tagged, and the next
release computes the same version again. nuget.org then answers `Conflict` for every package, which the release
step accepts, so the tag lands on the newer commit while the package on nuget.org is still the older code.
3.77.1 went out that way: its first run failed at the `packages.ktsu.dev` push (403), and the second, carrying
#720, tagged v3.77.1 without publishing it. After a release fails partway, check that the next one gets a new
version number, and if it doesn't, run CI by hand with `version-bump: patch` (a commit touching only
Markdown starts no CI run, since `ci.yml` ignores `**.md`).

## Code Quality

Do not add global suppressions for warnings. Use explicit suppression attributes with justifications when needed, with preprocessor defines only as fallback. Make the smallest, most targeted suppressions possible.
