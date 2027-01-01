using System.Windows.Forms;

namespace TitleBarKit
{
    public static class FormExtensions
    {
        public static CustomTitleBar UseCustomTitleBar(
            this Form form,
            Control titleBar,
            Control minimizeButton,
            Control maximizeButton,
            Control closeButton)
        {
            return CustomTitleBar.Attach(form, titleBar, minimizeButton, maximizeButton, closeButton);
        }
    }
}

// source by l8z4
