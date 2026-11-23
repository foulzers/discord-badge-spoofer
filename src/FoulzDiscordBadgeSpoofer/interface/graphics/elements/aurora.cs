using System;
using System.Windows;
using System.Windows.Media;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Theme;

namespace FoulzDiscordBadgeSpoofer.Interface.Graphics.Elements;

public class aurora : FrameworkElement
{
    double t;
    TimeSpan last;
    bool running;

    public aurora()
    {
        IsHitTestVisible = false;
        Loaded += (s, e) => { palette.accent_changed += InvalidateVisual; start(); };
        Unloaded += (s, e) => { palette.accent_changed -= InvalidateVisual; stop(); };
        IsVisibleChanged += (s, e) => { if ((bool)e.NewValue) start(); else stop(); };
    }

    void start()
    {
        if (running || !IsVisible) return;
        running = true;
        last = TimeSpan.Zero;
        CompositionTarget.Rendering += tick;
    }

    void stop()
    {
        if (!running) return;
        running = false;
        CompositionTarget.Rendering -= tick;
    }

    void tick(object? sender, EventArgs e)
    {
        var now = e is RenderingEventArgs args ? args.RenderingTime : TimeSpan.Zero;
        double dt = 1.0 / 60.0;
        if (last != TimeSpan.Zero)
        {
            dt = (now - last).TotalSeconds;
            if (dt <= 0 || dt > 0.1) dt = 1.0 / 60.0;
        }
        last = now;
        t += dt;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0) return;

        var light = palette.mix(palette.accent, Color.FromRgb(255, 255, 255), 0.5);
        var deep = palette.mix(palette.accent, Color.FromRgb(255, 255, 255), 0.12);

        blob(dc, w * (0.18 + 0.12 * Math.Sin(t * 0.13)), h * (0.06 + 0.06 * Math.Cos(t * 0.11)), w * 1.05, h * 0.4, palette.accent, 0.042 + 0.012 * Math.Sin(t * 0.5));
        blob(dc, w * (0.96 + 0.1 * Math.Cos(t * 0.09)), h * (0.38 + 0.1 * Math.Sin(t * 0.07)), w * 0.95, h * 0.38, deep, 0.030 + 0.010 * Math.Sin(t * 0.43 + 1.4));
        blob(dc, w * (0.06 + 0.12 * Math.Sin(t * 0.08 + 2)), h * (0.74 + 0.08 * Math.Cos(t * 0.1)), w * 0.9, h * 0.36, light, 0.038 + 0.012 * Math.Sin(t * 0.37 + 2.6));
        blob(dc, w * (0.76 + 0.14 * Math.Cos(t * 0.06 + 1)), h * (1.04 + 0.05 * Math.Sin(t * 0.12)), w * 1.1, h * 0.4, palette.accent, 0.028 + 0.010 * Math.Sin(t * 0.31 + 4));
    }

    static void blob(DrawingContext dc, double cx, double cy, double rx, double ry, Color c, double a)
    {
        var brush = new RadialGradientBrush(new GradientStopCollection
        {
            new GradientStop(palette.alpha(c, a), 0),
            new GradientStop(palette.alpha(c, a * 0.42), 0.48),
            new GradientStop(palette.alpha(c, 0), 1)
        });
        brush.Freeze();
        dc.DrawEllipse(brush, null, new Point(cx, cy), rx, ry);
    }
}
