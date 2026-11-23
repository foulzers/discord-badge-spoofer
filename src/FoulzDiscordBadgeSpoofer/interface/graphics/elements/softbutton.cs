using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Theme;

namespace FoulzDiscordBadgeSpoofer.Interface.Graphics.Elements;

public class softbutton : FrameworkElement
{
    sealed class spark { public double x, y, vx, vy, age, life, size; }

    readonly List<spark> sparks = new();
    readonly Random rng = new(7);
    double hover, hover_target, press, press_target, t;
    bool running;
    TimeSpan last;

    public static readonly DependencyProperty label_property = DependencyProperty.Register(
        "label", typeof(string), typeof(softbutton),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

    public string label
    {
        get { return (string)GetValue(label_property); }
        set { SetValue(label_property, value); }
    }

    public static readonly DependencyProperty primary_property = DependencyProperty.Register(
        "primary", typeof(bool), typeof(softbutton),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public bool primary
    {
        get { return (bool)GetValue(primary_property); }
        set { SetValue(primary_property, value); }
    }

    public static readonly DependencyProperty active_property = DependencyProperty.Register(
        "active", typeof(bool), typeof(softbutton),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public bool active
    {
        get { return (bool)GetValue(active_property); }
        set { SetValue(active_property, value); }
    }

    public event EventHandler? clicked;

    public softbutton()
    {
        Cursor = Cursors.Hand;
        IsHitTestVisible = true;
        Loaded += (s, e) =>
        {
            if (running) return;
            running = true;
            CompositionTarget.Rendering += tick;
        };
        Unloaded += (s, e) =>
        {
            running = false;
            CompositionTarget.Rendering -= tick;
        };
        MouseEnter += (s, e) => hover_target = 1;
        MouseLeave += (s, e) => { hover_target = 0; press_target = 0; };
        MouseLeftButtonDown += (s, e) => press_target = 1;
        MouseLeftButtonUp += (s, e) =>
        {
            press_target = 0;
            if (active)
            {
                clicked?.Invoke(this, EventArgs.Empty);
                Sound.Click();
                burst();
            }
        };
    }

    void tick(object sender, EventArgs e)
    {
        var args = e as RenderingEventArgs;
        var now = args != null ? args.RenderingTime : TimeSpan.Zero;
        double dt = 1.0 / 60.0;
        if (last != TimeSpan.Zero)
        {
            dt = (now - last).TotalSeconds;
            if (dt <= 0 || dt > 0.1) dt = 1.0 / 60.0;
        }
        last = now;
        t += dt;

        hover += (hover_target - hover) * Math.Min(1, dt * 11);
        press += (press_target - press) * Math.Min(1, dt * 18);

        for (int i = sparks.Count - 1; i >= 0; i--)
        {
            var s = sparks[i];
            s.age += dt;
            s.x += s.vx * dt;
            s.y += s.vy * dt;
            s.vy += 60 * dt;
            if (s.age >= s.life) sparks.RemoveAt(i);
        }

        InvalidateVisual();
    }

    public void burst()
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0) return;
        for (int i = 0; i < 14; i++)
        {
            double a = rng.NextDouble() * Math.PI * 2;
            double sp = 45 + rng.NextDouble() * 95;
            sparks.Add(new spark
            {
                x = w / 2, y = h / 2,
                vx = Math.Cos(a) * sp,
                vy = Math.Sin(a) * sp - 35,
                age = 0,
                life = 0.5 + rng.NextDouble() * 0.5,
                size = 0.8 + rng.NextDouble() * 1.7
            });
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0) return;

        var r = new CornerRadius(11);
        var rect = new Rect(0, 0, w, h);
        var accent = palette.accent;
        var dim = active ? 1.0 : 0.42;

        if (primary)
        {
            var fill = new SolidColorBrush(palette.alpha(accent, dim));
            fill.Freeze();
            dc.DrawRoundedRectangle(fill, null, rect, 11, 11);

            if (hover > 0.02)
            {
                var glow = new SolidColorBrush(palette.alpha(palette.shade(accent, 0.4), 0.30 * hover * dim));
                glow.Freeze();
                dc.DrawRoundedRectangle(glow, null, new Rect(-2.5, -2.5, w + 5, h + 5), 11, 11);
            }
        }
        else
        {
            var fill = new SolidColorBrush(palette.alpha(palette.shade(accent, 0.95), (0.08 + 0.12 * hover) * dim));
            fill.Freeze();
            dc.DrawRoundedRectangle(fill, null, rect, 11, 11);

            var edge = new Pen(new SolidColorBrush(palette.alpha(accent, (0.18 + 0.34 * hover) * dim)), 1);
            edge.Freeze();
            dc.DrawRoundedRectangle(null, edge, rect, 11, 11);
        }

        for (int i = 0; i < sparks.Count; i++)
        {
            var s = sparks[i];
            double k = s.age / s.life;
            double a = Math.Sin(Math.Min(1, k) * Math.PI) * 0.85;
            var core = new SolidColorBrush(palette.alpha(palette.shade(accent, 0.3), a));
            core.Freeze();
            dc.DrawEllipse(core, null, new Point(s.x, s.y), s.size, s.size);
        }

        var ink = primary
            ? Brushes.White
            : new SolidColorBrush(palette.alpha(palette.text_1, dim));

        var text = new FormattedText(
            label ?? string.Empty,
            System.Globalization.CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI Variable Text, Segoe UI, Arial"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
            12.5,
            ink,
            VisualTreeHelper.GetDpi(this).PixelsPerDip);

        double tx = (w - text.Width) / 2;
        double ty = (h - text.Height) / 2;
        dc.DrawText(text, new Point(tx, ty));
    }
}
