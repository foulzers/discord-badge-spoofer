using System;
using System.Windows;
using System.Windows.Media;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Theme;

namespace FoulzDiscordBadgeSpoofer.Interface.Graphics.Elements;

public class progressring : FrameworkElement
{
    double _displayed;
    double _target;

    public static readonly DependencyProperty progress_property = DependencyProperty.Register(
        "progress", typeof(double), typeof(progressring),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender, on_progress));

    public double progress
    {
        get { return (double)GetValue(progress_property); }
        set { SetValue(progress_property, value); }
    }

    public static readonly DependencyProperty thickness_property = DependencyProperty.Register(
        "thickness", typeof(double), typeof(progressring),
        new FrameworkPropertyMetadata(5.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public double thickness
    {
        get { return (double)GetValue(thickness_property); }
        set { SetValue(thickness_property, value); }
    }

    static void on_progress(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var r = (progressring)d;
        r._target = Math.Clamp((double)e.NewValue, 0, 1);
    }

    public progressring()
    {
        Loaded += (s, e) => { CompositionTarget.Rendering += tick; };
        Unloaded += (s, e) => { CompositionTarget.Rendering -= tick; };
    }

    void tick(object sender, EventArgs e)
    {
        _displayed += (_target - _displayed) * 0.14;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0) return;

        var center = new Point(w / 2, h / 2);
        var radius = Math.Min(w, h) / 2 - thickness;
        if (radius <= 0) return;

        var track = new Pen(new SolidColorBrush(palette.alpha(palette.accent, 0.14)), thickness);
        track.Freeze();
        dc.DrawEllipse(null, track, center, radius, radius);

        var sweep = Math.Clamp(_displayed, 0, 1) * 359.9;
        if (sweep > 0.5)
        {
            var start = new Point(center.X, center.Y - radius);
            var end = new Point(
                center.X + radius * Math.Sin(sweep * Math.PI / 180),
                center.Y - radius * Math.Cos(sweep * Math.PI / 180));
            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(start, false, false);
                ctx.ArcTo(end, new Size(radius, radius), 0, sweep > 180, SweepDirection.Clockwise, true, false);
            }
            geometry.Freeze();
            var pen = new Pen(new SolidColorBrush(palette.accent), thickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            pen.Freeze();
            dc.DrawGeometry(null, pen, geometry);
        }
    }
}
