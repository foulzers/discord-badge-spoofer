using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Theme;

namespace FoulzDiscordBadgeSpoofer.Interface.Graphics.Animations;

public static class motion
{
    private static readonly Random Rng = new();

    public static void window_open(Window window)
    {
        if (window?.Content is not UIElement root) return;

        var scale = new ScaleTransform(0.94, 0.94);
        var lift = new TranslateTransform(0, 14);
        var group = new TransformGroup();
        group.Children.Add(scale);
        group.Children.Add(lift);
        root.RenderTransformOrigin = new Point(0.5, 0.55);
        root.RenderTransform = group;
        root.Opacity = 0;

        root.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation
        {
            From = 0,
            To = 1,
            Duration = TimeSpan.FromMilliseconds(320),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });

        var settle = new DoubleAnimation
        {
            From = 0.94,
            To = 1,
            Duration = TimeSpan.FromMilliseconds(560),
            EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.38 }
        };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, settle);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, settle.Clone());
        lift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation
        {
            From = 14,
            To = 0,
            Duration = TimeSpan.FromMilliseconds(560),
            EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 }
        });
    }

    public static void heartbeat(UIElement element, double low = 0.84, double high = 1.1, double seconds = 1.6)
    {
        if (element is null) return;

        element.RenderTransformOrigin = new Point(0.5, 0.5);
        var scale = new ScaleTransform(1, 1);
        element.RenderTransform = scale;

        var beat = new DoubleAnimation(low, high, TimeSpan.FromSeconds(seconds / 2))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, beat);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, beat.Clone());
    }

    public static void bob(UIElement element, double amplitude = 2, double seconds = 2.8)
    {
        if (element is null) return;

        var translate = new TranslateTransform();
        element.RenderTransform = translate;

        var drift = new DoubleAnimation(-amplitude, amplitude, TimeSpan.FromSeconds(seconds / 2))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        translate.BeginAnimation(TranslateTransform.YProperty, drift);
    }

    public static void breathe(UIElement element, double low = 0.2, double high = 0.5, double seconds = 2.8)
    {
        if (element is null) return;

        element.Opacity = low;
        var pulse = new DoubleAnimation(low, high, TimeSpan.FromSeconds(seconds / 2))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        element.BeginAnimation(UIElement.OpacityProperty, pulse);
    }

    public static void burst(Canvas host, Point origin, int sparks = 12)
    {
        if (host is null) return;

        var pink = palette.accent;
        var blush = Color.FromArgb(0xFF, 0xFF, 0xA8, 0xCF);
        var milky = Color.FromArgb(0xFF, 0xFF, 0xF2, 0xF9);

        for (var i = 0; i < sparks; i++)
        {
            var star = i % 5 == 0;
            UIElement mote;

            if (star)
            {
                var size = 6 + Rng.Next(4);
                mote = new Path
                {
                    Data = StreamGeometry.Parse("M6 0l1.1 4.9L12 6l-4.9 1.1L6 12l-1.1-4.9L0 6l4.9-1.1z"),
                    Width = size,
                    Height = size,
                    Stretch = Stretch.Uniform,
                    Fill = new SolidColorBrush(i % 10 == 0 ? milky : blush),
                    IsHitTestVisible = false
                };
            }
            else
            {
                var size = 2.5 + Rng.NextDouble() * 3.2;
                mote = new Ellipse
                {
                    Width = size,
                    Height = size,
                    Fill = new SolidColorBrush(i % 3 == 0 ? blush : i % 3 == 1 ? pink : milky),
                    IsHitTestVisible = false
                };
            }

            var jitterX = (Rng.NextDouble() - 0.5) * 10;
            var jitterY = (Rng.NextDouble() - 0.5) * 8;
            Canvas.SetLeft(mote, origin.X + jitterX);
            Canvas.SetTop(mote, origin.Y + jitterY);

            var translate = new TranslateTransform();
            var pop = new ScaleTransform(0.4, 0.4);
            mote.RenderTransformOrigin = new Point(0.5, 0.5);
            mote.RenderTransform = new TransformGroup { Children = { translate, pop } };
            host.Children.Add(mote);

            var dx = (Rng.NextDouble() - 0.5) * 92;
            var dy = -14 - Rng.NextDouble() * 52;
            var seconds = 0.62 + Rng.NextDouble() * 0.4;

            var glide = new DoubleAnimation
            {
                To = dx,
                Duration = TimeSpan.FromSeconds(seconds),
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseOut }
            };
            translate.BeginAnimation(TranslateTransform.XProperty, glide);

            var rise = new DoubleAnimation
            {
                To = dy,
                Duration = TimeSpan.FromSeconds(seconds),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            var settle = new DoubleAnimation
            {
                To = dy + 9,
                BeginTime = TimeSpan.FromSeconds(seconds),
                Duration = TimeSpan.FromSeconds(seconds * 0.7),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };
            translate.BeginAnimation(TranslateTransform.YProperty, rise);
            translate.BeginAnimation(TranslateTransform.YProperty, settle, HandoffBehavior.Compose);

            var bloom = new DoubleAnimation
            {
                To = 1,
                Duration = TimeSpan.FromMilliseconds(160),
                EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.4 }
            };
            pop.BeginAnimation(ScaleTransform.ScaleXProperty, bloom);
            pop.BeginAnimation(ScaleTransform.ScaleYProperty, bloom.Clone());

            var wink = new DoubleAnimation
            {
                From = 0.95,
                To = 0,
                BeginTime = TimeSpan.FromSeconds(seconds * 0.55),
                Duration = TimeSpan.FromMilliseconds(seconds * 450),
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseIn }
            };
            var total = TimeSpan.FromMilliseconds(seconds * 1000 + seconds * 450 + 60);
            wink.Completed += (_, _) => host.Children.Remove(mote);
            mote.BeginAnimation(UIElement.OpacityProperty, wink);
            _ = total;
        }
    }

    public static void mote(Canvas host, double x, double y)
    {
        if (host is null) return;

        var star = Rng.Next(2) == 0;
        UIElement sparkle;

        if (star)
        {
            sparkle = new Path
            {
                Data = StreamGeometry.Parse("M6 0l1.1 4.9L12 6l-4.9 1.1L6 12l-1.1-4.9L0 6l4.9-1.1z"),
                Width = 7,
                Height = 7,
                Stretch = Stretch.Uniform,
                Fill = new SolidColorBrush(Color.FromArgb(200, 0xFF, 0xD9, 0xEC)),
                IsHitTestVisible = false
            };
        }
        else
        {
            sparkle = new Ellipse
            {
                Width = 3,
                Height = 3,
                Fill = new SolidColorBrush(Color.FromArgb(190, 0xFF, 0xB8, 0xDA)),
                IsHitTestVisible = false
            };
        }

        Canvas.SetLeft(sparkle, x);
        Canvas.SetTop(sparkle, y);
        host.Children.Add(sparkle);

        var translate = new TranslateTransform();
        sparkle.RenderTransform = translate;

        var sway = new DoubleAnimation
        {
            To = (Rng.NextDouble() - 0.5) * 26,
            Duration = TimeSpan.FromSeconds(3.1),
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        translate.BeginAnimation(TranslateTransform.XProperty, sway);

        var climb = new DoubleAnimation
        {
            To = -70 - Rng.NextDouble() * 50,
            Duration = TimeSpan.FromSeconds(3.1),
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        translate.BeginAnimation(TranslateTransform.YProperty, climb);

        var fade = new DoubleAnimation
        {
            To = 0,
            Duration = TimeSpan.FromSeconds(3.1),
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseIn }
        };
        var breathe = new DoubleAnimation(0.15, 0.5, TimeSpan.FromMilliseconds(900))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        sparkle.BeginAnimation(UIElement.OpacityProperty, fade);
        sparkle.Opacity = 0.45;
        _ = breathe;

        fade.Completed += (_, _) => host.Children.Remove(sparkle);
    }

    public static LinearGradientBrush shimmer()
    {
        var baseColor = palette.accent;
        var glint = palette.mix(baseColor, Color.FromRgb(255, 255, 255), 0.55);

        var brush = new LinearGradientBrush();
        brush.StartPoint = new Point(0, 0);
        brush.EndPoint = new Point(1, 0);
        brush.SpreadMethod = GradientSpreadMethod.Repeat;
        brush.GradientStops.Add(new GradientStop(baseColor, 0));
        brush.GradientStops.Add(new GradientStop(baseColor, 0.34));
        brush.GradientStops.Add(new GradientStop(glint, 0.47));
        brush.GradientStops.Add(new GradientStop(baseColor, 0.6));
        brush.GradientStops.Add(new GradientStop(baseColor, 1));

        var slide = new TranslateTransform();
        brush.RelativeTransform = slide;
        slide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation
        {
            From = 0,
            To = 1,
            Duration = TimeSpan.FromSeconds(1.7),
            RepeatBehavior = RepeatBehavior.Forever
        });

        return brush;
    }

    public static LinearGradientBrush Shimmer { get; } = shimmer();
}
