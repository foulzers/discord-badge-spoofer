using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace FoulzDiscordBadgeSpoofer.Interface.Graphics.Theme;

public static class palette
{
    public static bool mono;
    public static Color accent = hex("#FF4D9D");
    public static Color accent_2;
    public static Color accent_soft;
    public static Color accent_deep;
    public static Color bg_0;
    public static Color bg_1;
    public static Color surface;
    public static Color surface_2;
    public static Color line;
    public static Color line_soft;

    public static Color text_1;
    public static Color text_2;
    public static Color text_3;
    public static Color text_4;

    public static event Action? accent_changed;

    static readonly Uri fonts_base = new("pack://application:,,,/FoulzDiscordBadgeSpoofer;component/interface/graphics/fonts/");

    public static FontFamily font(string family) => new(fonts_base, "./#" + family);

    public static void apply(ResourceDictionary res)
    {
        res["app_font"] = font("Manrope");
        res["display_font"] = font("Sora");
        res["mono_font"] = font("JetBrains Mono");
        regen(res);
    }

    public static void set_accent(Color c)
    {
        accent = c;
        var res = Application.Current?.Resources;
        if (res is null) return;
        regen(res);
        accent_changed?.Invoke();
    }

    public static void regen(ResourceDictionary res)
    {
        mono = sat_of(accent) < 0.16;
        Color acc = mono ? hex("#FFE75FB4") : accent;
        Color white = Color.FromRgb(255, 255, 255);
        Color black = Color.FromRgb(0, 0, 0);
        double h = hue(accent);
        double s = mono ? 0.05 : 1.0;

        bg_0 = hsv(h, 0.015 * s, 1.0);
        bg_1 = hsv(h, 0.04 * s, 0.99);
        surface = hsv(h, 0.03 * s, 0.995);
        surface_2 = hsv(h, 0.08 * s, 0.96);
        line = hsv(h, 0.11 * s, 0.90);
        line_soft = hsv(h, 0.06 * s, 0.955);
        accent_soft = mix(acc, black, 0.08);
        accent_deep = mix(acc, black, 0.22);
        accent_2 = mix(acc, white, 0.22);

        text_1 = hsv(h, 0.40 * s, 0.12);
        text_2 = hsv(h, 0.22 * s, 0.30);
        text_3 = hsv(h, 0.15 * s, 0.46);
        text_4 = hsv(h, 0.12 * s, 0.60);

        solid(res, "text_1", text_1);
        solid(res, "text_2", text_2);
        solid(res, "text_3", text_3);
        solid(res, "text_4", text_4);
        solid(res, "accent_2", accent_2);
        solid(res, "tint_soft", alpha(acc, 0.055));
        solid(res, "tint", alpha(acc, 0.11));
        solid(res, "line_hot", alpha(acc, 0.38));
        solid(res, "field_bg", hsv(h, 0.045 * s, 0.98));
        res["popup_bg"] = stops(new Point(0, 0), new Point(0, 1), (white, 0), (hsv(h, 0.05 * s, 0.985), 1));
        solid(res, "on_accent", white);
        res["glow_color"] = acc;
        res["glow_2_color"] = accent_2;

        res["candy"] = stops(new Point(0, 0), new Point(1, 1),
            (mix(acc, white, 0.14), 0), (acc, 0.55), (mix(acc, black, 0.10), 1));
        res["candy_soft"] = stops(new Point(0, 0), new Point(1, 1), (alpha(acc, 0.13), 0), (alpha(acc, 0.055), 1));
        res["glass"] = stops(new Point(0, 0), new Point(0, 1),
            (alpha(white, 0.96), 0), (alpha(hsv(h, 0.07 * s, 0.985), 0.9), 1));
        res["glass_edge"] = stops(new Point(0, 0), new Point(0, 1), (alpha(acc, 0.20), 0), (alpha(line, 1), 0.55), (alpha(line_soft, 1), 1));
        res["dock"] = stops(new Point(0, 0), new Point(0, 1), (alpha(white, 0.8), 0), (alpha(white, 0.6), 1));
        res["glider"] = stops(new Point(0, 0), new Point(1, 1),
            (mix(acc, white, 0.14), 0), (acc, 0.55), (mix(acc, black, 0.10), 1));
        res["shell_edge"] = stops(new Point(0, 0), new Point(1, 1), (alpha(acc, 0.34), 0), (alpha(line, 0.8), 0.5), (alpha(acc, 0.22), 1));

        solid(res, "bg_0", bg_0);
        solid(res, "bg_1", bg_1);
        solid(res, "surface", surface);
        solid(res, "surface_2", surface_2);
        solid(res, "line", line);
        solid(res, "line_soft", line_soft);
        solid(res, "accent", acc);
        solid(res, "accent_soft", accent_soft);
        solid(res, "accent_deep", accent_deep);

        res["surface_color"] = surface;
        res["surface_2_color"] = surface_2;
        res["bg_0_color"] = bg_0;
        res["bg_1_color"] = bg_1;
        res["line_color"] = line;
        res["line_soft_color"] = line_soft;
        res["accent_color"] = acc;
        res["accent_soft_color"] = accent_soft;
        res["accent_deep_color"] = accent_deep;

        res["window_grad"] = stops(new Point(0, 0), new Point(0.35, 1),
            (hsv(h, 0.006 * s, 1.0), 0), (hsv(h, 0.022 * s, 0.996), 0.5), (hsv(h, 0.05 * s, 0.986), 1));
        res["accent_grad"] = lgrad(new Point(0, 0), new Point(1, 1), acc, accent_2);

        build_icon_brush(res);
    }

