using System.Windows;
using LabelDesk.Printing;
using LabelDesk.Services;
using LabelDesk.ViewModels;
using LabelDesk.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace LabelDesk;

public partial class App : Application
{
    private IHost? _host;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddSingleton<IDataPathService, DataPathService>();
                services.AddSingleton<IAppLog, FileAppLog>();
                services.AddSingleton<ISettingsStore, JsonSettingsStore>();
                services.AddSingleton<IDataBootstrapper, DataBootstrapper>();
                services.AddSingleton<IProductRepository, JsonProductRepository>();
                services.AddSingleton<IProductTypeRepository, JsonProductTypeRepository>();
                services.AddSingleton<IPrintHistoryRepository, JsonPrintHistoryRepository>();
                services.AddSingleton<ILocalizationService, LocalizationService>();
                services.AddSingleton<IThemeService, ThemeService>();
                services.AddSingleton<IBarcodeService, BarcodeService>();
                services.AddSingleton<ILabelRenderer, LabelRenderer>();
                services.AddSingleton<ILabelPdfExportService, LabelPdfExportService>();
                services.AddSingleton<IFileDialogService, FileDialogService>();
                services.AddSingleton<IConfirmationDialogService, ConfirmationDialogService>();
                services.AddSingleton<WindowsRawPrinterService>();
                services.AddSingleton<IPrinterService>(sp => sp.GetRequiredService<WindowsRawPrinterService>());
                services.AddSingleton<INavigationService, NavigationService>();
                services.AddSingleton<IPrintPipelineService, PrintPipelineService>();
                services.AddSingleton<ITextExtractionEngine, TextExtractionEngine>();
                services.AddSingleton<IFileTableReader, FileTableReader>();
                services.AddSingleton<IProductImportService, ProductImportService>();
                services.AddSingleton<IGlobalKeyboardHookService, GlobalKeyboardHookService>();
                services.AddSingleton<IDynamicFieldService, DynamicFieldService>();
                services.AddSingleton<IHelpContentService, HelpContentService>();

                services.AddSingleton<ManageViewModel>();
                services.AddSingleton<PrintViewModel>();
                services.AddSingleton<HistoryViewModel>();
                services.AddSingleton<LayoutEditorViewModel>();
                services.AddSingleton<TypesViewModel>();
                services.AddSingleton<ImportViewModel>();
                services.AddSingleton<HelpViewModel>();
                services.AddSingleton<SettingsViewModel>();
                services.AddSingleton<MainShellViewModel>();
                services.AddSingleton<MainShellView>();
                services.AddSingleton<CompactHudWindow>();
            })
            .Build();

        var bootstrapper = _host.Services.GetRequiredService<IDataBootstrapper>();
        var seed = bootstrapper.EnsureSeeded();
        if (seed.IsFailure)
        {
            MessageBox.Show(seed.Error ?? "Could not initialize data.", "LabelDesk", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        var settings = _host.Services.GetRequiredService<ISettingsStore>().Load();
        _host.Services.GetRequiredService<ILocalizationService>().SetLanguage(settings.Language);

        var shell = _host.Services.GetRequiredService<MainShellView>();
        MainWindow = shell;
        shell.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync(TimeSpan.FromSeconds(2));
            _host.Dispose();
        }

        base.OnExit(e);
    }
}
