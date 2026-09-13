using GefahrgutRechner.Data;
using GefahrgutRechner.Import;
using GefahrgutRechner.Services;

using GefahrgutRechner.ViewModels;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Configuration;
using System.Data;
using System.IO;
using System.Windows;

namespace GefahrgutRechner
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public static ServiceProvider ServiceProvider { get; private set; } = null;
        private IServiceScope? _appScope;

        public App()
        {
            var services = new ServiceCollection();

            services.AddDbContext<AdrDbContext>(options =>
                options.UseSqlite("Data Source=gefahrgut.db"));

            services.AddScoped<BamDataImporter>();

            services.AddScoped<BamDatabaseInitializer>();

            services.AddScoped<DangerousGoodsService>();

            services.AddScoped<MainWindowViewModel>();

            services.AddScoped<MainWindow>();

            services.AddScoped<AdrCalculationService>();

            services.AddScoped<CargoTextService>();

            ServiceProvider = services.BuildServiceProvider();
        }



        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            _appScope = ServiceProvider.CreateScope();

            var initializer = _appScope.ServiceProvider
                .GetRequiredService<BamDatabaseInitializer>();

            var bamFilePath = Path.Combine(
                AppContext.BaseDirectory,
                "DataImport",
                "ADR25_csv.txt");

            if (!File.Exists(bamFilePath))
            {
                MessageBox.Show(
                    $"Die BAM-Datendatei wurde nicht gefunden:\n{bamFilePath}",
                    "Datei fehlt",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Shutdown();
                return;
            }

            await initializer.InitializeAsync(bamFilePath);

            var mainWindow = _appScope.ServiceProvider
                .GetRequiredService<MainWindow>();

            mainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _appScope?.Dispose();

            base.OnExit(e);
        }
    }

}
