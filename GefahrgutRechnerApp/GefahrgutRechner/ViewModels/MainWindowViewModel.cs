using GefahrgutRechner.Commands;
using GefahrgutRechner.Models;
using GefahrgutRechner.Services;
using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;

namespace GefahrgutRechner.ViewModels;

public class MainWindowViewModel : INotifyPropertyChanged, INotifyDataErrorInfo
{
    private static readonly CultureInfo InputCulture = CultureInfo.GetCultureInfo("de-DE");
    private readonly DangerousGoodsService _dangerousGoodsService;
    private readonly AdrCalculationService _calculationService;
    private string _searchText = string.Empty;
    private DangerousGood? _selectedDangerousGood;
    private CargoItemViewModel? _selectedCargoItem;
    private string _packageCountText = "1";
    private string? _quantityPerPackageText;
    private string? _errorMessage;
    private readonly CargoTextService _cargoTextService;
    private readonly Action<string> _copyToClipboard;
    private int _copyMessageVersion;
    public ObservableCollection<DangerousGood> SearchResults { get; } = [];
    public ObservableCollection<CargoItemViewModel> CargoItems { get; } = [];
    public AsyncRelayCommand CopyCargoTextCommand { get; }

    public string? SearchMessage
    {
        get;
        private set
        {
            field = value;
            OnPropertyChanged();
        }
    }

    public string? CopyMessage
    {
        get;
        private set
        {
            field = value;
            OnPropertyChanged();
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (_searchText == value)
                return;

            _searchText = value;
            SearchMessage = null;
            OnPropertyChanged();

            SearchCommand.RaiseCanExecuteChanged();
        }
    }

    public DangerousGood? SelectedDangerousGood
    {
        get => _selectedDangerousGood;
        set
        {
            if (_selectedDangerousGood == value)
                return;

            _selectedDangerousGood = value;
            if (value is not null)
                SelectedCargoItem = null;

            OnPropertyChanged();

            AddCargoItemCommand.RaiseCanExecuteChanged();
        }
    }

    public CargoItemViewModel? SelectedCargoItem
    {
        get => _selectedCargoItem;
        set
        {
            if (_selectedCargoItem == value)
                return;

            _selectedCargoItem = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ConfirmCargoItemCommand));
            EditCargoItemCommand.RaiseCanExecuteChanged();
            RemoveCargoItemCommand.RaiseCanExecuteChanged();

