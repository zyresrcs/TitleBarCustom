using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TitleBarKit
{
    public sealed class CustomTitleBar : IDisposable
    {
        private static readonly ConditionalWeakTable<Form, CustomTitleBar> Registry =
            new ConditionalWeakTable<Form, CustomTitleBar>();

        private readonly Form form;
        private readonly TitleBarOptions options = new TitleBarOptions();

        private readonly HashSet<Control> dragIncluded = new HashSet<Control>();
        private readonly HashSet<Control> dragExcluded = new HashSet<Control>();
        private readonly HashSet<Control> selfHandled = new HashSet<Control>();
        private readonly HashSet<Control> filtered = new HashSet<Control>();
        private readonly List<HitTransparentFilter> filters = new List<HitTransparentFilter>();
        private readonly Dictionary<Control, Color> activeColors = new Dictionary<Control, Color>();

        private FormHook hook;
        private Control titleBar;
        private Control minimizeButton;
        private Control maximizeButton;
        private Control closeButton;
        private Label titleLabel;
        private PictureBox iconBox;

        private bool applied;
        private bool disposed;
        private bool captionTrimmed;
        private bool wasNotNormal;
        private bool maxHover;
        private bool maxPressed;
        private Color maxNormalColor = Color.Transparent;
        private Size normalSize;

        private CustomTitleBar(Form form)
        {
            this.form = form;
        }

        public static CustomTitleBar Attach(Form form)
        {
            if (form == null) throw new ArgumentNullException("form");

            CustomTitleBar existing;
            if (Registry.TryGetValue(form, out existing))
                throw new InvalidOperationException("This form already has a custom title bar attached.");

            var instance = new CustomTitleBar(form);
            Registry.Add(form, instance);
            return instance;
        }

        public static CustomTitleBar Attach(Form form, Control titleBar, Control minimize, Control maximize, Control close)
        {
            return Attach(form)
                .SetTitleBar(titleBar)
                .SetMinimizeButton(minimize)
                .SetMaximizeButton(maximize)
                .SetCloseButton(close)
                .Apply();
        }

        public TitleBarOptions Options
        {
            get { return options; }
        }

        public bool IsMaximized
        {
            get { return form.WindowState == FormWindowState.Maximized; }
        }

        public CustomTitleBar SetTitleBar(Control control)
        {
            EnsureNotApplied();
            titleBar = control;
            return this;
        }

        public CustomTitleBar SetMinimizeButton(Control control)
        {
            EnsureNotApplied();
            minimizeButton = control;
            return this;
        }

        public CustomTitleBar SetMaximizeButton(Control control)
        {
            EnsureNotApplied();
            maximizeButton = control;
            return this;
        }

        public CustomTitleBar SetCloseButton(Control control)
        {
            EnsureNotApplied();
            closeButton = control;
            return this;
        }

        public CustomTitleBar BindTitle(Label label)
        {
            EnsureNotApplied();
            titleLabel = label;
            return this;
        }

        public CustomTitleBar BindIcon(PictureBox box)
        {
            EnsureNotApplied();
            iconBox = box;
            return this;
        }

        public CustomTitleBar IncludeInDrag(params Control[] controls)
        {
            foreach (Control c in controls)
            {
                dragExcluded.Remove(c);
                dragIncluded.Add(c);
            }

            return this;
        }

        public CustomTitleBar ExcludeFromDrag(params Control[] controls)
        {
            foreach (Control c in controls)
            {
                dragIncluded.Remove(c);
                dragExcluded.Add(c);
            }

            return this;
        }

        public CustomTitleBar LeaveClicksTo(params Control[] controls)
        {
            foreach (Control c in controls) selfHandled.Add(c);
            return this;
        }

        public CustomTitleBar Configure(Action<TitleBarOptions> configure)
        {
            EnsureNotApplied();
            if (configure != null) configure(options);
            return this;
        }

        public CustomTitleBar Apply()
        {
            if (applied) return this;

            if (titleBar == null)
                throw new InvalidOperationException("A title bar control must be set before calling Apply.");

            if (titleBar == form || !form.Contains(titleBar))
                throw new InvalidOperationException("The title bar control must be a child of the form.");

            applied = true;

            form.FormBorderStyle = options.AllowResize ? FormBorderStyle.Sizable : FormBorderStyle.FixedSingle;
            form.ControlBox = true;
            if (minimizeButton != null) form.MinimizeBox = true;
            if (maximizeButton != null && options.AllowResize) form.MaximizeBox = true;
            if (!options.AllowResize) form.MaximizeBox = false;
            form.Padding = Padding.Empty;

            SetupButtons();
            SetupTitleAndIcon();
            AttachFilters(titleBar);
            CaptureActiveColors();

            if (options.ShowBottomLine) titleBar.Paint += OnTitleBarPaint;

            form.Activated += OnFormActivated;
            form.Deactivate += OnFormDeactivate;
            form.SizeChanged += OnFormSizeChanged;
            form.HandleCreated += OnFormHandleCreated;
            form.HandleDestroyed += OnFormHandleDestroyed;
            form.Disposed += OnFormDisposed;

            if (form.IsHandleCreated) Install();

            return this;
        }

        public void Minimize()
        {
            form.WindowState = FormWindowState.Minimized;
        }

        public void ToggleMaximize()
        {
            if (!form.MaximizeBox) return;

            form.WindowState = form.WindowState == FormWindowState.Maximized
                ? FormWindowState.Normal
                : FormWindowState.Maximized;
        }

        public void CloseWindow()
        {
            form.Close();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;

            foreach (HitTransparentFilter filter in filters) filter.Detach();
            filters.Clear();
            filtered.Clear();

            if (hook != null)
            {
                hook.ReleaseHandle();
                hook = null;
            }

            if (applied)
            {
                form.Activated -= OnFormActivated;
                form.Deactivate -= OnFormDeactivate;
                form.SizeChanged -= OnFormSizeChanged;
                form.HandleCreated -= OnFormHandleCreated;
                form.HandleDestroyed -= OnFormHandleDestroyed;
                form.Disposed -= OnFormDisposed;
                form.Load -= OnFormLoadTrim;
                if (titleBar != null) titleBar.Paint -= OnTitleBarPaint;
            }

            Registry.Remove(form);
        }

        private void EnsureNotApplied()
        {
            if (applied) throw new InvalidOperationException("The title bar has already been applied.");
        }

        private void SetupButtons()
        {
            if (options.StyleButtons)
            {
                StyleCaptionButton(minimizeButton, options.MinimizeGlyph, false);
                StyleCaptionButton(maximizeButton, options.MaximizeGlyph, false);
                StyleCaptionButton(closeButton, options.CloseGlyph, true);
            }

            if (maximizeButton != null) maxNormalColor = maximizeButton.BackColor;

            if (!options.WireButtonClicks) return;

            if (minimizeButton != null && !HandlesItself(minimizeButton)) minimizeButton.Click += (s, e) => Minimize();
            if (maximizeButton != null && !HandlesItself(maximizeButton)) maximizeButton.Click += (s, e) => ToggleMaximize();
            if (closeButton != null && !HandlesItself(closeButton)) closeButton.Click += (s, e) => CloseWindow();
        }

        private bool HandlesItself(Control control)
        {
            if (selfHandled.Contains(control)) return true;
            return control.GetType().Name.IndexOf("ControlBox", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void StyleCaptionButton(Control control, string glyph, bool isClose)
        {
            if (control == null || control.GetType() != typeof(Button)) return;
            var button = (Button)control;

            button.Image = null;
            button.BackgroundImage = null;
            button.Text = glyph;
            button.Font = options.GlyphFont;
            button.TextAlign = ContentAlignment.MiddleCenter;
            button.ForeColor = options.ButtonForeColor;
            button.BackColor = Color.Transparent;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = isClose ? options.CloseHoverColor : options.ButtonHoverColor;
            button.FlatAppearance.MouseDownBackColor = isClose ? options.ClosePressedColor : options.ButtonPressedColor;
            button.TabStop = false;
        }

        private void SetupTitleAndIcon()
        {
            if (titleLabel != null)
            {
                titleLabel.Text = form.Text;
                form.TextChanged += (s, e) => titleLabel.Text = form.Text;
            }

            if (iconBox != null)
            {
                Icon icon = form.Icon ?? SystemIcons.Application;
                iconBox.SizeMode = PictureBoxSizeMode.Zoom;
                iconBox.Image = icon.ToBitmap();
            }
        }

        private void CaptureActiveColors()
        {
            activeColors.Clear();

            foreach (Control c in new[] { minimizeButton, maximizeButton, closeButton })
                if (c != null) activeColors[c] = c.ForeColor;

            CaptureLabels(titleBar);
        }

        private void CaptureLabels(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                if (child is Label) activeColors[child] = child.ForeColor;
                CaptureLabels(child);
            }
        }

        private void SetActiveLook(bool active)
        {
            if (disposed || !options.DimWhenInactive) return;

            foreach (KeyValuePair<Control, Color> item in activeColors)
                item.Key.ForeColor = active ? item.Value : options.InactiveForeColor;
        }

        private void AttachFilters(Control control)
        {
            if (!filtered.Add(control)) return;

            filters.Add(new HitTransparentFilter(control, ShouldPassThrough(control)));
            control.ControlAdded += OnChildAdded;

            foreach (Control child in control.Controls) AttachFilters(child);
        }

        private Func<Point, bool> ShouldPassThrough(Control control)
        {
            return screenPoint =>
            {
                if (disposed) return false;
                if (IsTopResizeEdge(form.PointToClient(screenPoint))) return true;
                if (control == maximizeButton) return form.MaximizeBox;
                return IsDragArea(control);
            };
        }

        private void OnChildAdded(object sender, ControlEventArgs e)
        {
            if (!disposed) AttachFilters(e.Control);
        }

        private bool IsTopResizeEdge(Point clientPoint)
        {
            return options.AllowResize
                && form.WindowState == FormWindowState.Normal
                && clientPoint.Y < NativeMethods.FrameY;
        }

        private bool IsDragArea(Control c)
        {
            if (c == minimizeButton || c == maximizeButton || c == closeButton) return false;
            if (c == titleBar) return true;
            if (dragExcluded.Contains(c)) return false;
            if (dragIncluded.Contains(c)) return true;
            if (c is LinkLabel) return false;

            Type type = c.GetType();
            return c is Label
                || c is PictureBox
                || type == typeof(Panel)
                || type == typeof(FlowLayoutPanel)
                || type == typeof(TableLayoutPanel);
        }

        private void OnFormHandleCreated(object sender, EventArgs e)
        {
            Install();
        }

        private void OnFormHandleDestroyed(object sender, EventArgs e)
        {
            if (hook != null) hook.ReleaseHandle();
        }

        private void OnFormDisposed(object sender, EventArgs e)
        {
            Dispose();
        }

        private void Install()
        {
            if (disposed) return;

            if (hook == null) hook = new FormHook(this);
            if (hook.Handle != form.Handle)
            {
                hook.ReleaseHandle();
                hook.AssignHandle(form.Handle);
            }

            SetDwm(NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE,
                options.RoundedCorners ? NativeMethods.DWMWCP_ROUND : NativeMethods.DWMWCP_DEFAULT);
            SetDwm(NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, options.DarkMode ? 1 : 0);
            SetDwm(NativeMethods.DWMWA_BORDER_COLOR, NativeMethods.ToColorRef(options.WindowBorderColor));

            NativeMethods.SetWindowPos(
                form.Handle,
                IntPtr.Zero,
                0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOZORDER
                | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_FRAMECHANGED);

            if (form.Created) TrimCaption();
            else form.Load += OnFormLoadTrim;

            UpdateMaximizeVisual();
        }

        private void SetDwm(int attribute, int value)
        {
            NativeMethods.DwmSetWindowAttribute(form.Handle, attribute, ref value, sizeof(int));
        }

        private void OnFormLoadTrim(object sender, EventArgs e)
        {
            form.Load -= OnFormLoadTrim;
            TrimCaption();
        }

        private void TrimCaption()
        {
            if (captionTrimmed || !options.TrimDesignerCaption) return;
            captionTrimmed = true;

            if (form.WindowState != FormWindowState.Normal) return;
            form.Height -= NativeMethods.GetSystemMetrics(NativeMethods.SM_CYCAPTION) + NativeMethods.FrameY;
        }

        internal bool ProcessMessage(ref Message m)
        {
            switch (m.Msg)
            {
                case NativeMethods.WM_WINDOWPOSCHANGED:
                    TrackRestore();
                    return false;

                case NativeMethods.WM_NCCALCSIZE:
                    if (m.WParam == IntPtr.Zero) return false;
                    RemoveNativeTitleBar(ref m);
                    return true;

                case NativeMethods.WM_NCHITTEST:
                    hook.Default(ref m);
                    if (m.Result == (IntPtr)NativeMethods.HTCLIENT) m.Result = (IntPtr)HitTest(m.LParam);
                    return true;

                case NativeMethods.WM_NCMOUSEMOVE:
                    bool overMax = m.WParam == (IntPtr)NativeMethods.HTMAXBUTTON;
                    SetMaximizeState(overMax, overMax && maxPressed);
                    if (overMax) TrackNonClientLeave();
                    return false;

                case NativeMethods.WM_NCMOUSELEAVE:
                    SetMaximizeState(false, false);
                    return false;

                case NativeMethods.WM_NCLBUTTONDOWN:
                case NativeMethods.WM_NCLBUTTONDBLCLK:
                    if (m.WParam != (IntPtr)NativeMethods.HTMAXBUTTON) return false;
                    SetMaximizeState(true, true);
                    m.Result = IntPtr.Zero;
                    return true;

                case NativeMethods.WM_NCLBUTTONUP:
                    if (m.WParam != (IntPtr)NativeMethods.HTMAXBUTTON) return false;
                    bool clicked = maxPressed;
                    SetMaximizeState(false, false);
                    if (clicked) ToggleMaximize();
                    m.Result = IntPtr.Zero;
                    return true;
            }

            return false;
        }

        private void RemoveNativeTitleBar(ref Message m)
        {
            int originalTop = Marshal.PtrToStructure<NativeMethods.RECT>(m.LParam).Top;
            hook.Default(ref m);

            NativeMethods.RECT client = Marshal.PtrToStructure<NativeMethods.RECT>(m.LParam);
            client.Top = originalTop;

            if (NativeMethods.IsZoomed(form.Handle))
            {
                client.Top += NativeMethods.FrameY;

                var data = new NativeMethods.APPBARDATA { cbSize = Marshal.SizeOf(typeof(NativeMethods.APPBARDATA)) };
                long state = NativeMethods.SHAppBarMessage(NativeMethods.ABM_GETSTATE, ref data).ToInt64();
                if ((state & NativeMethods.ABS_AUTOHIDE) != 0) client.Bottom -= 1;
            }

            Marshal.StructureToPtr(client, m.LParam, false);
            m.Result = IntPtr.Zero;
        }

        private int HitTest(IntPtr lParam)
        {
            long value = lParam.ToInt64();
            Point screenPoint = new Point((short)(value & 0xFFFF), (short)((value >> 16) & 0xFFFF));
            Point clientPoint = form.PointToClient(screenPoint);

            if (IsTopResizeEdge(clientPoint))
            {
                if (clientPoint.X < NativeMethods.FrameX * 2) return NativeMethods.HTTOPLEFT;
                if (clientPoint.X >= form.ClientSize.Width - NativeMethods.FrameX * 2) return NativeMethods.HTTOPRIGHT;
                return NativeMethods.HTTOP;
            }

            if (maximizeButton != null
                && form.MaximizeBox
                && maximizeButton.Visible
                && ScreenBounds(maximizeButton).Contains(screenPoint))
                return NativeMethods.HTMAXBUTTON;

            Control hit = titleBar;
            if (!ScreenBounds(hit).Contains(screenPoint)) return NativeMethods.HTCLIENT;

            while (true)
            {
                Control child = hit.GetChildAtPoint(hit.PointToClient(screenPoint), GetChildAtPointSkip.Invisible);
                if (child == null) break;
                hit = child;
            }

            return IsDragArea(hit) ? NativeMethods.HTCAPTION : NativeMethods.HTCLIENT;
        }

        private static Rectangle ScreenBounds(Control c)
        {
            return c.RectangleToScreen(c.ClientRectangle);
        }

        private void TrackNonClientLeave()
        {
            var data = new NativeMethods.TRACKMOUSEEVENT
            {
                cbSize = Marshal.SizeOf(typeof(NativeMethods.TRACKMOUSEEVENT)),
                dwFlags = NativeMethods.TME_LEAVE | NativeMethods.TME_NONCLIENT,
                hwndTrack = form.Handle
            };

            NativeMethods.TrackMouseEvent(ref data);
        }

        private void SetMaximizeState(bool hover, bool pressed)
        {
            if (maximizeButton == null) return;
            if (hover == maxHover && pressed == maxPressed) return;

            maxHover = hover;
            maxPressed = pressed;

            maximizeButton.BackColor = pressed ? options.ButtonPressedColor
                                     : hover ? options.ButtonHoverColor
                                     : maxNormalColor;
        }

        private void TrackRestore()
        {
            IntPtr handle = form.Handle;
            bool normal = !NativeMethods.IsZoomed(handle) && !NativeMethods.IsIconic(handle);

            if (!normal && !wasNotNormal)
            {
                var placement = new NativeMethods.WINDOWPLACEMENT
                {
                    length = Marshal.SizeOf(typeof(NativeMethods.WINDOWPLACEMENT))
                };

                if (NativeMethods.GetWindowPlacement(handle, ref placement))
                {
                    NativeMethods.RECT r = placement.rcNormalPosition;
                    normalSize = new Size(r.Right - r.Left, r.Bottom - r.Top);
                }
            }
            else if (normal && wasNotNormal)
            {
                form.BeginInvoke(new MethodInvoker(FixRestoredSize));
            }

            wasNotNormal = !normal;
        }

        private void FixRestoredSize()
        {
            if (disposed || form.IsDisposed || !form.IsHandleCreated) return;

            IntPtr handle = form.Handle;
            if (NativeMethods.IsZoomed(handle) || NativeMethods.IsIconic(handle) || normalSize.IsEmpty) return;

            NativeMethods.RECT r;
            NativeMethods.GetWindowRect(handle, out r);
            int extraWidth = r.Right - r.Left - normalSize.Width;
            int extraHeight = r.Bottom - r.Top - normalSize.Height;

            bool inflated = extraWidth >= 0 && extraWidth <= 64
                         && extraHeight >= 0 && extraHeight <= 96
                         && (extraWidth > 0 || extraHeight > 0);
            if (!inflated) return;

            NativeMethods.SetWindowPos(
                handle,
                IntPtr.Zero,
                0, 0, normalSize.Width, normalSize.Height,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE);
        }

        private void UpdateMaximizeVisual()
        {
            if (maximizeButton == null) return;

            bool maximized = form.WindowState == FormWindowState.Maximized;

            if (maximizeButton.GetType() == typeof(Button) && options.StyleButtons)
            {
                var button = (Button)maximizeButton;
                button.Text = maximized ? options.RestoreGlyph : options.MaximizeGlyph;
                return;
            }

            var picture = maximizeButton as PictureBox;
            if (picture != null)
            {
                Image image = maximized ? options.RestoreImage : options.MaximizeImage;
                if (image != null) picture.Image = image;
            }
        }

        private void OnFormSizeChanged(object sender, EventArgs e)
        {
            if (!disposed) UpdateMaximizeVisual();
        }

        private void OnFormActivated(object sender, EventArgs e)
        {
            SetActiveLook(true);
        }

        private void OnFormDeactivate(object sender, EventArgs e)
        {
            SetActiveLook(false);
        }

        private void OnTitleBarPaint(object sender, PaintEventArgs e)
        {
            var control = sender as Control;
            if (control == null) return;

            using (var pen = new Pen(options.BottomLineColor))
            {
                e.Graphics.DrawLine(pen, 0, control.Height - 1, control.Width, control.Height - 1);
            }
        }
    }
}

// source by l8z4
