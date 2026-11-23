
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

var title = args.Length > 0 && args[0].Length > 0 ? args[0] : "a game";

Application.EnableVisualStyles();
Application.SetCompatibleTextRenderingDefault(false);
Application.Run(new GameForm(title));

sealed class GameForm : Form
{
    public GameForm(string title)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = true;
        StartPosition = FormStartPosition.Manual;
        TopMost = false;
        Size = new Size(250, 72);
        BackColor = Color.FromArgb(255, 246, 214, 233);

        var wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
        Location = new Point(wa.Right - Width - 18, wa.Bottom - Height - 18);

        const int r = 18;
        using var path = new GraphicsPath();
        path.AddArc(0, 0, r, r, 180, 90);
        path.AddArc(Width - r, 0, r, r, 270, 90);
        path.AddArc(Width - r, Height - r, r, r, 0, 90);
        path.AddArc(0, Height - r, r, r, 90, 90);
        path.CloseFigure();
        Region = new Region(path);

        var label = new Label
        {
            Text = "\u273F  " + title,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 11.5f, FontStyle.Bold),
        };
        Controls.Add(label);
    }

    protected override bool ShowWithoutActivation => true;
}
