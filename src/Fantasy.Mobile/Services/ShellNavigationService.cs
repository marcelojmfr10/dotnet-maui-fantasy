using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Services;

public sealed class ShellNavigationService : INavigationService
{
    public Task GoToAsync(string route, IDictionary<string, object>? parameters = null) => parameters is null
        ? Shell.Current.GoToAsync(route)
        : Shell.Current.GoToAsync(route, new ShellNavigationQueryParameters(parameters));

    public Task GoBackAsync() => Shell.Current.GoToAsync("..");
}
