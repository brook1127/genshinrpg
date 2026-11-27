using System.Windows;
using App.Infra.Session;
using Genshin.Gui.Services;
using Genshin.Gui.ViewModels;

namespace Genshin.Gui;

public partial class App : Application
{
    private MainViewModel? _viewModel;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var customDataDir = RpgAppSession.ParseDataDirArgument(e.Args, out _);
        var dispatcher = new WpfUiDispatcher(Dispatcher);
        _viewModel = new MainViewModel(customDataDir: customDataDir, dispatcher: dispatcher);

        var window = new MainWindow(_viewModel);
        MainWindow = window;
        window.Show();

        _ = _viewModel.LoadCatalogAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _viewModel?.Dispose();
        base.OnExit(e);
    }
}
