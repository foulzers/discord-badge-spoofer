using System.Windows;
using System.Windows.Controls;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Transitions;

namespace FoulzDiscordBadgeSpoofer.Interface.Pages.Onboarding;

public partial class OnboardingPage : UserControl
{
    public OnboardingPage()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => transitions.stagger(this, 34);
    }
}
