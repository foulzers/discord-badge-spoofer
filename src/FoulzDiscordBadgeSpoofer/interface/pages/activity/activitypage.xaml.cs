using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Animations;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Theme;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Transitions;

namespace FoulzDiscordBadgeSpoofer.Interface.Pages.Activity;

public partial class ActivityPage : UserControl
{
    public ActivityPage()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => transitions.stagger(this, 34);
        Loaded += (_, _) => motion.heartbeat(statusDot, 0.7, 1.18, 1.5);
        ApplyShadows();
    }

    private void ApplyShadows()
    {
        var accent = palette.accent;

        var panelShadow = new DropShadowEffect
        {
            BlurRadius = 18,
            ShadowDepth = 0,
            Opacity = 0.12,
            Color = accent
        };

        var compactShadow = new DropShadowEffect
        {
            BlurRadius = 12,
            ShadowDepth = 0,
            Opacity = 0.08,
            Color = accent
        };

        if (this.FindName("statusPanel") is Border statusPanel) statusPanel.Effect = panelShadow;
        if (this.FindName("logPanel") is Border logPanel) logPanel.Effect = compactShadow;
    }
}
