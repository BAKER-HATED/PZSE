using System.Windows.Controls;
using PZSE.Core.Trace;

namespace PZSE.Client.Controls;

public partial class TraceViewer : UserControl
{
    public TraceViewer()
    {
        InitializeComponent();
    }

    public void SetTrace(TraceNode? root)
    {
        TraceTree.ItemsSource = root?.Children;
    }
}
