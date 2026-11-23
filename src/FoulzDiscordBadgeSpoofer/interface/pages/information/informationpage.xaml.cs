using System.Windows;
using System.Windows.Controls;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Transitions;

namespace FoulzDiscordBadgeSpoofer.Interface.Pages.Information;

public partial class InformationPage : UserControl
{
    public InformationPage()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => transitions.stagger(this, 34);
    }

    private void OnProfileSize(object sender, SizeChangedEventArgs e)
    {
        if (profileCard is null) return;
        var w = profileCard.ActualWidth;
        var h = profileCard.ActualHeight;
        if (w <= 0 || h <= 0) return;
        profileCard.Clip = new System.Windows.Media.RectangleGeometry(new Rect(0, 0, w, h), 12, 12);
    }

    private void OnVisibilityToggle(object sender, RoutedEventArgs e)
    {
        if (visibility_state is null) return;
        visibility_state.Text = (sender as CheckBox)?.IsChecked == true ? "enabled" : "disabled";
    }
}
