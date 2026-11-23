using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Theme;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Transitions;
using FoulzDiscordBadgeSpoofer.ViewModels;

namespace FoulzDiscordBadgeSpoofer.Interface.Pages.Farm;

public partial class FarmPage : UserControl
{
    public FarmPage()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => transitions.stagger(this, 34);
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

        var cardShadow = new DropShadowEffect
        {
            BlurRadius = 24,
            ShadowDepth = 4,
            Opacity = 0.15,
            Color = accent
        };

        if (this.FindName("settingsPanel") is Border settingsPanel) settingsPanel.Effect = panelShadow;
        if (this.FindName("statsPanel") is Border statsPanel) statsPanel.Effect = panelShadow;
        if (this.FindName("nowPlayingPanel") is Border nowPlayingPanel) nowPlayingPanel.Effect = cardShadow;
        if (this.FindName("logPanel") is Border logPanel) logPanel.Effect = panelShadow;

        if (this.FindName("detectionTile") is Border detectionTile) detectionTile.Effect = compactShadow;
        if (this.FindName("rotationTile") is Border rotationTile) rotationTile.Effect = compactShadow;
        if (this.FindName("catalogTile") is Border catalogTile) catalogTile.Effect = compactShadow;
    }

    private void OnStartClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is FarmViewModel model) model.StartCommand.Execute(null);
    }

    private void OnStopClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is FarmViewModel model) model.StopCommand.Execute(null);
    }
}