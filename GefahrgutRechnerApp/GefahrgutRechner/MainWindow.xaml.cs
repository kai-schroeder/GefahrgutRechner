using GefahrgutRechner.ViewModels;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace GefahrgutRechner
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow(MainWindowViewModel viewModel)
        {
            InitializeComponent();

            DataContext = viewModel;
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
