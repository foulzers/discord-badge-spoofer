using System.Windows.Controls;
using FoulzDiscordBadgeSpoofer.Interface.Graphics.Transitions;

namespace FoulzDiscordBadgeSpoofer.Interface.Pages.Credits;

public partial class CreditsPage : UserControl
{
    public CreditsPage()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => transitions.stagger(this, 34);
    }
}
