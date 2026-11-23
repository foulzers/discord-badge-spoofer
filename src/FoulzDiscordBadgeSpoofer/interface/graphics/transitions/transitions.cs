using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace FoulzDiscordBadgeSpoofer.Interface.Graphics.Transitions;

public static class transitions
{
    public static void swap(FrameworkElement outgoing, FrameworkElement incoming)
    {
        if (outgoing is not null)
        {
            outgoing.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation
            {
                To = 0,
                Duration = TimeSpan.FromMilliseconds(140),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            });

            var lift = outgoing.RenderTransform as TranslateTransform ?? new TranslateTransform();
            outgoing.RenderTransform = lift;
            lift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation
            {
                To = -8,
                Duration = TimeSpan.FromMilliseconds(160),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            });
        }

        if (incoming is null) return;

        incoming.Opacity = 0;
        incoming.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation
        {
            From = 0,
            To = 1,
            Duration = TimeSpan.FromMilliseconds(260),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });

        var translate = new TranslateTransform(0, 14);
        var scale = new ScaleTransform(0.975, 0.975);
        var group = new TransformGroup();
        group.Children.Add(translate);
        group.Children.Add(scale);
        incoming.RenderTransform = group;

        translate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation
        {
            From = 14,
            To = 0,
            Duration = TimeSpan.FromMilliseconds(320),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation
        {
            From = 0.975,
            To = 1,
            Duration = TimeSpan.FromMilliseconds(340),
            EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.25 }
        });
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation
        {
            From = 0.975,
            To = 1,
            Duration = TimeSpan.FromMilliseconds(340),
            EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.25 }
        });

        cascade(incoming);
    }

    static void cascade(FrameworkElement page)
    {
        var host = first_panel(page);
        if (host is null) return;

        var index = 0;
        foreach (var child in host.Children.OfType<FrameworkElement>())
        {
            var start = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(60 + index * 55));
            var end = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(60 + index * 55 + 420));

            var fade = new DoubleAnimationUsingKeyFrames();
            fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, start));
            fade.KeyFrames.Add(new EasingDoubleKeyFrame(1, end, new CubicEase { EasingMode = EasingMode.EaseOut }));
            child.BeginAnimation(UIElement.OpacityProperty, fade);

            var lift = child.RenderTransform as TranslateTransform;
            if (lift is null && (child.RenderTransform is null || child.RenderTransform.Value.IsIdentity))
            {
                lift = new TranslateTransform();
                child.RenderTransform = lift;
            }
            if (lift is not null)
            {
                var rise = new DoubleAnimationUsingKeyFrames();
                rise.KeyFrames.Add(new DiscreteDoubleKeyFrame(18, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                rise.KeyFrames.Add(new DiscreteDoubleKeyFrame(18, start));
                rise.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(60 + index * 55 + 520)),
                    new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 }));
                lift.BeginAnimation(TranslateTransform.YProperty, rise);
            }

            if (++index > 8) break;
        }
    }

    static Panel? first_panel(DependencyObject root)
    {
        var queue = new Queue<DependencyObject>();
        queue.Enqueue(root);
        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            if (node is Panel panel && panel.Children.Count >= 2) return panel;
            foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>()) queue.Enqueue(child);
        }
        return null;
    }

    public static void stagger(DependencyObject root, double stepMs = 40, double startMs = 0)
    {
        if (root is null) return;
        var index = 0;
        foreach (var child in FoulzDiscordBadgeSpoofer.Interface.Configuration.configuration.descendants(root))
        {
            if (child is not FrameworkElement frame) continue;
            var delay = startMs + index * stepMs;
            frame.Opacity = 0;
            var translate = new TranslateTransform(0, 14);
            frame.RenderTransform = translate;
            frame.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(420),
                BeginTime = TimeSpan.FromMilliseconds(delay),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
            translate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation
            {
                From = 14,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(460),
                BeginTime = TimeSpan.FromMilliseconds(delay),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
            index++;
            if (index > 14) break;
        }
    }
}