            if (_selectedCargoItem is not null)
            {
                PackageCount =
                    _selectedCargoItem.PackageCount;

                QuantityPerPackage =
                    _selectedCargoItem.QuantityPerPackage;
            }
        }
    }

    public string PackageCountText
    {
        get => _packageCountText;
        set
        {
            if (_packageCountText == value)
                return;

            _packageCountText = value;
            OnInputChanged(nameof(PackageCount));
        }
    }

    public string? QuantityPerPackageText
    {
        get => _quantityPerPackageText;
        set
        {
            if (_quantityPerPackageText == value)
                return;

            _quantityPerPackageText = value;
            OnInputChanged(nameof(QuantityPerPackage));
        }
    }

    public int PackageCount
    {
        get => int.TryParse(PackageCountText.AsSpan().Trim(), NumberStyles.None, InputCulture, out var count)
            ? count : 0;
        set => PackageCountText = value.ToString(InputCulture);
    }

    public decimal QuantityPerPackage
    {
        get
        {
            var text = QuantityPerPackageText.AsSpan().Trim();
            if (text.IsEmpty || !char.IsAsciiDigit(text[0]) || !char.IsAsciiDigit(text[^1]))
                return 0;

            return decimal.TryParse(text, NumberStyles.AllowDecimalPoint, InputCulture, out var quantity)
                ? quantity : 0;
        }
        set => QuantityPerPackageText = value.ToString(InputCulture);
    }

    private string? PackageCountError => PackageCount > 0
        ? null : "Bitte eine ganze Anzahl größer als 0 eingeben.";

    // Nach dem Start und dem Hinzufügen ist die Menge noch unberührt.
    private string? QuantityError => QuantityPerPackageText is null || QuantityPerPackage > 0
        ? null : "Bitte eine Menge größer als 0 ohne Tausendertrennzeichen eingeben, z. B. 1,5.";

    public bool HasErrors => PackageCountError is not null || QuantityError is not null;
    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    public IEnumerable GetErrors(string? propertyName)
    {
        var error = propertyName switch
        {
            nameof(PackageCountText) => PackageCountError,
            nameof(QuantityPerPackageText) => QuantityError,
            _ => null
        };
        return error is null ? Array.Empty<string>() : new[] { error };
    }

    private void OnInputChanged(string numericProperty, [CallerMemberName] string textProperty = "")
    {
        _errorMessage = null;
        OnPropertyChanged(textProperty);
        OnPropertyChanged(numericProperty);
        OnPropertyChanged(nameof(ErrorMessage));
        OnPropertyChanged(nameof(HasErrors));
        ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(textProperty));
        AddCargoItemCommand.RaiseCanExecuteChanged();
        EditCargoItemCommand.RaiseCanExecuteChanged();
    }

    public decimal TotalPoints =>
        _calculationService.CalculateTotalPoints(
            CargoItems.Select(x => x.CargoItem));

    public IEnumerable<CategorySummary> CategorySummaries =>
        _calculationService.CalculateCategorySummaries(
            CargoItems.Select(x => x.CargoItem));

    public bool IsWithinLimit =>
        _calculationService.IsWithinLimit(
            CargoItems.Select(x => x.CargoItem));

    public string LimitStatus => $"{NumberDisplay.Format(TotalPoints)} / 1000 Punkte";

    public AsyncRelayCommand SearchCommand { get; }
    public AsyncRelayCommand AddCargoItemCommand { get; }
    public AsyncRelayCommand EditCargoItemCommand { get; }
    public AsyncRelayCommand RemoveCargoItemCommand { get; }
    public ICommand ConfirmCargoItemCommand =>
        SelectedCargoItem is null ? AddCargoItemCommand : EditCargoItemCommand;

    public MainWindowViewModel(
        DangerousGoodsService dangerousGoodsService,
        AdrCalculationService calculationService,
        CargoTextService cargoTextService,
        Action<string>? copyToClipboard = null)
    {
        _dangerousGoodsService = dangerousGoodsService;
        _calculationService = calculationService;
        _cargoTextService = cargoTextService;
        _copyToClipboard = copyToClipboard ?? Clipboard.SetText;

        SearchCommand = new AsyncRelayCommand(SearchAsync, () => !string.IsNullOrWhiteSpace(SearchText));

        AddCargoItemCommand = new AsyncRelayCommand(AddCargoItemAsync, 
            () => 
                SelectedDangerousGood is not null &&
                PackageCount > 0 &&
                QuantityPerPackage > 0);

        RemoveCargoItemCommand = new AsyncRelayCommand(RemoveCargoItemAsync, () => SelectedCargoItem is not null);

        EditCargoItemCommand = new AsyncRelayCommand(EditCargoItemAsync, 
            () => 
            SelectedCargoItem is not null &&
            PackageCount > 0 &&
            QuantityPerPackage > 0);

        CopyCargoTextCommand = new AsyncRelayCommand(CopyCargoTextAsync, CanCopyCargoText);

    }

    public void ClearSearchResults()
    {
        SearchMessage = null;
        SelectedDangerousGood = null;
        SearchResults.Clear();
    }

    private async Task SearchAsync()
    {
        ClearSearchResults();
        var term = SearchText;
        if (string.IsNullOrWhiteSpace(term))
            return;

        var results = IsUnNumber(term)
            ? await _dangerousGoodsService.SearchByUnNumberAsync(term)
            : await _dangerousGoodsService.SearchByNameAsync(term);

        if (SearchText != term)
            return;

        if (results.Count == 0)
            SearchMessage = $"Kein Gefahrgut für „{term.Trim()}“ gefunden.";

        foreach (var result in results)
        {
            SearchResults.Add(result);
        }
    }

    private Task AddCargoItemAsync()
    {
        ErrorMessage = null;

        if (SelectedDangerousGood is null)
        {
            ErrorMessage = "Bitte zuerst ein Gefahrgut auswählen.";
            return Task.CompletedTask;
        }

        if (PackageCount <= 0)
        {
            ErrorMessage = "Die Anzahl der Verpackungen muss größer als 0 sein.";
            return Task.CompletedTask;
        }

        if (QuantityPerPackage <= 0)
        {
            ErrorMessage = "Die Menge je Verpackung muss größer als 0 sein.";
            return Task.CompletedTask;
        }

        var cargoItem = new CargoItem
        {
            DangerousGood = SelectedDangerousGood,
            PackageCount = PackageCount,
            QuantityPerPackage = QuantityPerPackage
        };

        try
        {
            // Berechnung einmal bewusst ausführen,
            // um nicht berechenbare Datensätze abzufangen.
            _calculationService.CalculatePoints(cargoItem);
            var cargoItemViewModel =
                new CargoItemViewModel(
                    cargoItem,
                    _calculationService);

            CargoItems.Add(cargoItemViewModel);

            UpdateCalculatedProperties();

            PackageCount = 1;
            QuantityPerPackageText = null;
        }
        catch (InvalidOperationException ex)
        {
            ErrorMessage = ex.Message;
        }

        return Task.CompletedTask;
    }

    private Task RemoveCargoItemAsync()
    {
        if (SelectedCargoItem is null)
            return Task.CompletedTask;

        CargoItems.Remove(SelectedCargoItem);

        SelectedCargoItem = null;

        UpdateCalculatedProperties();

        return Task.CompletedTask;
    }

    private void UpdateCalculatedProperties()
    {
        CopyMessage = null;
        OnPropertyChanged(nameof(CategorySummaries));
        OnPropertyChanged(nameof(TotalPoints));
        OnPropertyChanged(nameof(IsWithinLimit));
        OnPropertyChanged(nameof(LimitStatus));
        OnPropertyChanged(nameof(LimitWarning));
        CopyCargoTextCommand.RaiseCanExecuteChanged();
    }

    private static bool IsUnNumber(string value)
    {
        var normalized = value
            .Trim()
            .Replace(
                "UN",
                "",
                StringComparison.OrdinalIgnoreCase)
            .Trim();

        return int.TryParse(normalized, out _);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName));
    }

    public string? ErrorMessage
    {
        get => _errorMessage ?? PackageCountError ?? QuantityError;
        set
        {
            if (_errorMessage == value)
                return;

            _errorMessage = value;
            OnPropertyChanged();
        }
    }

    private Task EditCargoItemAsync()
    {
        ErrorMessage = null;

        if (SelectedCargoItem is null)
        {
            ErrorMessage = "Bitte zuerst eine Ladungsposition auswählen.";
            return Task.CompletedTask;
        }

        if (PackageCount <= 0)
        {
            ErrorMessage = "Die Anzahl der Verpackungen muss größer als 0 sein.";
            return Task.CompletedTask;
        }

        if (QuantityPerPackage <= 0)
        {
            ErrorMessage = "Die Menge je Verpackung muss größer als 0 sein.";
            return Task.CompletedTask;
        }

        var updatedItem = new CargoItem
        {
            DangerousGood = SelectedCargoItem.CargoItem.DangerousGood,
            PackageCount = PackageCount,
            QuantityPerPackage = QuantityPerPackage
        };

        try
        {
            _calculationService.CalculatePoints(updatedItem);

            var index = CargoItems.IndexOf(SelectedCargoItem);

            CargoItems[index] =
                new CargoItemViewModel(
                    updatedItem,
                    _calculationService);

            SelectedCargoItem = CargoItems[index];

            UpdateCalculatedProperties();
        }
        catch (InvalidOperationException ex)
        {
            ErrorMessage = ex.Message;
        }

        return Task.CompletedTask;
    }

    public string LimitWarning => IsWithinLimit
                                ? string.Empty
                                : "Freistellungsgrenze nach ADR 1.1.3.6 überschritten.";

    private bool CanCopyCargoText() => CargoItems.Count > 0 && IsWithinLimit;

    private Task CopyCargoTextAsync()
    {
        if (!CanCopyCargoText())
            return Task.CompletedTask;

        var text = CreateCargoText();
        var version = ++_copyMessageVersion;
        try
        {
            _copyToClipboard(text);
            CopyMessage = "Ladungstext in die Zwischenablage kopiert.";
            _ = ClearCopyMessageAsync(version);
        }
        catch (Exception ex) when (ex is ExternalException or InvalidOperationException)
        {
            CopyMessage = "Kopieren fehlgeschlagen. Bitte erneut versuchen.";
        }

        return Task.CompletedTask;
    }

    private async Task ClearCopyMessageAsync(int version)
    {
        await Task.Delay(TimeSpan.FromSeconds(4));
        if (version == _copyMessageVersion)
            CopyMessage = null;
    }

    public string CreateCargoText()
    {
        return _cargoTextService.CreateCargoText(
            CargoItems,
            TotalPoints,
            IsWithinLimit);
    }

}
