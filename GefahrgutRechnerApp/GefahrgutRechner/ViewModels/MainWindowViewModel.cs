using GefahrgutRechner.Commands;
using GefahrgutRechner.Models;
using GefahrgutRechner.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace GefahrgutRechner.ViewModels;

public class MainWindowViewModel : INotifyPropertyChanged
{
    private readonly DangerousGoodsService _dangerousGoodsService;
    private string _searchText = string.Empty;
    private int _packageCount = 1;
    private decimal _quantityPerPackage;
    private DangerousGood? _selectedDangerousGood;

    public ObservableCollection<DangerousGood> SearchResults { get; } = [];
    public ObservableCollection<CargoItem> CargoItems { get; } = [];

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (_searchText == value)
                return;

            _searchText = value;
            OnPropertyChanged();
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
            OnPropertyChanged();
        }
    }

    public ICommand SearchCommand { get; }

    public MainWindowViewModel(
        DangerousGoodsService dangerousGoodsService)
    {
        _dangerousGoodsService = dangerousGoodsService;

        SearchCommand = new AsyncRelayCommand(SearchAsync);

        AddCargoItemCommand =
    new AsyncRelayCommand(AddCargoItemAsync);
    }

    private async Task SearchAsync()
    {
        SearchResults.Clear();

        if (string.IsNullOrWhiteSpace(SearchText))
            return;

        List<DangerousGood> results;

        if (IsUnNumber(SearchText))
        {
            results = await _dangerousGoodsService
                .SearchByUnNumberAsync(SearchText);
        }
        else
        {
            results = await _dangerousGoodsService
                .SearchByNameAsync(SearchText);
        }

        foreach (var result in results)
        {
            SearchResults.Add(result);
        }
    }

    private static bool IsUnNumber(string value)
    {
        var normalized = value
            .Trim()
            .Replace("UN", "", StringComparison.OrdinalIgnoreCase)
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

    public int PackageCount
    {
        get => _packageCount;
        set
        {
            if (_packageCount == value)
                return;

            _packageCount = value;
            OnPropertyChanged();
        }
    }

    public decimal QuantityPerPackage
    {
        get => _quantityPerPackage;
        set
        {
            if (_quantityPerPackage == value)
                return;

            _quantityPerPackage = value;
            OnPropertyChanged();
        }
    }

    public decimal TotalPoints =>
    CargoItems.Sum(x => x.Points);

    public ICommand AddCargoItemCommand { get; }

    private Task AddCargoItemAsync()
    {
        if (SelectedDangerousGood is null)
            return Task.CompletedTask;

        if (PackageCount <= 0)
            return Task.CompletedTask;

        if (QuantityPerPackage <= 0)
            return Task.CompletedTask;

        var item = new CargoItem
        {
            DangerousGood = SelectedDangerousGood,
            PackageCount = PackageCount,
            QuantityPerPackage = QuantityPerPackage
        };

        CargoItems.Add(item);
        OnPropertyChanged(nameof(CategorySummaries));
        OnPropertyChanged(nameof(TotalPoints));

        PackageCount = 1;
        QuantityPerPackage = 0;

        return Task.CompletedTask;
    }

    public decimal Category1Points =>
    CargoItems
        .Where(x => x.DangerousGood.TransportCategory == 1)
        .Sum(x => x.Points);

    public decimal Category2Points =>
        CargoItems
            .Where(x => x.DangerousGood.TransportCategory == 2)
            .Sum(x => x.Points);

    public decimal Category3Points =>
        CargoItems
            .Where(x => x.DangerousGood.TransportCategory == 3)
            .Sum(x => x.Points);

    public decimal Category4Points =>
        CargoItems
            .Where(x => x.DangerousGood.TransportCategory == 4)
            .Sum(x => x.Points);

    public IEnumerable<CategorySummary> CategorySummaries =>
    CargoItems
        .GroupBy(x => x.DangerousGood.TransportCategory)
        .Where(g => g.Key.HasValue)
        .OrderBy(g => g.Key)
        .Select(g => new CategorySummary
        {
            TransportCategory = g.Key!.Value,
            Points = g.Sum(x => x.Points)
        });

}