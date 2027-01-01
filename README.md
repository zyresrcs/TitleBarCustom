# TitleBarCustom

**TitleBarCustom** is a small WinForms library that replaces the Windows title bar with your own. You design the title bar and the buttons in the designer, and the library takes care of dragging, resizing, maximizing, minimizing and closing.

It works with any button, with several forms at once, and needs no external library such as Guna.

```
Your form (Panel + 3 buttons)  --UseCustomTitleBar-->  TitleBarKit (window hook)
 titlebar / min / max / close                           drag, resize, snap layouts, buttons
```

The namespace and the assembly are called `TitleBarKit`.

---

## Features

Current implemented features include:

* One line setup: `this.UseCustomTitleBar(titlebar, minimizebtn, maximizebtn, closebtn);`
* Dragging from the title bar, edge and corner resizing, double-click to maximize and the system menu.
* Windows 11 snap layouts flyout when hovering the maximize button.
* Several forms at the same time, each one with its own instance.
* Any control as a button: `Button`, `PictureBox`, `Label`, `Panel`, and third-party control boxes such as Guna, which keep handling their own click.
* Drag area control: include or exclude any control of the title bar.
* Restores the exact window size after maximize and minimize.
* Rounded corners, dark frame, border color, bottom line and dimming when the window is inactive.
* Optional title label and icon bound to `Form.Text` and `Form.Icon`.
* Targets .NET Framework 4.6.2, 4.7.2, 4.8, 4.8.1 and .NET 8, 9, 10 and 11 (`-windows`).

---

## Quick Start

1. Put a `Panel` at the top of the form with `Dock = Top` and a height of 30 to 36. It is the title bar.
2. Inside it put three buttons (minimize, maximize, close) with `Dock = Right` and a width of 46.
3. Put your content in another panel with `Dock = Fill`.
4. In the constructor, right after `InitializeComponent();`:

```csharp
using TitleBarKit;

public Form1()
{
    InitializeComponent();
    this.UseCustomTitleBar(titlebar, minimizebtn, maximizebtn, closebtn);
}
```

That is all. The three buttons, dragging, double-click and resizing already work.

---

## Downloads

Each release has:

| File | Content |
|---|---|
| `TitleBarKit.x.y.z.nupkg` | NuGet package with every target, the right one is picked automatically |
| `TitleBarKit-x.y.z-dlls.zip` | One DLL per target framework |

Install from the package:

```powershell
dotnet pack src/TitleBarKit/TitleBarKit.csproj -c Release -o nupkg
```

Add the folder with the package as a package source in Visual Studio (Tools, NuGet Package Manager, Package Manager Settings) and install `TitleBarKit`. A project targeting .NET Framework 4.6.1 or older cannot use the library.

## Source

| Folder | What |
|---|---|
| `src/TitleBarKit/` | The library (C#, WinForms, multi-target) |
| `examples/` | A minimal form using the library |

Build it with `dotnet build -c Release` inside `src/TitleBarKit`. To use the source directly, add `TitleBarKit.csproj` to your solution and reference it from your project.

---

## Layout Guide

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

* The buttons must end up in the order **minimize, maximize, close** from left to right. If they come out reversed, select a button and use right-click, **Send to Back** or **Bring to Front**. The control that is furthest back sticks to the right edge, so the close button goes to the back.
* The content panel (`Fill`) must be at the front (**Bring to Front**) and the title bar (`Top`) behind it. If the content slides under the title bar, this is the reason.

### What not to do

* Do not set `FormBorderStyle = None`. The library manages it. With `None` you lose resizing and the snap layouts.
* Do not add `Click` handlers for close, minimize or maximize in the designer. The library already wires them. If you add your own, maximize fires twice and cancels itself.
* Do not cover the title bar with controls that are not part of it, because that area will not be draggable.
* Do not put a `MenuStrip` inside the title bar if you want to drag from there. Put it below.

---

## Usage Guide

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

### Several forms

Repeat the same line in every form with that form's controls. Each form gets its own instance, so they never interfere with each other.

### Forms that cannot maximize (dialogs)

Pass `null` where there is no button and set `MaximizeBox = false` in the form properties:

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

### Custom buttons (Guna and others)

The buttons can be any control. `ToolStrip` and `MenuStrip` items do not work because they are not controls.

* If the control type has "ControlBox" in its name (like the Guna ones), the library lets it handle its own click.
* For any other control that already performs its own action, tell the library:

```csharp
CustomTitleBar.Attach(this)
    .SetTitleBar(titlebar)
    .SetMinimizeButton(myButton)
    .SetMaximizeButton(maximizebtn)
    .SetCloseButton(closebtn)
    .LeaveClicksTo(myButton)
    .Apply();
```

* The library only paints (glyphs and colors) plain WinForms `Button` controls. Controls from other libraries keep their own look.
* The maximize button receives the click from Windows (that is what enables the snap layouts), so it does not receive normal mouse events. It does not trigger Guna's own hover effect either. The library changes its `BackColor` to simulate it.
* To use your own images, use a `PictureBox` for all three and set `MaximizeImage` and `RestoreImage` through `Configure`. Minimize and close have no automatic hover on a `PictureBox`.

### Drag areas

By default the title bar and the `Label`, `PictureBox` and plain panels inside it drag the window. Buttons and `LinkLabel` do not.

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

### Controlling the window from code

`CustomTitleBar.Attach(...)` returns the object, in case you want to drive the window from your own code:

```csharp
var titleBar = CustomTitleBar.Attach(this)
    .SetTitleBar(titlebar)
    .Apply();

titleBar.Minimize();
titleBar.ToggleMaximize();
titleBar.CloseWindow();
```

### Options

Change them with `.Configure(o => ...)` before `.Apply()`:

| Option | Default | What it does |
|---|---|---|
| `DarkMode` | `true` | Dark window frame |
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

---

## Troubleshooting

| Problem | Likely cause |
|---|---|
| Maximize does nothing or flickers | You have a maximize `Click` handler in the designer on top of the library. Delete it. |
| Buttons appear in reverse order | z-order. Use Send to Back or Bring to Front. |
| "already has a custom title bar attached" error | `Attach` was called twice on the same form. |
| "title bar control must be a child of the form" error | The title bar panel is not inside the form. Add it to `Controls` before calling. |
| Corners are not rounded | Rounded corners and the border color only exist on Windows 11. |
| No snap layouts flyout over maximize | Windows 11 only as well. |
| Cannot drag from an area | That control is not one of the dragging types. Use `IncludeInDrag`. |

---

## Notes

* Tested on .NET 11 with several forms open at once: maximize and restore, minimize and restore, double-click on the title bar and the maximize button, all keeping the original size.
* Not tested visually with a real mouse, with Guna controls, or on the other frameworks beyond compiling them.
* Not affiliated with Guna or Microsoft.

---

## Socials

<div align="center">

  <a href="https://discord.com/invite/cs7Jhuqaxd">Discord</a>
  &nbsp;|&nbsp;
  <a href="https://github.com/zyresrcs">GitHub</a>

</div>

---

<p align="center">
  Thanks for checking out <strong>TitleBarCustom</strong>.
</p>

<p align="center">
  src by l8z4
</p>

<!-- source by l8z4 -->
