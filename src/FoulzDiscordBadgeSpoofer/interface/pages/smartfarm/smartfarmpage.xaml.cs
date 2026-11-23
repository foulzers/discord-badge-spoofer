using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Effects;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Theme;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Transitions;
using FoulzDiscordBadgeSpoofer.ViewModels;

namespace FoulzDiscordBadgeSpoofer.Interface.Pages.SmartFarm;

public partial class SmartFarmPage : UserControl
{
    public SmartFarmPage()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        SearchField.SizeChanged += (_, _) => ResultsPopup.Width = SearchField.ActualWidth;
        ApplyShadows();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        transitions.stagger(this, 34);
    }

    private void ApplyShadows()
    {
        var accent = palette.accent;

        var cardShadow = new DropShadowEffect
        {
            BlurRadius = 24,
            ShadowDepth = 4,
            Opacity = 0.15,
            Color = accent
        };

        var panelShadow = new DropShadowEffect
        {
            BlurRadius = 18,
            ShadowDepth = 0,
            Opacity = 0.12,
            Color = accent
        };

        if (this.FindName("pickPanel") is Border pick) pick.Effect = cardShadow;
        if (this.FindName("optionsPanel") is Border options) options.Effect = panelShadow;
        if (this.FindName("logPanel") is Border log) log.Effect = panelShadow;
    }

    private void OnSearchFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (DataContext is SmartFarmViewModel model && !model.ShowResults && model.HasResults)
            model.ShowResults = true;
    }

    private void OnSearchKey(object sender, KeyEventArgs e)
    {
        if (DataContext is not SmartFarmViewModel model) return;

        switch (e.Key)
        {
            case Key.Down:
                model.MoveHighlight(1);
                e.Handled = true;
                break;
            case Key.Up:
                model.MoveHighlight(-1);
                e.Handled = true;
                break;
            case Key.Enter:
                model.PickHighlight();
                e.Handled = true;
                break;
            case Key.Escape:
                model.ShowResults = false;
                e.Handled = true;
                break;
        }
    }

    private void OnRowClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is SmartFarmViewModel model && sender is FrameworkElement element)
            model.Add(element.DataContext as SmartSearchRow);
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        if (DataContext is SmartFarmViewModel model) model.ShowResults = false;
    }
}
