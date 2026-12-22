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

    // Límite del API por petición.
    private const int MaxPageSize = 200;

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

    /// <param name="previous">Elementos que van antes en la lista.</param>
    protected abstract TItem ToItem(TModel model, IReadOnlyList<TItem> previous);

    /// <summary>Carga la primera vez; al volver actualiza sin perder la posición.</summary>
    public override Task OnAppearingAsync() => ReloadAsync();

    /// <summary>Trabajo previo a pedir la primera página.</summary>
    protected virtual Task BeforeRefreshAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>Se añadieron o reemplazaron elementos.</summary>
    protected virtual void OnItemsChanged()
    {
    }

    /// <summary>Vuelve a cargar desde la primera página. Una carga anterior en curso se descarta.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    public Task RefreshAsync() => LoadAsync(keepPosition: false);

    /// <summary>Actualiza lo ya cargado sin mover la lista.</summary>
    protected Task ReloadAsync() => LoadAsync(keepPosition: Items.Count > 0);

    private async Task LoadAsync(bool keepPosition)
    {
        await _loading.CancelAsync();
        var loading = _loading = new CancellationTokenSource();

        IsBusy = Items.Count == 0 && !IsRefreshing;
        try
        {
            await BeforeRefreshAsync(loading.Token);
            var pages = keepPosition ? Math.Clamp((Items.Count + PageSize - 1) / PageSize, 1, MaxPageSize / PageSize) : 1;
            var page = await LoadPageAsync(1, pages * PageSize, loading.Token);
            if (page is null)
            {
                return;
            }

            if (keepPosition)
            {
                Replace(page);
            }
            else
            {
                Items.Clear();
                Append(page);
            }

            OnLoaded(pages, hasMore: page.Count == pages * PageSize);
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
            if (await LoadPageAsync(number, PageSize, loading.Token) is { } page)
            {
                Append(page);
                OnLoaded(number, hasMore: page.Count == PageSize);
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

    private async Task<List<TModel>?> LoadPageAsync(int number, int size, CancellationToken cancellationToken)
    {
        var url = $"{Url}{(Url.Contains('?') ? '&' : '?')}page={number}&recordsNumber={size}";
        if (!string.IsNullOrWhiteSpace(Filter))
        {
            url += $"&filter={Uri.EscapeDataString(Filter.Trim())}";
        }

        var result = await Api.GetAsync<List<TModel>>(url, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        ErrorMessage = result.Error?.Message;
        return result.Value;
    }

    private void Append(List<TModel> page)
    {
        foreach (var model in page)
        {
            Items.Add(ToItem(model, Items));
        }
    }

    // Elemento a elemento: vaciar la lista la llevaría al principio.
    private void Replace(List<TModel> page)
    {
        var items = new List<TItem>(page.Count);
        foreach (var model in page)
        {
            items.Add(ToItem(model, items));
        }

        for (var i = 0; i < items.Count; i++)
        {
            if (i < Items.Count)
            {
                Items[i] = items[i];
            }
            else
            {
                Items.Add(items[i]);
            }
        }

        while (Items.Count > items.Count)
        {
            Items.RemoveAt(Items.Count - 1);
        }
    }

    private void OnLoaded(int lastPage, bool hasMore)
    {
        _nextPage = lastPage + 1;
        _hasMore = hasMore;
        EmptyText = Localizer.Get(string.IsNullOrWhiteSpace(Filter) ? EmptyKey : "NoResults");
        IsEmpty = Items.Count == 0;
        OnItemsChanged();
    }
}
