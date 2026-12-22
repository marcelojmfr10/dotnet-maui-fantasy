using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Resources;

namespace Fantasy.Mobile.Core.ViewModels;

/// <summary>Lista con búsqueda y carga por páginas sobre un endpoint <c>paginated</c> del API.</summary>
/// <typeparam name="TModel">Lo que devuelve el API.</typeparam>
/// <typeparam name="TItem">Lo que se muestra.</typeparam>
public abstract partial class PagedListViewModel<TModel, TItem>(IApiClient api) : ViewModelBase
{
    public const int PageSize = 20;

    private CancellationTokenSource _loading = new();
    private int _nextPage = 1;
    private bool _hasMore;
    private bool _isLoadingMore;

    [ObservableProperty]
    private string _filter = string.Empty;

    /// <summary>Lo controla el gesto de deslizar para actualizar.</summary>
    [ObservableProperty]
    private bool _isRefreshing;

    [ObservableProperty]
    private bool _isEmpty;

    /// <summary>Texto de lista vacía: distinto si es por la búsqueda.</summary>
    [ObservableProperty]
    private string _emptyText = string.Empty;

    public ObservableCollection<TItem> Items { get; } = [];

    protected IApiClient Api { get; } = api;

    /// <summary>Ruta y parámetros fijos, sin paginación: <c>api/x/paginated?id=1</c>.</summary>
    protected abstract string Url { get; }

    protected virtual string EmptyKey => "NoRecords";

    protected abstract TItem ToItem(TModel model);

    /// <summary>Trabajo previo a pedir la primera página.</summary>
    protected virtual Task BeforeRefreshAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Se añadieron o reemplazaron elementos.</summary>
    protected virtual void OnItemsChanged()
    {
    }

    /// <summary>Vuelve a cargar desde la primera página. Una carga anterior en curso se descarta.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    public async Task RefreshAsync()
    {
        await _loading.CancelAsync();
        var loading = _loading = new CancellationTokenSource();

        IsBusy = Items.Count == 0 && !IsRefreshing;
        try
        {
            await BeforeRefreshAsync(loading.Token);
            var page = await LoadPageAsync(1, loading.Token);
            if (page is null)
            {
                return;
            }

            Items.Clear();
            Append(page, 1);
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (loading == _loading)
            {
                IsBusy = false;
                IsRefreshing = false;
            }
        }
    }

    [RelayCommand]
    private async Task LoadMoreAsync()
    {
        if (!_hasMore || _isLoadingMore || IsBusy || IsRefreshing)
        {
            return;
        }

        var loading = _loading;
        var number = _nextPage;
        _isLoadingMore = true;
        try
        {
            if (await LoadPageAsync(number, loading.Token) is { } page)
            {
                Append(page, number);
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            _isLoadingMore = false;
        }
    }

    // Al vaciar el buscador se restaura la lista sin tener que pulsar buscar.
    partial void OnFilterChanged(string? oldValue, string newValue)
    {
        if (string.IsNullOrEmpty(newValue) && !string.IsNullOrEmpty(oldValue))
        {
            _ = RefreshAsync();
        }
    }

    private async Task<List<TModel>?> LoadPageAsync(int number, CancellationToken cancellationToken)
    {
        var url = $"{Url}{(Url.Contains('?') ? '&' : '?')}page={number}&recordsNumber={PageSize}";
        if (!string.IsNullOrWhiteSpace(Filter))
        {
            url += $"&filter={Uri.EscapeDataString(Filter.Trim())}";
        }

        var result = await Api.GetAsync<List<TModel>>(url, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        ErrorMessage = result.Error?.Message;
        return result.Value;
    }

    private void Append(List<TModel> page, int number)
    {
        foreach (var model in page)
        {
            Items.Add(ToItem(model));
        }

        _nextPage = number + 1;
        _hasMore = page.Count == PageSize;
        EmptyText = Localizer.Get(string.IsNullOrWhiteSpace(Filter) ? EmptyKey : "NoResults");
        IsEmpty = Items.Count == 0;
        OnItemsChanged();
    }
}
