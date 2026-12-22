using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Services;

public sealed class ShareService(IShare share) : IShareService
{
    public Task ShareTextAsync(string title, string text) =>
        share.RequestAsync(new ShareTextRequest { Title = title, Text = text });
}
