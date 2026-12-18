using System.Windows;
using System.Windows.Input;
using SmartClass.Desktop.ViewModels;

namespace SmartClass.Desktop.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private WindowStyle _previousStyle = WindowStyle.SingleBorderWindow;
    private WindowState _previousState = WindowState.Normal;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        _viewModel.FullScreenChanged += OnFullScreenChanged;
    }

    private void OnFullScreenChanged(object? sender, bool isFullScreen)
    {
        if (isFullScreen)
        {
            _previousStyle = WindowStyle;
            _previousState = WindowState;
            WindowStyle = WindowStyle.None;
            WindowState = WindowState.Maximized;
        }
        else
        {
            WindowStyle = _previousStyle;
            WindowState = _previousState;
        }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F11)
        {
            _viewModel.ToggleFullScreenCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && _viewModel.IsFullScreen)
        {
            _viewModel.ToggleFullScreenCommand.Execute(null);
            e.Handled = true;
        }
        else if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            if (e.Key == Key.Z && _viewModel.ActiveSection == AppSection.Whiteboard)
            {
                _viewModel.Whiteboard.UndoCommand.Execute(null);
                e.Handled = true;
            }
            else if (e.Key == Key.Y && _viewModel.ActiveSection == AppSection.Whiteboard)
            {
                _viewModel.Whiteboard.RedoCommand.Execute(null);
                e.Handled = true;
            }
            else if (e.Key == Key.S && _viewModel.ActiveSection == AppSection.Whiteboard)
            {
                _viewModel.Whiteboard.SaveLessonCommand.Execute(null);
                e.Handled = true;
            }
        }
    }
}
