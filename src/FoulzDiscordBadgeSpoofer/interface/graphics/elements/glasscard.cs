using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Theme;

namespace FoulzDiscordBadgeSpoofer.Interface.Graphics.Elements;

public class glasscard : Decorator
{
    public static readonly DependencyProperty radius_property = DependencyProperty.Register(
        "radius", typeof(double), typeof(glasscard),
        new FrameworkPropertyMetadata(14.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public double radius
    {
        get { return (double)GetValue(radius_property); }
        set { SetValue(radius_property, value); }
    }

    public static readonly DependencyProperty accent_property = DependencyProperty.Register(
        "accent", typeof(Brush), typeof(glasscard),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public Brush? accent
    {
        get { return (Brush?)GetValue(accent_property); }
        set { SetValue(accent_property, value); }
    }

    public static readonly DependencyProperty padding_property = DependencyProperty.Register(
        "padding", typeof(Thickness), typeof(glasscard),
        new FrameworkPropertyMetadata(new Thickness(0), FrameworkPropertyMetadataOptions.AffectsMeasure));

    public Thickness padding
    {
        get { return (Thickness)GetValue(padding_property); }
        set { SetValue(padding_property, value); }
    }

    public glasscard()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Stretch;
        Effect = new System.Windows.Media.Effects.DropShadowEffect
        {
            BlurRadius = 26,
            ShadowDepth = 5,
            Opacity = 0.16,
            Color = palette.accent
        };
    }

    protected override Size MeasureOverride(Size constraint)
    {
        if (Child is null) return base.MeasureOverride(constraint);
        var m = padding;
        var available = new Size(
            Math.Max(0, constraint.Width - m.Left - m.Right),
            Math.Max(0, constraint.Height - m.Top - m.Bottom));
        Child.Measure(available);
        return new Size(Child.DesiredSize.Width + m.Left + m.Right, Child.DesiredSize.Height + m.Top + m.Bottom);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Child is null) return finalSize;
        var m = padding;
        Child.Arrange(new Rect(
            m.Left, m.Top,
            Math.Max(0, finalSize.Width - m.Left - m.Right),
            Math.Max(0, finalSize.Height - m.Top - m.Bottom)));
        return finalSize;
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0) return;

        var r = radius;
        var rect = new Rect(0, 0, w, h);

        var fill = new SolidColorBrush(palette.alpha(Colors.White, 0.94));
        fill.Freeze();
        dc.DrawRoundedRectangle(fill, null, rect, r, r);

        var sheen = new LinearGradientBrush(
            palette.alpha(palette.shade(palette.accent, 0.85), 0.16),
            palette.alpha(Colors.White, 0),
            new Point(0, 0), new Point(0, 1));
        sheen.Freeze();
        dc.DrawRoundedRectangle(sheen, null, new Rect(0, 0, w, Math.Min(h, 64)), r, r);

        var edge = TryFindResource("line") as SolidColorBrush ?? new SolidColorBrush(palette.line);
        var pen = new Pen(edge, 1);
        pen.Freeze();
        dc.DrawRoundedRectangle(null, pen, rect, r, r);

        if (accent is not null)
        {
            var accentPen = new Pen(accent, 2);
            accentPen.Freeze();
            dc.DrawRoundedRectangle(null, accentPen, new Rect(1.2, 1.2, w - 2.4, h - 2.4), r - 1, r - 1);
        }
    }
}
