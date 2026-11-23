using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace FoulzDiscordBadgeSpoofer.Interface.Configuration;

public static class configuration
{
    public static T? find<T>(DependencyObject? root, string name) where T : FrameworkElement
    {
        if (root is null) return null;
        if (root is T typed && typed.Name == name) return typed;
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match && match.Name == name) return match;
            var nested = find<T>(child, name);
            if (nested is not null) return nested;
        }
        return null;
    }

    public static IEnumerable<DependencyObject> descendants(DependencyObject? root)
    {
        if (root is null) yield break;
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var nested in descendants(child)) yield return nested;
        }
    }
}
