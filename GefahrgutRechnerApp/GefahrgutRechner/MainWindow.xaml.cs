using GefahrgutRechner.ViewModels;
using GefahrgutRechner.Import;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GefahrgutRechner
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly BamDatabaseInitializer _bam;
        private readonly BamDownloadService _download;

        public MainWindow(MainWindowViewModel viewModel, BamDatabaseInitializer bam, BamDownloadService download)
        {
            InitializeComponent();

            DataContext = viewModel;
            _bam = bam;
            _download = download;
            ShowBamStatus();
        }

        private void ShowBamStatus()
        {
            var data = _bam.Current;
            BamStatus.Text = $"ADR {data.AdrYear} · {data.RecordCount} Datensätze";
            BamStatus.ToolTip = $"Import am {data.ImportedAtUtc:dd.MM.yyyy HH:mm} UTC\n" +
                $"SHA-256 der CSV (lokal berechnet)\n{data.CsvSha256}";
        }

        private async void CheckBam_Click(object sender, RoutedEventArgs e)
        {
            CheckBamButton.IsEnabled = false;
            BamStatus.Text = "BAM-Download wird geprüft …";
            try
            {
                var candidate = await _download.DownloadAsync();
                if (!IsLoaded)
                    return;

                var viewModel = (MainWindowViewModel)DataContext;
                var reason = _bam.GetUpdateBlockReason(candidate);
                if (reason == null && viewModel.CargoItems.Count != 0)
                    reason = "Bitte die aktuelle Ladung abschließen und bei leerer Ladung erneut prüfen.";

                var info = $"BAM-Download für ADR {candidate.AdrYear} mit {candidate.RecordCount} Datensätzen.\n" +
                    $"Aktiv ist ADR {_bam.Current.AdrYear} mit {_bam.Current.RecordCount} Datensätzen.\n\n";
                if (candidate.MissingFactorCount > 0)
                    info += $"Im Download fehlt bei {candidate.MissingFactorCount} Einträgen der Kategorien 1 bis 3 " +
                            "der Multiplikator. Diese Einträge sind nicht berechenbar.\n\n";

                if (reason != null)
                {
                    MessageBox.Show(this, info + reason, "BAM-Datenstand", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                if (MessageBox.Show(this, info + "Die CSV-Datei hat sich geändert. Lokale Stammdaten ersetzen?",
                    "BAM-Aktualisierung", MessageBoxButton.YesNo, MessageBoxImage.Question,
                    MessageBoxResult.No) != MessageBoxResult.Yes)
                    return;

                IsEnabled = false;
                BamStatus.Text = "BAM-Daten werden übernommen …";
                await _bam.InstallAsync(candidate);
                viewModel.ClearSearchResults();
                IsEnabled = true;
                MessageBox.Show(this, $"ADR {candidate.AdrYear} wurde übernommen. Bitte die Suche erneut starten.",
                    "BAM-Aktualisierung", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                if (!IsLoaded)
                    return;
                IsEnabled = true;
                string message = ex switch
                {
                    OperationCanceledException => "Die Zeit für den BAM-Download ist abgelaufen.",
                    HttpRequestException => "BAM-Download fehlgeschlagen. Bitte die Verbindung prüfen und erneut versuchen.",
                    CsvHelper.CsvHelperException => "Das Format der BAM-Tabelle ist ungültig.",
                    _ => ex.Message
                };
                MessageBox.Show(this, message, "BAM-Aktualisierung fehlgeschlagen", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsEnabled = true;
                CheckBamButton.IsEnabled = true;
                ShowBamStatus();
            }
        }

        private void Input_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            if (e.OriginalSource is not TextBox box || box.MaxLength == 0 ||
                e.DataObject.GetData(e.FormatToApply) is not string text)
                return;

            // WPF würde sonst z. B. eine zu lange Menge stillschweigend kürzen.
            if (text.Length > box.MaxLength - box.Text.Length + box.SelectionLength)
            {
                e.CancelCommand();
                if (IsVisible)
                    MessageBox.Show(this, $"Die Eingabe darf höchstens {box.MaxLength} Zeichen enthalten.",
                        "Einfügen nicht möglich", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void SelectionGrid_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None ||
                sender is not DataGrid { SelectedItem: not null })
                return;

            e.Handled = true;
            if (sender == SearchResultsGrid)
                ((MainWindowViewModel)DataContext).SelectedCargoItem = null;

            PackageCountBox.Focus();
            PackageCountBox.SelectAll();
        }

        private void CargoInput_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None)
                return;

            // Nach einem Fokuswechsel darf gehaltenes Enter keine Position übernehmen.
            if (e.IsRepeat)
            {
                e.Handled = true;
                return;
            }

            if (sender == PackageCountBox &&
                DataContext is MainWindowViewModel { PackageCount: > 0, QuantityPerPackage: <= 0 })
            {
                e.Handled = true;
                QuantityBox.Focus();
                QuantityBox.SelectAll();
            }
        }
    }
}
