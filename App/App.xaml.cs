using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StockDesk.Data;
using StockDesk.Services;
using StockDesk.ViewModels;

namespace StockDesk;

public partial class App : Application
{
    private ServiceProvider? _services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // WPF formats bindings as US English unless told to use the user's regional settings.
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));

        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show($"Something went wrong: {args.Exception.Message}", "StockDesk", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        try
        {
            _services = ConfigureServices();
            await _services.GetRequiredService<DbInitializer>().InitializeAsync();
            MainWindow = new MainWindow { DataContext = _services.GetRequiredService<MainViewModel>() };
            MainWindow.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"StockDesk couldn't start: {ex.Message}", "StockDesk", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }

    private static ServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();
        services.AddDbContextFactory<AppDbContext>(options => options.UseSqlite($"Data Source={DatabasePath()}"));
        services.AddSingleton(BusinessProfile.Load(Path.Combine(AppContext.BaseDirectory, "business.json")));
        services.AddSingleton<DbInitializer>();
        services.AddSingleton<IProductService, ProductService>();
        services.AddSingleton<ICustomerService, CustomerService>();
        services.AddSingleton<IInvoiceService, InvoiceService>();
        services.AddSingleton<IInvoicePdfExporter, InvoicePdfExporter>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<DashboardViewModel>();
        services.AddSingleton<ProductsViewModel>();
        services.AddSingleton<CustomersViewModel>();
        services.AddSingleton<NewInvoiceViewModel>();
        services.AddSingleton<InvoicesViewModel>();
        services.AddSingleton<MainViewModel>();
        return services.BuildServiceProvider();
    }

    /// <summary>Set STOCKDESK_DB to use a different database file.</summary>
    private static string DatabasePath()
    {
        if (Environment.GetEnvironmentVariable("STOCKDESK_DB") is { Length: > 0 } custom) return custom;
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StockDesk");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, "stockdesk.db");
    }
}
