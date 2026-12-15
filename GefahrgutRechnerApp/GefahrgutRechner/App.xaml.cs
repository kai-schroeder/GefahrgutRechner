using GefahrgutRechner.Data;
using GefahrgutRechner.Import;
using GefahrgutRechner.Services;

using GefahrgutRechner.ViewModels;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Configuration;
using System.Data;
using System.IO;
using System.Net.Http;
using System.Windows;

namespace GefahrgutRechner
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public static ServiceProvider ServiceProvider { get; private set; } = null!;
        private IServiceScope? _appScope;

        public App()
        {
            var services = new ServiceCollection();

            services.AddDbContext<AdrDbContext>(options =>
                options.UseSqlite("Data Source=gefahrgut.db"));

            services.AddScoped<BamDataImporter>();

            services.AddScoped<BamDatabaseInitializer>();
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton(_ => new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
            {
                Timeout = TimeSpan.FromSeconds(30),
                MaxResponseContentBufferSize = 16 * 1024 * 1024
            });
            services.AddSingleton<BamDownloadService>();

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

            try
            {
                var warning = await initializer.InitializeAsync(Path.Combine(AppContext.BaseDirectory, "DataImport"));
                if (warning != null)
                    MessageBox.Show(warning, "BAM-Datenstand", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Die BAM-Daten konnten nicht geladen werden.\n{ex.Message}",
                    "Fehler beim Start",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Shutdown();
                return;
            }

            var mainWindow = _appScope.ServiceProvider
                .GetRequiredService<MainWindow>();

            mainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _appScope?.Dispose();
            ServiceProvider.Dispose();

            base.OnExit(e);
        }
    }

}
