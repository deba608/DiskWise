using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace DiskWise.App.Controls;

/// <summary>Text inside a control template that screen readers can still find. WPF hides such text by default.</summary>
public sealed class SpokenText : TextBlock
{
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    private sealed class Peer(TextBlock owner) : TextBlockAutomationPeer(owner)
    {
        protected override bool IsControlElementCore() => true;
    }
}
