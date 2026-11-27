using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using Genshin.Gui.ViewModels;

namespace Genshin.Gui;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        DataContext = _viewModel;

        _viewModel.ConsoleTextUpdated += ScrollConsoleToEnd;
        _viewModel.PickPortraitFileDialog = ShowPickPortraitFileDialog;
        _viewModel.PickExportMarkdownFileDialog = ShowExportMarkdownFileDialog;
    }

    private void ScrollConsoleToEnd()
    {
        ConsoleOutputBox.CaretIndex = ConsoleOutputBox.Text.Length;
        ConsoleOutputBox.ScrollToEnd();
    }

    private void CommandInputBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            _viewModel.SubmitConsoleInputCommand.Execute(null);
            e.Handled = true;
        }
    }

    private string? ShowPickPortraitFileDialog()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Оберіть файл портрета персонажа",
            Filter = "Зображення (*.png;*.jpg;*.jpeg;*.webp;*.bmp)|*.png;*.jpg;*.jpeg;*.webp;*.bmp|Усі файли (*.*)|*.*"
        };

        return dialog.ShowDialog(this) == true ? dialog.FileName : null;
    }

    private string? ShowExportMarkdownFileDialog(string defaultPath)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Експорт журналу в Markdown",
            FileName = System.IO.Path.GetFileName(defaultPath),
            InitialDirectory = System.IO.Path.GetDirectoryName(defaultPath),
            Filter = "Markdown (*.md)|*.md|Усі файли (*.*)|*.*"
        };

        return dialog.ShowDialog(this) == true ? dialog.FileName : null;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        _viewModel.ConsoleTextUpdated -= ScrollConsoleToEnd;
        _viewModel.Shutdown();
        base.OnClosing(e);
    }
}
