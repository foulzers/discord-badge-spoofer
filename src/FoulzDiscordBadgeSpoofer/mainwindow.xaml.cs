using System;
using System.IO;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using FoulzDiscordBadgeSpoofer.Engine;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Animations;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Elements;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Transitions;
using FoulzDiscordBadgeSpoofer.Interface.Pages.Activity;
using FoulzDiscordBadgeSpoofer.Interface.Pages.Credits;
using FoulzDiscordBadgeSpoofer.Interface.Pages.Discord;
using FoulzDiscordBadgeSpoofer.Interface.Pages.Fake;
using FoulzDiscordBadgeSpoofer.Interface.Pages.Farm;
using FoulzDiscordBadgeSpoofer.Interface.Pages.Information;
using FoulzDiscordBadgeSpoofer.Interface.Pages.Onboarding;
using FoulzDiscordBadgeSpoofer.Interface.Pages.Keys;
using FoulzDiscordBadgeSpoofer.Interface.Pages.SmartFarm;
using FoulzDiscordBadgeSpoofer.ViewModels;

namespace FoulzDiscordBadgeSpoofer;

public partial class MainWindow : Window
{
    private readonly SmartFarmPage _smartFarmPage = new();
    private readonly FarmPage _farmPage = new();
    private readonly FakePage _fakePage = new();
    private readonly ActivityPage _activityPage = new();
    private readonly InformationPage _informationPage = new();
    private readonly CreditsPage _creditsPage = new();
    private readonly KeysPage _keysPage = new();
    private readonly OnboardingPage _onboardingPage = new();
    private readonly DiscordProcessPage _discordPage = new();

    private readonly OnboardingViewModel _onboardingVm = new();
    private readonly DiscordProcessViewModel _discordVm = new();

    public bool PendingAutostart { get; set; }

    private System.Windows.Forms.NotifyIcon? _tray;
    private System.Windows.Forms.ToolStripMenuItem? _trayStop;
    private DispatcherTimer? _moteTimer;
    private bool _forceClose;
    private bool _chatted;

    public MainWindow()
    {
        InitializeComponent();

        _onboardingPage.DataContext = _onboardingVm;
        _discordPage.DataContext = _discordVm;

        _onboardingVm.ContinueRequested += OnOnboardingContinue;
        _discordVm.ProcessSelected += OnDiscordProcessSelected;
        _discordVm.ManualEntryCompleted += OnManualEntryCompleted;

        var onboardingDone = File.Exists(Path.Combine(AppPaths.LocalRoot, "onboarding.done"));
        if (onboardingDone)
        {

            PageHost.Content = _discordPage;
            SetTopBar(false);
            if (DataContext is MainViewModel model)
            {
                model.PageTitle = "Discord";
                model.PageSubtitle = "Pick the Discord process to attach to";
            }
        }
        else
        {

            PageHost.Content = _onboardingPage;
            SetTopBar(false);
        }

        PreviewMouseDown += OnPress;
        SetupTray();

        foreach (var tab in Tabs) tab.Checked += (s, e) => glide(tab, true);
        topBar.IsVisibleChanged += (s, e) =>
        {
            if (topBar.IsVisible) Dispatcher.BeginInvoke(() => glide(CurrentTab, false), DispatcherPriority.Loaded);
        };

        Loaded += (s, e) =>
        {
            motion.window_open(this);
            motion.heartbeat(conn_dot, 0.7, 1.18, 1.5);
            motion.bob(logo_slot, 1.5, 3);
        };
    }

    private System.Windows.Controls.RadioButton[] Tabs => new[] { nav_smart, nav_farm, nav_fake, nav_activity, nav_info, nav_credits, nav_keys };

    private System.Windows.Controls.RadioButton? CurrentTab => Tabs.FirstOrDefault(t => t.IsChecked == true);

