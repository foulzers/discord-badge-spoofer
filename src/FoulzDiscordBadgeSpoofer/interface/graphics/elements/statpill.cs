using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Theme;

namespace FoulzDiscordBadgeSpoofer.Interface.Graphics.Elements;

public class statpill : FrameworkElement
{
    public static readonly DependencyProperty value_property = DependencyProperty.Register(
        "value", typeof(string), typeof(statpill),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

    public string value
    {
        get { return (string)GetValue(value_property); }
        set { SetValue(value_property, value); }
    }

    public static readonly DependencyProperty caption_property = DependencyProperty.Register(
        "caption", typeof(string), typeof(statpill),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

    public string caption
    {
        get { return (string)GetValue(caption_property); }
        set { SetValue(caption_property, value); }
    }

    public static readonly DependencyProperty bar_property = DependencyProperty.Register(
        "bar", typeof(bool), typeof(statpill),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public bool bar
    {
        get { return (bool)GetValue(bar_property); }
        set { SetValue(bar_property, value); }
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0) return;

        var valueInk = new SolidColorBrush(palette.text_1);
        valueInk.Freeze();
        var valueText = new FormattedText(
            value ?? string.Empty,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI Variable Display, Segoe UI, Arial"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
            24,
            valueInk,
            VisualTreeHelper.GetDpi(this).PixelsPerDip);

        var captionInk = new SolidColorBrush(palette.text_2);
        captionInk.Freeze();
        var captionText = new FormattedText(
            caption ?? string.Empty,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI Variable Text, Segoe UI, Arial"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
            10.5,
            captionInk,
            VisualTreeHelper.GetDpi(this).PixelsPerDip);

        double x = 0;

        if (bar)
        {
            var accentBrush = new SolidColorBrush(palette.accent);
            accentBrush.Freeze();
            dc.DrawRoundedRectangle(accentBrush, null, new Rect(0, 2, 2.5, h - 4), 1.5, 1.5);
            x = 12;
        }

        double block = valueText.Height + captionText.Height + 2;
        double ty = (h - block) / 2;

        dc.DrawText(valueText, new Point(x, ty));
        dc.DrawText(captionText, new Point(x + 1, ty + valueText.Height + 2));
    }
}

public class softlabel : FrameworkElement
{
    public static readonly DependencyProperty text_property = DependencyProperty.Register(
        "text", typeof(string), typeof(softlabel),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

    public string text
    {
        get { return (string)GetValue(text_property); }
        set { SetValue(text_property, value); }
    }

    public static readonly DependencyProperty size_property = DependencyProperty.Register(
        "size", typeof(double), typeof(softlabel),
        new FrameworkPropertyMetadata(13.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public double size
    {
        get { return (double)GetValue(size_property); }
        set { SetValue(size_property, value); }
    }

    public static readonly DependencyProperty weight_property = DependencyProperty.Register(
        "weight", typeof(FontWeight), typeof(softlabel),
        new FrameworkPropertyMetadata(FontWeights.Normal, FrameworkPropertyMetadataOptions.AffectsRender));

    public FontWeight weight
    {
        get { return (FontWeight)GetValue(weight_property); }
        set { SetValue(weight_property, value); }
    }

    public static readonly DependencyProperty color_property = DependencyProperty.Register(
        "color", typeof(Color), typeof(softlabel),
        new FrameworkPropertyMetadata(Color.FromRgb(0x2C, 0x1B, 0x25), FrameworkPropertyMetadataOptions.AffectsRender));

    public Color color
    {
        get { return (Color)GetValue(color_property); }
        set { SetValue(color_property, value); }
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0) return;

        var ink = new SolidColorBrush(color);
        ink.Freeze();
        var label = new FormattedText(
            text ?? string.Empty,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI Variable Text, Segoe UI, Arial"), FontStyles.Normal, weight, FontStretches.Normal),
            size,
            ink,
            VisualTreeHelper.GetDpi(this).PixelsPerDip);
        label.MaxTextWidth = Math.Max(10, w);
        label.MaxLineCount = 3;
        label.Trimming = TextTrimming.CharacterEllipsis;

        dc.DrawText(label, new Point(0, Math.Max(0, (h - label.Height) / 2)));
    }
}
