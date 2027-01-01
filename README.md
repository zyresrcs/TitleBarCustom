# TitleBarCustom

A WinForms library that replaces the Windows title bar with your own. You design the title bar and the buttons in the designer, and the library takes care of dragging, resizing, maximizing, minimizing and closing.

- No Guna or any other external library required.
- Works with several forms at the same time, each one with its own instance.
- Supports double-click on the title bar, the system menu, and the Windows 11 snap layouts flyout when hovering the maximize button.
- Targets .NET Framework 4.6.2, 4.7.2, 4.8, 4.8.1 and .NET 8, 9, 10 and 11 (`-windows`).

The namespace and the assembly are called `TitleBarKit`.

## Installation

### Option 1: source code (simplest)

1. Copy the `src/TitleBarKit` folder into your solution.
2. Right-click the solution, Add, Existing Project, and pick `TitleBarKit.csproj`.
3. In your project, right-click Dependencies (or References), Add Project Reference, and check `TitleBarKit`.

### Option 2: NuGet package (picks the right .NET version automatically)

Download `TitleBarKit.1.0.0.nupkg` from the Releases page, or build it yourself:

```powershell
dotnet pack src/TitleBarKit/TitleBarKit.csproj -c Release -o nupkg
```

Add the folder that contains the package as a package source in Visual Studio (Tools, NuGet Package Manager, Package Manager Settings) and install `TitleBarKit`. The package contains every target, and Visual Studio picks the one that matches your project.

### Option 3: loose DLL

Download the zip from the Releases page and take the DLL from the folder that matches your project, for example `net48` or `net8.0-windows`. A project targeting .NET Framework 4.6.1 or older cannot use the library.

## Quick start

### 1. Design the form

1. Put a `Panel` at the top. It will be the title bar. Set `Dock = Top` and a height between 30 and 36.
2. Inside the panel put three buttons: minimize, maximize and close. Set `Dock = Right` and a width of 46 on all of them.
3. Optional: a `PictureBox` with `Dock = Left` for the app icon, and a `Label` with `Dock = Left` or `Fill` for the title.
4. Your app content goes in another panel with `Dock = Fill`.

### 2. One line of code

In the constructor, right after `InitializeComponent();`:

```csharp
using TitleBarKit;

public Form1()
{
    InitializeComponent();
    this.UseCustomTitleBar(titlebar, minimizebtn, maximizebtn, closebtn);
}
```

That is all. The three buttons, dragging, double-click and resizing already work.

## Layout recommendations

### Use Dock instead of fixed positions

With `Dock` the title bar and the buttons adapt on their own when the window is resized or maximized. With fixed positions or `Anchor` the buttons drift.

| Control | Recommended Dock |
|---|---|
| Title bar (`Panel`) | `Top` |
| Close, maximize and minimize buttons | `Right` |
| App icon (`PictureBox`) | `Left` |
| Title (`Label`) | `Left` or `Fill` |
| Window content | `Fill` |

### Control order matters

WinForms lays out docked controls according to their z-order:

- The buttons must end up in the order **minimize, maximize, close** from left to right. If they come out reversed, select a button and use right-click, **Send to Back** or **Bring to Front**. The control that is furthest back sticks to the right edge, so the close button goes to the back.
- The content panel (`Fill`) must be at the front (**Bring to Front**) and the title bar (`Top`) behind it. If the content slides under the title bar, this is the reason.

### What NOT to do

- **Do not set `FormBorderStyle = None`.** The library manages it. With `None` you lose resizing and the Windows 11 snap layouts.
- **Do not add `Click` handlers for close, minimize or maximize in the designer.** The library already wires them. If you add your own, maximize fires twice and cancels itself.
- **Do not cover the title bar with controls that are not part of it**, because that area will not be draggable.
- **Do not put a `MenuStrip` inside the title bar** if you want to drag from there. Put it below.

### Title and icon

Set the form `Text` and `Icon` properties. To show them in your title bar:

```csharp
CustomTitleBar.Attach(this)
    .SetTitleBar(titlebar)
    .SetMinimizeButton(minimizebtn)
    .SetMaximizeButton(maximizebtn)
    .SetCloseButton(closebtn)
    .BindTitle(titleLabel)
    .BindIcon(appIcon)
    .Apply();
```

The `Label` stays in sync with `Form.Text`, and the `PictureBox` shows the form icon.

## Several forms

Repeat the same line in every form with that form's controls:

```csharp
this.UseCustomTitleBar(titlebar, minimizebtn, maximizebtn, closebtn);
```

Each form gets its own instance, so they never interfere with each other.

## Forms that cannot maximize (dialogs)

Pass `null` where there is no button and disable maximizing in the form properties (`MaximizeBox = false`):

```csharp
this.UseCustomTitleBar(titlebar, minimizebtn, null, closebtn);
```

To also disable resizing:

```csharp
CustomTitleBar.Attach(this)
    .SetTitleBar(titlebar)
    .SetCloseButton(closebtn)
    .Configure(o => o.AllowResize = false)
    .Apply();
```

