using System.Collections.Specialized;
using System.Net;
using System.Text.Json;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.ViewModels;

namespace Fantasy.Mobile.Tests.ViewModels;

[TestClass]
public class PagedListViewModelTests
{
    private const string FirstPage = "GET api/x/paginated?id=1&page=1&recordsNumber=20";
    private const string SecondPage = "GET api/x/paginated?id=1&page=2&recordsNumber=20";

    private readonly FakeApi _api = new();

    [TestMethod]
    public async Task LoadsPages_UntilShortPage()
    {
        _api.On(FirstPage, Page(1, 20)).On(SecondPage, Page(21, 5));
        var list = new NumbersViewModel(_api.Client);

        await list.RefreshAsync();
        Assert.AreEqual(20, list.Items.Count);

        await list.LoadMoreCommand.ExecuteAsync(null);
        await list.LoadMoreCommand.ExecuteAsync(null);

        CollectionAssert.AreEqual(Enumerable.Range(1, 25).ToList(), list.Items);
        Assert.AreEqual(2, _api.Handler.Requests.Count);
    }

    [TestMethod]
    public async Task Reappearing_ReloadsEverythingLoaded_WithoutClearing()
    {
        _api.On(FirstPage, Page(1, 20)).On(SecondPage, Page(21, 5));
        var list = new NumbersViewModel(_api.Client);
        await list.RefreshAsync();
        await list.LoadMoreCommand.ExecuteAsync(null);
        var wasCleared = false;
        list.Items.CollectionChanged += (_, e) => wasCleared |= e.Action == NotifyCollectionChangedAction.Reset;
        _api.On("GET api/x/paginated?id=1&page=1&recordsNumber=40", Page(1, 23));

        await list.OnAppearingAsync();

        Assert.AreEqual(23, list.Items.Count);
        Assert.IsFalse(wasCleared);
    }

    [TestMethod]
    public async Task Refresh_ReplacesItems()
    {
        _api.On(FirstPage, Page(1, 3));
        var list = new NumbersViewModel(_api.Client);
        await list.RefreshAsync();

        _api.On(FirstPage, "[]");
        await list.RefreshAsync();

        Assert.AreEqual(0, list.Items.Count);
        Assert.IsTrue(list.IsEmpty);
    }

    [TestMethod]
    public async Task FailedRefresh_KeepsItems_AndShowsError()
    {
        _api.On(FirstPage, Page(1, 3));
        var list = new NumbersViewModel(_api.Client);
        await list.RefreshAsync();

        _api.On(FirstPage, status: HttpStatusCode.InternalServerError);
        list.IsRefreshing = true;
        await list.RefreshAsync();

        Assert.AreEqual(3, list.Items.Count);
        Assert.IsTrue(list.HasError);
        Assert.IsFalse(list.IsEmpty);
        Assert.IsFalse(list.IsRefreshing);
        Assert.IsFalse(list.IsBusy);
    }

    [TestMethod]
    public async Task FailedNextPage_CanBeRetried()
    {
        _api.On(FirstPage, Page(1, 20)).On(SecondPage, status: HttpStatusCode.InternalServerError);
        var list = new NumbersViewModel(_api.Client);
        await list.RefreshAsync();
        await list.LoadMoreCommand.ExecuteAsync(null);
        Assert.IsTrue(list.HasError);

        _api.On(SecondPage, Page(21, 1));
        await list.LoadMoreCommand.ExecuteAsync(null);

        Assert.AreEqual(21, list.Items.Count);
        Assert.IsFalse(list.HasError);
    }

    [TestMethod]
    public async Task Filter_IsEscaped_AndClearingItReloads()
    {
        _api.On(FirstPage, Page(1, 3)).On(FirstPage + "&filter=a%26b", Page(9, 1));
        var list = new NumbersViewModel(_api.Client) { Filter = " a&b " };
        await list.RefreshAsync();
        CollectionAssert.AreEqual(new[] { 9 }, list.Items);

        list.Filter = string.Empty;

        Assert.AreEqual(3, list.Items.Count);
    }

    [TestMethod]
    public async Task EmptySearch_IsNotConfusedWithEmptyList()
    {
        _api.On(FirstPage, "[]").On(FirstPage + "&filter=z", "[]");
        var list = new NumbersViewModel(_api.Client);
        await list.RefreshAsync();
        var emptyList = list.EmptyText;

        list.Filter = "z";
        await list.RefreshAsync();

        Assert.AreNotEqual(emptyList, list.EmptyText);
    }

    [TestMethod]
    public async Task NewRefresh_DiscardsPreviousOne()
    {
        var first = new TaskCompletionSource<ApiResult<List<int>>>();
        var api = new SequenceApi(first.Task, Task.FromResult(ApiResult<List<int>>.Ok([2])));
        var list = new NumbersViewModel(api);

        var old = list.RefreshAsync();
        await list.RefreshAsync();
        first.SetResult(ApiResult<List<int>>.Ok([1]));
        await old;

        CollectionAssert.AreEqual(new[] { 2 }, list.Items);
        Assert.IsFalse(list.IsBusy);
    }

    private static string Page(int start, int count) => JsonSerializer.Serialize(Enumerable.Range(start, count));

    private sealed class NumbersViewModel(IApiClient api) : PagedListViewModel<int, int>(api)
    {
        protected override string Url => "api/x/paginated?id=1";

        protected override int ToItem(int model, IReadOnlyList<int> previous) => model;
    }

    private sealed class SequenceApi(params Task<ApiResult<List<int>>>[] responses) : IApiClient
    {
        private int _next;

        public async Task<ApiResult<T>> GetAsync<T>(string url, CancellationToken cancellationToken = default) =>
            (ApiResult<T>)(object)await responses[_next++];

        public Task<ApiResult> GetAsync(string url, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ApiResult> PostAsync(string url, object body, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ApiResult<T>> PostAsync<T>(string url, object body, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ApiResult> PutAsync(string url, object body, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ApiResult<T>> PutAsync<T>(string url, object body, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
