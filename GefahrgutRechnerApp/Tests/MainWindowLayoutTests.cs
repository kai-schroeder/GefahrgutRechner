using GefahrgutRechner;
using GefahrgutRechner.Data;
using GefahrgutRechner.Import;
using GefahrgutRechner.Models;
using GefahrgutRechner.Services;
using GefahrgutRechner.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Tests;

public class MainWindowLayoutTests
{
    [Fact]
    public Task Inputs_AllowTenCharactersAndRejectOversizedPastes() =>
        WithWindowAsync((window, _) =>
        {
            foreach (var name in new[] { "SearchBox", "PackageCountBox", "QuantityBox" })
            {
                var box = (TextBox)window.FindName(name);
                Assert.Equal(10, box.MaxLength);
                box.Text = "1234";
                box.Select(0, 2);
                Assert.False(PasteCancelled(box, "12345678"));
                Assert.True(PasteCancelled(box, "123456789"));
            }
        });

    private static bool PasteCancelled(TextBox box, string text)
    {
        var data = new DataObject(DataFormats.UnicodeText, text);
        var args = new DataObjectPastingEventArgs(data, false, DataFormats.UnicodeText);
        box.RaiseEvent(args);
        return args.CommandCancelled;
    }

    [Fact]
    public Task FourCategoriesAndLongSpecification_KeepCargoAndWarningReachable() =>
        WithWindowAsync((window, vm) =>
        {
            foreach (var (category, factor) in new[] { (1, 50), (2, 3), (3, 1), (4, 0) })
            {
                vm.SelectedDangerousGood = new DangerousGood
                {
                    TransportCategory = category,
                    CalculationFactor = factor,
                    Specification = new string('A', 500)
                };
                vm.QuantityPerPackage = 25.12345678901234567890123456m;
                vm.AddCargoItemCommand.Execute(null);
            }
            Assert.Equal(4, vm.CargoItems.Count);

            var scroll = (ScrollViewer)window.Content;
            var cargo = (DataGrid)window.FindName("CargoGrid");
            var warning = (TextBlock)window.FindName("LimitWarningText");

            foreach (var size in new[] { new Size(1084, 710), new Size(800, 480), new Size(1200, 800) })
            {
                scroll.Measure(size);
                scroll.Arrange(new Rect(size));
                scroll.UpdateLayout();
                scroll.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

                Assert.True(cargo.ActualHeight >= 130);
                Assert.True(warning.ActualHeight > 0);
                Assert.Equal(vm.LimitWarning, warning.Text);
                if (size.Height >= 710)
                    Assert.Equal(0, scroll.ScrollableHeight);

                scroll.ScrollToBottom();
                scroll.ScrollToRightEnd();
                scroll.UpdateLayout();
                var corner = warning.TranslatePoint(new Point(warning.ActualWidth, warning.ActualHeight), scroll);
                Assert.InRange(corner.Y, warning.ActualHeight, size.Height);
                Assert.InRange(corner.X, warning.ActualWidth, size.Width);
            }
        });

    private static async Task WithWindowAsync(Action<MainWindow, MainWindowViewModel> check)
    {
        await using var db = new AdrDbContext(new DbContextOptionsBuilder<AdrDbContext>()
            .UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        var bam = new BamDatabaseInitializer(db, new BamDataImporter(db), TimeProvider.System);
        await bam.InitializeAsync(Path.Combine(AppContext.BaseDirectory, "DataImport"));
        using var client = new HttpClient();
        var vm = new MainWindowViewModel(new DangerousGoodsService(db), new AdrCalculationService(), new CargoTextService());

        // WPF-Layout auf einem STA-Thread messen, ohne ein Fenster anzuzeigen.
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var window = new MainWindow(vm, bam, new BamDownloadService(client));
                try
                {
                    check(window, vm);
                }
                finally
                {
                    window.Close();
                }
                done.SetResult();
            }
            catch (Exception ex)
            {
                done.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await done.Task;
    }
}