## Custom buttons (Guna and others)

The buttons can be any control (`Button`, `PictureBox`, `Label`, `Panel`, `GunaControlBox`...). `ToolStrip` and `MenuStrip` items do not work because they are not controls.

- If the control type has "ControlBox" in its name (like the Guna ones), the library lets it handle its own click.
- For any other control that already performs its own action, tell the library:

```csharp
CustomTitleBar.Attach(this)
    .SetTitleBar(titlebar)
    .SetMinimizeButton(myButton)
    .SetMaximizeButton(maximizebtn)
    .SetCloseButton(closebtn)
    .LeaveClicksTo(myButton)
    .Apply();
```

- The library only paints (glyphs and colors) plain WinForms `Button` controls. Controls from other libraries keep their own look.
- The maximize button receives the click from Windows (that is what enables the Windows 11 snap layouts), so it does not receive normal mouse events. It does not trigger Guna's own hover effect either. The library changes its `BackColor` to simulate it.
- To use your own images, use a `PictureBox` for all three and set `MaximizeImage` and `RestoreImage` through `Configure`. Minimize and close have no automatic hover on a `PictureBox`.

## Drag areas

By default the title bar and the `Label`, `PictureBox` and plain panels inside it drag the window. Buttons and `LinkLabel` do not. To change that:

```csharp
CustomTitleBar.Attach(this)
    .SetTitleBar(titlebar)
    .SetMinimizeButton(minimizebtn)
    .SetMaximizeButton(maximizebtn)
    .SetCloseButton(closebtn)
    .ExcludeFromDrag(searchBox)
    .IncludeInDrag(customPanel)
    .Apply();
```

Controls added to the title bar after `Apply()` are picked up automatically.

## Options

Change them with `.Configure(o => ...)` before `.Apply()`:

| Option | Default | What it does |
|---|---|---|
| `DarkMode` | `true` | Dark window frame (Windows 10 and 11) |
| `RoundedCorners` | `true` | Rounded corners (Windows 11 only) |
| `AllowResize` | `true` | Allows resizing the window |
| `TrimDesignerCaption` | `true` | Removes the native title bar height the designer included |
| `WireButtonClicks` | `true` | The library wires the button clicks |
| `StyleButtons` | `true` | Paints plain WinForms `Button` controls with glyphs |
| `ShowBottomLine` | `true` | Draws a line below the title bar |
| `DimWhenInactive` | `true` | Dims texts and buttons when the window loses focus |
| `WindowBorderColor` | dark gray | Window border color (Windows 11) |
| `BottomLineColor` | dark gray | Color of the bottom line |
| `InactiveForeColor` | gray | Text color when inactive |
| `ButtonForeColor` | white | Button glyph color |
| `ButtonHoverColor`, `ButtonPressedColor` | grays | Colors on hover and on press |
| `CloseHoverColor`, `ClosePressedColor` | reds | Same, for the close button |
| `GlyphFont` | Segoe MDL2 Assets 7.5 | Glyph font |
| `MinimizeGlyph`, `MaximizeGlyph`, `RestoreGlyph`, `CloseGlyph` | Windows glyphs | The button icons |
| `MaximizeImage`, `RestoreImage` | none | Images when the button is a `PictureBox` |

Example:

```csharp
CustomTitleBar.Attach(this)
    .SetTitleBar(titlebar)
    .SetMinimizeButton(minimizebtn)
    .SetMaximizeButton(maximizebtn)
    .SetCloseButton(closebtn)
    .Configure(o =>
    {
        o.DarkMode = false;
        o.ShowBottomLine = false;
        o.ButtonHoverColor = Color.LightGray;
    })
    .Apply();
```

## Controlling the window from code

`CustomTitleBar.Attach(...)` returns the object, in case you want to drive the window from your own code:

```csharp
var titleBar = CustomTitleBar.Attach(this)
    .SetTitleBar(titlebar)
    .Apply();

titleBar.Minimize();
titleBar.ToggleMaximize();
titleBar.CloseWindow();
```

## Troubleshooting

| Problem | Likely cause |
|---|---|
| Maximize does nothing or flickers | You have a maximize `Click` handler in the designer on top of the library. Delete it. |
| Buttons appear in reverse order | z-order. Use Send to Back or Bring to Front (see above). |
| "already has a custom title bar attached" error | `Attach` was called twice on the same form. |
| "title bar control must be a child of the form" error | The title bar panel is not inside the form. Add it to `Controls` before calling. |
| Corners are not rounded | Rounded corners and the border color only exist on Windows 11. |
| No snap layouts flyout over maximize | Windows 11 only as well. |
| Cannot drag from an area | That control is not one of the dragging types. Use `IncludeInDrag`. |

## Testing status

Tested on .NET 11 with several forms open at once: maximize and restore, minimize and restore, double-click on the title bar and the maximize button, all keeping the original size. Not tested visually with a real mouse, with Guna controls, or on the other frameworks beyond compiling them.

<!-- source by l8z4 -->