    private void glide(FrameworkElement? tab, bool animate)
    {
        if (tab is null || tab_glider.RenderTransform is not TranslateTransform shift) return;
        if (!tab.IsVisible)
        {
            Dispatcher.BeginInvoke(() => glide(tab, false), DispatcherPriority.Loaded);
            return;
        }

        var x = tab.TranslatePoint(new Point(0, 0), tab_stack).X;
        if (!animate)
        {
            shift.BeginAnimation(TranslateTransform.XProperty, null);
            shift.X = x;
            return;
        }

        shift.BeginAnimation(TranslateTransform.XProperty, new System.Windows.Media.Animation.DoubleAnimation(x, TimeSpan.FromMilliseconds(460))
        {
            EasingFunction = new System.Windows.Media.Animation.BackEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut, Amplitude = 0.42 }
        });
    }

    public void BindPages()
    {
        if (DataContext is not MainViewModel model) return;
        _smartFarmPage.DataContext = model.SmartFarm;
        _farmPage.DataContext = model.Farm;
        _fakePage.DataContext = model.Fake;
        _activityPage.DataContext = model.Activity;
        _informationPage.DataContext = model.Information;
        _creditsPage.DataContext = model.Credits;
        _keysPage.DataContext = model.Keys;
        _discordVm.Keys = model.Keys;

        model.Keys.CredentialsChanged += (_, _) =>
        {
            _ = model.Information.RefreshAsync();
        };

        model.Engine.RunningChanged += running => App.Instance?.InvokeOnUi(() =>
        {
            if (_trayStop is not null) _trayStop.Enabled = running;
            SetMotes(running);
        });
    }

    private void OnPress(object sender, MouseButtonEventArgs e)
    {
        var origin = e.OriginalSource as DependencyObject;
        ReleaseTextBoxFocus(origin);

        if (fx_burst is null) return;

        DependencyObject? node = origin;
        while (node is not null)
        {
            if (node is ButtonBase)
            {
                motion.burst(fx_burst, e.GetPosition(fx_burst));
                break;
            }
            node = VisualTreeHelper.GetParent(node);
        }
    }

    private void ReleaseTextBoxFocus(DependencyObject? clicked)
    {
        if (Keyboard.FocusedElement is not System.Windows.Controls.TextBox || root_clip is null) return;

        var node = clicked;
        while (node is not null)
        {
            if (node is System.Windows.Controls.TextBox) return;
            node = VisualTreeHelper.GetParent(node);
        }

        Keyboard.Focus(root_clip);
    }

    private void SetMotes(bool running)
    {
        if (running && _moteTimer is null)
        {
            _moteTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
            _moteTimer.Tick += (_, _) =>
            {
                if (fx_burst is null || root_clip is null) return;
                var width = root_clip.ActualWidth;
                var x = 30 + Random.Shared.NextDouble() * Math.Max(1, width - 60);
                var y = root_clip.ActualHeight - 46;
                motion.mote(fx_burst, x, y);
            };
            _moteTimer.Start();
        }
        else if (!running && _moteTimer is not null)
        {
            _moteTimer.Stop();
            _moteTimer = null;
        }
    }

    private void SetupTray()
    {
        try
        {
            _tray = new System.Windows.Forms.NotifyIcon
            {
                Icon = BuildTrayIcon(),
                Text = "Foulzer's Discord Badge Spoofer",
                Visible = false
            };

            var menu = new System.Windows.Forms.ContextMenuStrip();
            menu.Items.Add("Open", null, (_, _) => Reveal());
            _trayStop = new System.Windows.Forms.ToolStripMenuItem("Stop farm") { Enabled = false };
            _trayStop.Click += (_, _) => (DataContext as MainViewModel)?.Engine.Stop();
            menu.Items.Add(_trayStop);
            menu.Items.Add("Quit", null, (_, _) => QuitTray());
            _tray.ContextMenuStrip = menu;

            _tray.MouseDoubleClick += (_, e) =>
            {
                if (e.Button == System.Windows.Forms.MouseButtons.Left) Reveal();
            };
        }
        catch
        {
            _tray = null;
        }
    }

    private static System.Drawing.Icon BuildTrayIcon()
    {
        try
        {
            var path = Environment.ProcessPath;
            if (path is not null)
            {
                var extracted = System.Drawing.Icon.ExtractAssociatedIcon(path);
                if (extracted is not null) return extracted;
            }
        }
        catch
        {

        }

        using var bitmap = new System.Drawing.Bitmap(32, 32);
        using (var graphics = System.Drawing.Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var wash = new System.Drawing.Drawing2D.LinearGradientBrush(
                new System.Drawing.Rectangle(0, 0, 32, 32),
                System.Drawing.Color.FromArgb(255, 255, 176, 214),
                System.Drawing.Color.FromArgb(255, 231, 101, 181),
                45f);
            graphics.FillEllipse(wash, 1, 1, 30, 30);
            using var star = new System.Drawing.SolidBrush(System.Drawing.Color.White);
            graphics.FillPolygon(star, new[]
            {
                new System.Drawing.PointF(16, 6),
                new System.Drawing.PointF(18.3f, 13.7f),
                new System.Drawing.PointF(26, 16),
                new System.Drawing.PointF(18.3f, 18.3f),
                new System.Drawing.PointF(16, 26),
                new System.Drawing.PointF(13.7f, 18.3f),
                new System.Drawing.PointF(6, 16),
                new System.Drawing.PointF(13.7f, 13.7f)
            });
        }

        var handle = bitmap.GetHicon();
        var icon = System.Drawing.Icon.FromHandle(handle);
        return (System.Drawing.Icon)icon.Clone();
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_forceClose) return;

        e.Cancel = true;
        Hide();

        if (_tray is null) return;
        _tray.Visible = true;

        if (_chatted) return;
        _chatted = true;
        _tray.BalloonTipTitle = "Still farming";
        _tray.BalloonTipText = "Closed to the tray - double-click the icon to come back.";
        _tray.ShowBalloonTip(2400);
    }

    private void Reveal()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private void QuitTray()
    {
        _forceClose = true;
        (DataContext as MainViewModel)?.Engine.Stop();

        if (_tray is not null)
        {
            _tray.Visible = false;
            _tray.Dispose();
            _tray = null;
        }

        Application.Current.Shutdown();
    }

    public void ShowPage(string key)
    {
        switch (key.ToLowerInvariant())
        {
            case "smart":
            case "network":
            case "networkfarm":
                nav_smart.IsChecked = true;
                SetTopBar(true);
                break;
            case "farm":
            case "classic":
                nav_farm.IsChecked = true;
                SetTopBar(true);
                break;
            case "fake":
                nav_fake.IsChecked = true;
                break;
            case "activity":
                nav_activity.IsChecked = true;
                break;
            case "info":
            case "information":
                nav_info.IsChecked = true;
                break;
            case "credits":
                nav_credits.IsChecked = true;
                break;
            case "keys":
                nav_keys.IsChecked = true;
                break;
            case "onboarding":
                swap(_onboardingPage);
                SetTopBar(false);
                break;
            case "discord":
                swap(_discordPage);
                SetTopBar(false);
                break;
            default:
                nav_smart.IsChecked = true;
                SetTopBar(true);
                break;
        }
    }

    private void OnSmartSelected(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel model)
        {
            model.PageTitle = "Smart Farm";
            model.PageSubtitle = "Pick games, set hours, claim them over the network";
        }
        swap(_smartFarmPage);
    }

    private void OnFarmSelected(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel model)
        {
            model.PageTitle = "Classic Farm";
            model.PageSubtitle = "Rotate detectable games so Discord records them";
        }
        swap(_farmPage);
    }

    private void OnFakeSelected(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel model)
        {
            model.PageTitle = "Fake a game";
            model.PageSubtitle = "Hold one specific title as long as you want";
        }
        swap(_fakePage);
    }

    private void OnActivitySelected(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel model)
        {
            model.PageTitle = "Activity";
            model.PageSubtitle = "Live engine feed - every run, in full";
        }
        swap(_activityPage);
    }

    private void OnInfoSelected(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel model)
        {
            model.PageTitle = "Account";
            model.PageSubtitle = "Your profile, badges and detection settings";
        }
        swap(_informationPage);
    }

    private void OnCreditsSelected(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel model)
        {
            model.PageTitle = "Credits";
            model.PageSubtitle = "How this works, who built it, and what it costs you";
        }
        swap(_creditsPage);
    }

    private void OnKeysSelected(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel model)
        {
            model.PageTitle = "Keys";
            model.PageSubtitle = "Auth credentials · blurred until revealed";
            if (!model.Keys.HasTokens && !model.Keys.HasCookies)
                _ = model.Keys.RefreshAsync();
        }
        swap(_keysPage);
    }

    private void OnOnboardingContinue(object? sender, EventArgs e)
    {
        try { File.WriteAllText(Path.Combine(AppPaths.LocalRoot, "onboarding.done"), "1\n"); }
        catch { }
        SetTopBar(false);
        if (DataContext is MainViewModel model)
        {
            model.PageTitle = "Discord";
            model.PageSubtitle = "Pick the Discord process to attach to";
        }
        swap(_discordPage);
    }

    private void OnDiscordProcessSelected(object? sender, int pid)
    {
        ApplyTabRestriction(manualMode: false);
        SetTopBar(true);
        if (DataContext is MainViewModel model)
        {
            model.PageTitle = "Smart Farm";
            model.PageSubtitle = "Pick games, set hours, claim them over the network";
        }
        nav_smart.IsChecked = true;
        swap(_smartFarmPage);

        if (DataContext is MainViewModel m)
        {
            _ = m.Information.RefreshAsync();
            _ = m.Information.LoadShowCurrentGameAsync();
            if (PendingAutostart)
            {
                PendingAutostart = false;
                m.Farm.Start();
            }
        }
    }

    private void OnManualEntryCompleted(object? sender, EventArgs e)
    {

        ApplyTabRestriction(manualMode: true);
        SetTopBar(true);
        if (DataContext is MainViewModel model)
        {
            model.PageTitle = "Smart Farm";
            model.PageSubtitle = "Pick games, set hours, claim them over the network";
        }
        nav_smart.IsChecked = true;
        swap(_smartFarmPage);

        if (DataContext is MainViewModel m)
        {
            _ = m.Information.RefreshAsync();
            _ = m.Keys.RefreshAsync();
        }
    }

    private void ApplyTabRestriction(bool manualMode)
    {
        var restricted = manualMode ? Visibility.Collapsed : Visibility.Visible;
        nav_farm.Visibility     = restricted;
        nav_fake.Visibility     = restricted;
        nav_activity.Visibility = restricted;
    }

    private void SetTopBar(bool visible)
    {
        if (topBar is null) return;
        topBar.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        if (drag_strip_fallback is not null) drag_strip_fallback.IsHitTestVisible = !visible;
    }

    private void swap(FrameworkElement page)
    {
        if (PageHost is null) return;

        if (DataContext is MainViewModel model)
        {
            page.DataContext = page switch
            {
                SmartFarmPage => model.SmartFarm,
                FarmPage => model.Farm,
                FakePage => model.Fake,
                ActivityPage => model.Activity,
                InformationPage => model.Information,
                CreditsPage => model.Credits,
                KeysPage => model.Keys,
                _ => page.DataContext
            };
        }

        var previous = PageHost.Content as FrameworkElement;
        if (ReferenceEquals(previous, page)) return;
        transitions.swap(previous, page);
        PageHost.Content = page;
    }

    private void OnRootSize(object sender, SizeChangedEventArgs e)
    {
        if (root_clip is null) return;
        var w = root_clip.ActualWidth;
        var h = root_clip.ActualHeight;
        if (w <= 0 || h <= 0) return;

        var shell = BuildShell(w, h);
        root_clip.Clip = shell;
        shell_path.Data = shell;
    }

    private static PathGeometry BuildShell(double w, double h)
    {
        const double corner = 18;

        var figure = new PathFigure { IsClosed = true, StartPoint = new Point(corner, 0) };
        figure.Segments.Add(new LineSegment(new Point(w - corner, 0), true));
        figure.Segments.Add(new ArcSegment(new Point(w, corner), new Size(corner, corner), 0, false, SweepDirection.Clockwise, true));
        figure.Segments.Add(new LineSegment(new Point(w, h - corner), true));
        figure.Segments.Add(new ArcSegment(new Point(w - corner, h), new Size(corner, corner), 0, false, SweepDirection.Clockwise, true));
        figure.Segments.Add(new LineSegment(new Point(corner, h), true));
        figure.Segments.Add(new ArcSegment(new Point(0, h - corner), new Size(corner, corner), 0, false, SweepDirection.Clockwise, true));
        figure.Segments.Add(new LineSegment(new Point(0, corner), true));
        figure.Segments.Add(new ArcSegment(new Point(corner, 0), new Size(corner, corner), 0, false, SweepDirection.Clockwise, true));

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        geometry.Freeze();
        return geometry;
    }

    private void OnTitleDown(object sender, MouseButtonEventArgs e)
    {
        try { DragMove(); }
        catch (InvalidOperationException) { }
    }

    private void OnMinimize(object sender, RoutedEventArgs e)
    {
        Sound.Click();
        WindowState = WindowState.Minimized;
    }

    private void OnClose(object sender, RoutedEventArgs e)
    {
        Sound.Click();
        Close();
    }
}
