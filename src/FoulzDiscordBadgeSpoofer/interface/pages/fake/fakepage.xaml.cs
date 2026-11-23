using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Theme;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Transitions;
using FoulzDiscordBadgeSpoofer.ViewModels;

namespace FoulzDiscordBadgeSpoofer.Interface.Pages.Fake;

public partial class FakePage : UserControl
{
    public FakePage()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        SearchField.SizeChanged += (_, _) => ResultsPopup.Width = SearchField.ActualWidth;
        ApplyShadows();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is FakeViewModel oldModel) oldModel.PropertyChanged -= OnModelPropertyChanged;
        if (e.NewValue is FakeViewModel model) model.PropertyChanged += OnModelPropertyChanged;
        transitions.stagger(this, 34);
    }

    private void OnModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {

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

        var cardShadow = new DropShadowEffect
        {
            BlurRadius = 24,
            ShadowDepth = 4,
            Opacity = 0.15,
            Color = accent
        };

        if (this.FindName("searchPanel") is Border searchPanel) searchPanel.Effect = cardShadow;
        if (this.FindName("pickedPanel") is Border pickedPanel) pickedPanel.Effect = panelShadow;
    }

    private void OnSearchFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (DataContext is FakeViewModel model && !model.ShowResults && model.HasResults)
            model.ShowResults = true;
    }

    private void OnSearchKey(object sender, KeyEventArgs e)
    {
        if (DataContext is not FakeViewModel model) return;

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
        if (DataContext is FakeViewModel model && sender is FrameworkElement element)
            model.Select(element.DataContext as FakeGameRow);
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        if (DataContext is FakeViewModel model) model.ShowResults = false;
    }
}
