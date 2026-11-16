using System.Windows.Controls;
using PZSE.Client.Trace;

namespace PZSE.Client.Controls;

public partial class TraceViewer : UserControl
{
    public TraceViewer()
    {
        InitializeComponent();
    }

    public void SetTrace(TraceNode root)
    {
        TraceTree.ItemsSource = root.Children;
    }
}