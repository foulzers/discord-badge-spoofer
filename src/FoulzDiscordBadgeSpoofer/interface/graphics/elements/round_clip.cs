using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FoulzDiscordBadgeSpoofer.Interface.Graphics.Elements;

public class round_clip : Border
{
    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        var r = Math.Min(CornerRadius.TopLeft, Math.Min(size.Width, size.Height) / 2);
        Clip = new RectangleGeometry(new Rect(size), r, r);
        return size;
    }
}
