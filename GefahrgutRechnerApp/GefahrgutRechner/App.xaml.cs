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

        public App()
        {
            var services = new ServiceCollection();

            services.AddDbContext<AdrDbContext>(options =>
                options.UseSqlite("Data Source=gefahrgut.db"));

            services.AddScoped<BamDataImporter>();

            services.AddScoped<BamDatabaseInitializer>();

            services.AddScoped<DangerousGoodsService>();

            services.AddScoped<MainWindowViewModel>();

            services.AddSingleton<MainWindow>();



            ServiceProvider = services.BuildServiceProvider();
        }



        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            using var scope = ServiceProvider.CreateScope();

            var initializer = scope.ServiceProvider
                .GetRequiredService<BamDatabaseInitializer>();

            var bamFilePath = Path.Combine(
                AppContext.BaseDirectory,
                "DataImport",
                "ADR25_csv.txt");

            if (!File.Exists(bamFilePath))
            {
                MessageBox.Show("Die BAM-ADR-Datendatei wurde nicht gefunden.", "Datei fehlt", MessageBoxButton.OK, MessageBoxImage.Error);
                
                Shutdown();
                return; 
            }

            await initializer.InitializeAsync(bamFilePath);

            var mainWindow = ServiceProvider.GetRequiredService<MainWindow>();
            mainWindow.Show();
        }
    }

}
