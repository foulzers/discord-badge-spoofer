using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace FoulzDiscordBadgeSpoofer.Interface.Graphics.Animations;

public static class animations
{
    public static void fade_in(FrameworkElement element, double delayMs = 0, double durationMs = 420)
    {
        if (element is null) return;
        element.Opacity = 0;
        element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation
        {
            From = 0,
            To = 1,
            Duration = TimeSpan.FromMilliseconds(durationMs),
            BeginTime = TimeSpan.FromMilliseconds(delayMs),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });
    }

    public static void rise(FrameworkElement element, double offset = 16, double delayMs = 0, double durationMs = 460)
    {
        if (element is null) return;
        var translate = new TranslateTransform(0, offset);
        element.RenderTransform = translate;
        translate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation
        {
            From = offset,
            To = 0,
            Duration = TimeSpan.FromMilliseconds(durationMs),
            BeginTime = TimeSpan.FromMilliseconds(delayMs),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });
    }

    public static void enter(FrameworkElement element, double delayMs = 0)
    {
        fade_in(element, delayMs);
        rise(element, 16, delayMs);
    }

    public static void pulse(FrameworkElement element, double amount = 1.05, double durationMs = 300)
    {
        if (element is null) return;
        var scale = element.RenderTransform as ScaleTransform;
        if (scale is null)
        {
            scale = new ScaleTransform(1, 1);
            element.RenderTransform = scale;
        }
        var animation = new DoubleAnimation
        {
            To = amount,
            Duration = TimeSpan.FromMilliseconds(durationMs * 0.4),
            AutoReverse = true,
            EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.5 }
        };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }
}
