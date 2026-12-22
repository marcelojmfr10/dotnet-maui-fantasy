using System.Net;
using System.Text;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Realtime;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Tests.ViewModels;

public sealed class FakeNavigation : INavigationService
{
    public List<string> Visited { get; } = [];

    public IDictionary<string, object>? LastParameters { get; private set; }

    public int Backs { get; private set; }

    public Task GoToAsync(string route, IDictionary<string, object>? parameters = null)
    {
        Visited.Add(route);
        LastParameters = parameters;
        return Task.CompletedTask;
    }

    public Task GoBackAsync()
    {
        Backs++;
        return Task.CompletedTask;
    }
}

public sealed class FakeRealtime : IRealtimeService
{
    private readonly List<Listening> _listening = [];

    public IEnumerable<int?> Groups => _listening.Select(x => x.GroupId);

    public void Start()
    {
    }

    public void Stop()
    {
    }

    public IDisposable Listen(int? groupId, Action<RealtimeMessage> onMessage)
    {
        var listening = new Listening(_listening, groupId, onMessage);
        _listening.Add(listening);
        return listening;
    }

    public void Raise(RealtimeKind kind, int id = 0) => _listening.ToList().ForEach(x => x.OnMessage(new(kind, id)));

    private sealed record Listening(List<Listening> All, int? GroupId, Action<RealtimeMessage> OnMessage) : IDisposable
    {
        public void Dispose() => All.Remove(this);
    }
}

public sealed class FakeShare : IShareService
{
    public List<string> Shared { get; } = [];

    public Task ShareTextAsync(string title, string text)
    {
        Shared.Add(text);
        return Task.CompletedTask;
    }
}

public sealed class FakePhotoPicker : IPhotoPicker
{
    public Func<byte[]?> Pick { get; set; } = () => null;

    public Task<byte[]?> PickAsync() => Task.FromResult(Pick());
}

public sealed class FakeDialogs : IDialogService
{
    public bool Answer { get; set; }

    public string? LastQuestion { get; private set; }

    public List<string> Alerts { get; } = [];

    public Task AlertAsync(string title, string message)
    {
        Alerts.Add(message);
        return Task.CompletedTask;
    }

    public Task<bool> ConfirmAsync(string title, string message, string accept)
    {
        LastQuestion = message;
        return Task.FromResult(Answer);
    }
}

/// <summary>API con una respuesta por "MÉTODO ruta". Lo no configurado responde 404.</summary>
public sealed class FakeApi
{
    private readonly Dictionary<string, (HttpStatusCode Status, string Body)> _responses = [];

    public FakeApi()
    {
        Handler = new FakeHttpHandler(request =>
        {
            var key = $"{request.Method} {request.RequestUri!.PathAndQuery.TrimStart('/')}";
            var (status, body) = _responses.GetValueOrDefault(key, (HttpStatusCode.NotFound, ""));
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        });
        Client = new ApiClient(new HttpClient(Handler) { BaseAddress = new Uri("http://test/") });
    }

    public FakeHttpHandler Handler { get; }

    public IApiClient Client { get; }

    public FakeApi On(string request, string body = "", HttpStatusCode status = HttpStatusCode.OK)
    {
        _responses[request] = (status, body);
        return this;
    }
}
