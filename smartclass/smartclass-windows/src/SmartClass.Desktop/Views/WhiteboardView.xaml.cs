using System.Windows.Controls;
using SmartClass.Desktop.ViewModels;

namespace SmartClass.Desktop.Views;

public partial class WhiteboardView : UserControl
{
    public WhiteboardView()
    {
        InitializeComponent();
    }

    private void DrawingSurface_ContentModified(object? sender, EventArgs e)
    {
        if (DataContext is WhiteboardViewModel vm)
        {
            vm.NotifySurfaceModified();
        }
    }
}
