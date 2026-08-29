using GefahrgutRechner.Data;
using GefahrgutRechner.Import;
using GefahrgutRechner.Services;

using GefahrgutRechner.ViewModels;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Configuration;
using System.Data;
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



        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var mainWindow = ServiceProvider.GetRequiredService<MainWindow>();
            mainWindow.Show();
        }
    }

}
