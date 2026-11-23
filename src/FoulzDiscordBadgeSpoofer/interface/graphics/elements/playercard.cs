using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Theme;

namespace FoulzDiscordBadgeSpoofer.Interface.Graphics.Elements;

public class playercard : FrameworkElement
{
    double _progress, _target, _pulse;

    public static readonly DependencyProperty title_property = DependencyProperty.Register(
        "title", typeof(string), typeof(playercard),
        new FrameworkPropertyMetadata("idle", FrameworkPropertyMetadataOptions.AffectsRender));

    public string title
    {
        get { return (string)GetValue(title_property); }
        set { SetValue(title_property, value); }
    }

    public static readonly DependencyProperty subtitle_property = DependencyProperty.Register(
        "subtitle", typeof(string), typeof(playercard),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

    public string subtitle
    {
        get { return (string)GetValue(subtitle_property); }
        set { SetValue(subtitle_property, value); }
    }

    public static readonly DependencyProperty progress_property = DependencyProperty.Register(
        "progress", typeof(double), typeof(playercard),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender, on_progress));

    public double progress
    {
        get { return (double)GetValue(progress_property); }
        set { SetValue(progress_property, value); }
    }

    public static readonly DependencyProperty live_property = DependencyProperty.Register(
        "live", typeof(bool), typeof(playercard),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public bool live
    {
        get { return (bool)GetValue(live_property); }
        set { SetValue(live_property, value); }
    }

    static void on_progress(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((playercard)d)._target = Math.Clamp((double)e.NewValue, 0, 1);
    }

    public playercard()
    {
        Effect = new System.Windows.Media.Effects.DropShadowEffect
        {
            BlurRadius = 28,
            ShadowDepth = 6,
            Opacity = 0.18,
            Color = palette.accent
        };
        Loaded += (s, e) => { CompositionTarget.Rendering += tick; };
        Unloaded += (s, e) => { CompositionTarget.Rendering -= tick; };
    }

    void tick(object sender, EventArgs e)
    {
        _progress += (_target - _progress) * 0.12;
        _pulse += 0.03;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0) return;

        var rect = new Rect(0, 0, w, h);

        var fill = new SolidColorBrush(palette.surface);
        fill.Freeze();
        dc.DrawRoundedRectangle(fill, null, rect, 6, 6);

        var edge = new Pen(new SolidColorBrush(palette.line), 1);
        edge.Freeze();
        dc.DrawRoundedRectangle(null, edge, rect, 6, 6);

        double pad = 13;
        double ring = Math.Min(h - pad * 2, 36);
        var center = new Point(pad + ring / 2, h / 2);

        var track = new Pen(new SolidColorBrush(palette.surface_2), 3.5);
        track.Freeze();
        dc.DrawEllipse(null, track, center, ring / 2, ring / 2);

        var sweep = Math.Clamp(_progress, 0, 1) * 359.9;
        if (sweep > 0.5)
        {
            var start = new Point(center.X, center.Y - ring / 2);
            var end = new Point(
                center.X + (ring / 2) * Math.Sin(sweep * Math.PI / 180),
                center.Y - (ring / 2) * Math.Cos(sweep * Math.PI / 180));
            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(start, false, false);
                ctx.ArcTo(end, new Size(ring / 2, ring / 2), 0, sweep > 180, SweepDirection.Clockwise, true, false);
            }
            geometry.Freeze();
            var pen = new Pen(new SolidColorBrush(palette.accent), 3.5)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            pen.Freeze();
            dc.DrawGeometry(null, pen, geometry);
        }

        if (live)
        {
            var breathe = 0.55 + 0.45 * Math.Sin(_pulse);
            var dot = new SolidColorBrush(palette.alpha(palette.accent_soft, breathe));
            dot.Freeze();
            dc.DrawEllipse(dot, null, center, 4.5, 4.5);
        }

        double textX = pad * 2 + ring;
        var titleText = Format(title ?? string.Empty, 12.5, FontWeights.SemiBold, palette.text_1, textX);
        var subText = Format(subtitle ?? string.Empty, 10, FontWeights.Normal, palette.text_3, textX);

        double blockH = titleText.Height + subText.Height + 2;
        double ty = (h - blockH) / 2;

        dc.DrawText(titleText, new Point(textX, ty));
        dc.DrawText(subText, new Point(textX, ty + titleText.Height + 2));
    }

    FormattedText Format(string content, double size, FontWeight weight, Color color, double textX)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        var formatted = new FormattedText(
            content,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI Variable Text, Segoe UI, Arial"), FontStyles.Normal, weight, FontStretches.Normal),
            size,
            brush,
            VisualTreeHelper.GetDpi(this).PixelsPerDip);
        formatted.MaxTextWidth = Math.Max(10, ActualWidth - textX - 12);
        formatted.Trimming = TextTrimming.CharacterEllipsis;
        formatted.MaxLineCount = 1;
        return formatted;
    }
}
