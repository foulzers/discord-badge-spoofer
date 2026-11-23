using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Transitions;
using FoulzDiscordBadgeSpoofer.ViewModels;

namespace FoulzDiscordBadgeSpoofer.Interface.Pages.Discord;

public partial class DiscordProcessPage : UserControl
{
    private FrameworkElement? _currentPanel;

    public DiscordProcessPage()
    {
        InitializeComponent();

        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is DiscordProcessViewModel oldVm) oldVm.PropertyChanged -= OnVmPropertyChanged;
            if (e.NewValue is DiscordProcessViewModel newVm)
            {
                newVm.PropertyChanged += OnVmPropertyChanged;

                ShowStage(newVm, animate: false);
            }
            transitions.stagger(this, 34);
        };
        Loaded += (_, _) => Dispatcher.BeginInvoke(SyncSelection, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not DiscordProcessViewModel vm) return;
        if (e.PropertyName is nameof(DiscordProcessViewModel.ShowPicker)
                            or nameof(DiscordProcessViewModel.ShowManualEntry)
                            or nameof(DiscordProcessViewModel.IsDetecting))
        {

            ShowStage(vm, animate: true);
        }
    }

    private void ShowStage(DiscordProcessViewModel vm, bool animate)
    {
        var next = vm.ShowManualEntry ? manualPanel : vm.IsDetecting ? detectPanel : pickerPanel;
        if (ReferenceEquals(next, _currentPanel)) return;

        pickerPanel.Visibility = ReferenceEquals(next, pickerPanel) ? Visibility.Visible : Visibility.Collapsed;
        manualPanel.Visibility = ReferenceEquals(next, manualPanel) ? Visibility.Visible : Visibility.Collapsed;
        detectPanel.Visibility = ReferenceEquals(next, detectPanel) ? Visibility.Visible : Visibility.Collapsed;

        if (animate) transitions.swap(null!, next);
        _currentPanel = next;
    }

    private void SyncSelection()
    {
        if (DataContext is not DiscordProcessViewModel { Selected: { } selected }) return;
        foreach (var node in FoulzDiscordBadgeSpoofer.Interface.Configuration.configuration.descendants(this))
        {
            if (node is RadioButton rb && ReferenceEquals(rb.Tag, selected)) rb.IsChecked = true;
        }
    }

    private void OnProcChecked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton rb && rb.Tag is DiscordProcessItem item && DataContext is DiscordProcessViewModel vm)
        {
            vm.Selected = item;
        }
    }
}
