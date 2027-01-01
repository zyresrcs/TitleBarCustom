using System.Drawing;
using System.Windows.Forms;

namespace TitleBarKit
{
    public class UsageExampleForm : Form
    {
        private readonly Panel titlebar = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = Color.FromArgb(24, 24, 24) };
        private readonly Button minimizebtn = new Button { Dock = DockStyle.Right, Width = 46 };
        private readonly Button maximizebtn = new Button { Dock = DockStyle.Right, Width = 46 };
        private readonly Button closebtn = new Button { Dock = DockStyle.Right, Width = 46 };

        public UsageExampleForm()
        {
            titlebar.Controls.Add(minimizebtn);
            titlebar.Controls.Add(maximizebtn);
            titlebar.Controls.Add(closebtn);
            Controls.Add(titlebar);

            this.UseCustomTitleBar(titlebar, minimizebtn, maximizebtn, closebtn);
        }
    }
}

// source by l8z4
