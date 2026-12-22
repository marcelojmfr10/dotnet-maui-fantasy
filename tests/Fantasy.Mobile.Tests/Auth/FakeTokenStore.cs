using Fantasy.Mobile.Core.Auth;

namespace Fantasy.Mobile.Tests.Auth;

public sealed class FakeTokenStore : ITokenStore
{
    public string? Token { get; set; }

    public Task<string?> GetAsync() => Task.FromResult(Token);

    public Task SaveAsync(string token)
    {
        Token = token;
        return Task.CompletedTask;
    }

    public void Remove() => Token = null;
}