    static LinearGradientBrush stops(Point a, Point b, params (Color color, double at)[] list)
    {
        var g = new LinearGradientBrush { StartPoint = a, EndPoint = b };
        foreach (var (color, at) in list) g.GradientStops.Add(new GradientStop(color, at));
        g.Freeze();
        return g;
    }

    static void build_icon_brush(ResourceDictionary res)
    {
        var b = new LinearGradientBrush();
        b.StartPoint = new Point(0, 0.25);
        b.EndPoint = new Point(0.5, 0.75);
        b.SpreadMethod = GradientSpreadMethod.Repeat;
        b.GradientStops.Add(new GradientStop(accent, 0));
        b.GradientStops.Add(new GradientStop(mix(accent_soft, Color.FromRgb(255, 255, 255), 0.35), 0.5));
        b.GradientStops.Add(new GradientStop(accent, 1));
        var tt = new TranslateTransform();
        b.RelativeTransform = tt;
        var a = new DoubleAnimation(0, 0.5, new Duration(TimeSpan.FromSeconds(3.4)))
        {
            RepeatBehavior = RepeatBehavior.Forever
        };
        tt.BeginAnimation(TranslateTransform.XProperty, a);
        res["icon_grad"] = b;
    }

    public static void solid(ResourceDictionary res, string key, Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        res[key] = brush;
    }

    public static LinearGradientBrush vgrad(Color top, Color bottom) =>
        lgrad(new Point(0, 0), new Point(0, 1), top, bottom);

    public static LinearGradientBrush lgrad(Point a, Point b, Color from, Color to)
    {
        var g = new LinearGradientBrush();
        g.StartPoint = a;
        g.EndPoint = b;
        g.GradientStops.Add(new GradientStop(from, 0));
        g.GradientStops.Add(new GradientStop(to, 1));
        g.Freeze();
        return g;
    }

    public static Color mix(Color a, Color b, double t) => Color.FromRgb(
        (byte)(a.R + (b.R - a.R) * t),
        (byte)(a.G + (b.G - a.G) * t),
        (byte)(a.B + (b.B - a.B) * t));

    public static Color alpha(Color c, double opacity) => Color.FromArgb(
        (byte)Math.Clamp(255 * opacity, 0, 255), c.R, c.G, c.B);

    public static Color shade(Color c, double amount) => mix(c, Color.FromRgb(255, 255, 255), amount);

    public static double sat_of(Color c)
    {
        double mx = Math.Max(c.R, Math.Max(c.G, c.B));
        double mn = Math.Min(c.R, Math.Min(c.G, c.B));
        if (mx <= 0) return 0;
        return (mx - mn) / mx;
    }

    public static double hue(Color c)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
        double mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b));
        double d = mx - mn;
        if (d <= 0) return 336;
        double hh;
        if (mx == r) hh = 60 * (((g - b) / d) % 6);
        else if (mx == g) hh = 60 * (((b - r) / d) + 2);
        else hh = 60 * (((r - g) / d) + 4);
        if (hh < 0) hh += 360;
        return hh;
    }

    public static Color hsv(double h, double s, double v)
    {
        h = ((h % 360) + 360) % 360;
        double c = v * s;
        double x = c * (1 - Math.Abs((h / 60) % 2 - 1));
        double m = v - c;
        double r = 0, g = 0, b = 0;
        if (h < 60) { r = c; g = x; }
        else if (h < 120) { r = x; g = c; }
        else if (h < 180) { g = c; b = x; }
        else if (h < 240) { g = x; b = c; }
        else if (h < 300) { r = x; b = c; }
        else { r = c; b = x; }
        return Color.FromRgb((byte)((r + m) * 255), (byte)((g + m) * 255), (byte)((b + m) * 255));
    }

    public static Color hex(string value)
    {
        var text = value.TrimStart('#');
        if (text.Length == 6) text = "FF" + text;
        return Color.FromArgb(
            Convert.ToByte(text.Substring(0, 2), 16),
            Convert.ToByte(text.Substring(2, 2), 16),
            Convert.ToByte(text.Substring(4, 2), 16),
            Convert.ToByte(text.Substring(6, 2), 16));
    }
}
