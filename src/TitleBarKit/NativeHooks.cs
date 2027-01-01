using System;
using System.Drawing;
using System.Windows.Forms;

namespace TitleBarKit
{
    internal sealed class FormHook : NativeWindow
    {
        private readonly CustomTitleBar owner;

        public FormHook(CustomTitleBar owner)
        {
            this.owner = owner;
        }

        public void Default(ref Message m)
        {
            base.WndProc(ref m);
        }

        protected override void WndProc(ref Message m)
        {
            if (!owner.ProcessMessage(ref m)) base.WndProc(ref m);
        }
    }

    internal sealed class HitTransparentFilter : NativeWindow
    {
        private readonly Control control;
        private readonly Func<Point, bool> passThrough;

        public HitTransparentFilter(Control control, Func<Point, bool> passThrough)
        {
            this.control = control;
            this.passThrough = passThrough;

            control.HandleCreated += OnHandleCreated;
            control.HandleDestroyed += OnHandleDestroyed;
            if (control.IsHandleCreated) AssignHandle(control.Handle);
        }

        public void Detach()
        {
            control.HandleCreated -= OnHandleCreated;
            control.HandleDestroyed -= OnHandleDestroyed;
            ReleaseHandle();
        }

        private void OnHandleCreated(object sender, EventArgs e)
        {
            AssignHandle(control.Handle);
        }

        private void OnHandleDestroyed(object sender, EventArgs e)
        {
            ReleaseHandle();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_NCHITTEST && passThrough(Control.MousePosition))
            {
                m.Result = (IntPtr)NativeMethods.HTTRANSPARENT;
                return;
            }

            base.WndProc(ref m);
        }
    }
}

// source by l8z4
