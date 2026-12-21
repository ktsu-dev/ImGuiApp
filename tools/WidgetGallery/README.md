# Widget gallery

Renders every widget in `ktsu.ImGui.Widgets` headlessly, one picture per widget, and composites the
pictures into captioned gallery images for the README. It also renders a preview of every built-in
`ktsu.ImGui.Styler` theme, and a screen of each themed widget package (Bulkhead, Sortie, Phosphor and
Monsoon) with every one of its widgets. It runs on the same CPU rasterizer as the UI test suites, so it needs no
window, no GPU and no display.

```bash
dotnet run -c Release --project tools/WidgetGallery -- --material-icons path/to/MaterialSymbolsOutlined.ttf
```

A full run takes about fifteen seconds and writes to `docs/gallery/`:

| File | What it is |
|---|---|
| `widgets/<name>.png` | One tile per widget, cropped to what it drew plus an 8 px margin |
| `widgets.png` | Every tile, grouped under the README's feature-list headings |
| `widgets-<group>.png` | One sheet per group, for a README that shows a group at a time |
| `themes/<name>.png` | One preview per built-in theme: a small window of standard controls drawn in it |
| `themes.png` | Every theme preview, dark themes first, then light |
| `looks/<package>.png` | Each themed package's screen: Bulkhead, Sortie in standby and emergency, Phosphor in green and amber, and Monsoon |

Options: `--out <dir>`, `--only <text>` (capture matching widget tiles only, and skip the composites,
the theme previews and the package screens), `--themes` (render only the theme previews and their
sheet), `--looks` (render only the package screens), `--width
<pixels>` for the composites, and `--check`, which reports any `ImGuiWidgets` member with no tile and
exits 1 if there is one.

## Regenerated on main

`.github/workflows/widget-gallery.yml` reruns the tool whenever CI passes on a push to `main`, and
commits `docs/gallery/` back when the pictures changed. A pull request therefore
does not need to commit regenerated images, though it may to show a change in review. The workflow
downloads a pinned copy of Material Symbols Outlined, so the icon-font tiles render real glyphs there.

## Adding a widget

Add a `GalleryEntry` to the file in `Catalog/` for its group, and name the `ImGuiWidgets` members it
shows in `Covers`. `--check` fails until a new widget has a tile, so a widget that lands later is
reported rather than silently missing. A member that is not a widget (a helper, a state class) goes
in `CatalogCoverage.NotWidgets` with the reason.

An entry draws its widget as a test would, and can then:

- `Bounds`: draw inside a child region of that size, for a widget that fills whatever space it gets.
- `Interact`: hover, click or show something before the picture is taken (`Combo` opens its popup,
  `Tooltip` hovers, the dialogs call `Show`).
- `Cleanup`: close whatever `Interact` opened. Hexa's dialogs are process-static, so a dialog left
  open would be drawn over every later dialog's tile.
- `InComposite = false`: write the tile but leave it out of the composites.

## Theme previews

`ThemeGallery` draws the same window once per theme in `Theme.AllThemes`: a focused title bar, tabs,
a button, a checkbox, a slider, a combo, a text field, a progress bar and an open header with a
selected row. Each preview is a fixed 272 by 214 pixels, so four fit across the default sheet width.
A theme added to `ktsu.ThemeProvider` gets a preview on the next run with nothing to register here.

## Package screens

`LookGallery` photographs the Sortie, Phosphor and Monsoon demos through their own `BuildConfig`, the
same entry point their UI tests use, so a picture is exactly what running the demo shows. Each demo
grants the gallery `InternalsVisibleTo` for that, and sets `PolyUseEmbeddedAttribute` so its Polyfill
types stay out of the gallery's view. The Bulkhead demo shows its widgets one sidebar section at a
time, so `LookGallery` draws its own Bulkhead panel with every widget at once. A widget added to one
of these packages belongs in its demo (or, for Bulkhead, in `LookGallery.DrawBulkhead`) to show up here.

## How a tile is cropped

Each entry is drawn alone in a fresh harness. The crop is the union of the layout rectangle ImGui
reports around everything the entry submitted and the pixels that changed compared with a frame
drawn without it. The first catches widgets drawn in the window's own colour; the second catches
popups, tooltips and dialogs drawn outside the layout.

## Things to know

- **Fonts.** The harness renders in Dear ImGui's built-in bitmap font and never calls
  `OnConfigureFonts`. The gallery loads `ImGuiApp`'s own Nerd Font from `OnStart` instead, so the
  pictures look like an application does. The Material icon font is not in the repository; without
  `--material-icons` the date picker, file tree and file dialogs show placeholder glyphs. Pass
  Material Symbols Outlined (`google/material-design-icons`, `variablefont/`) rather than the older
  `MaterialIcons-Regular.ttf`: Hexa's icon constants are Material Symbols code points, and the older
  font has no glyph for some of them, the file dialogs' file icon (U+E66D) among them. When the font
  is given, the Nerd Font is kept out of the Private Use Area, because it has glyphs of its own at
  code points Material uses and the first font to have a glyph wins.
- **The file tree and pickers list the machine's drives.** They are opened on a generated sample
  folder, but their sidebars show whatever mounts the generating machine has.
- **Sample image.** Widgets that show an image get a generated sunset, not `ktsu.png`, which arrives
  as a Git LFS pointer in some checkouts.
- **Native asserts end the process.** A widget that trips a Dear ImGui assert (for example, a
  `HandleTrack` with nothing submitted after it) aborts the run rather than failing one tile.
