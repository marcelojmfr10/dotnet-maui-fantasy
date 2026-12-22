namespace Fantasy.Mobile.Core.Services;

public interface IShareService
{
    Task ShareTextAsync(string title, string text);
}
