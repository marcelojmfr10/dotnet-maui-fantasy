using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Auth;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Resources;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Auth;

/// <summary>Edita los datos propios. El correo no se puede cambiar.</summary>
public sealed partial class EditProfileViewModel(IApiClient api, Session session, INavigationService navigation,
    IPhotoPicker photoPicker) : ViewModelBase
{
    private const int NameMax = 50;

    private bool _isLoaded;

    [ObservableProperty]
    private string _firstName = string.Empty;

    [ObservableProperty]
    private string _lastName = string.Empty;

    [ObservableProperty]
    private string _phoneNumber = string.Empty;

    [ObservableProperty]
    private Country? _country;

    [ObservableProperty]
    private IReadOnlyList<Country> _countries = [];

    /// <summary>Foto que ya tiene la cuenta.</summary>
    [ObservableProperty]
    private string? _photoUrl;

    /// <summary>Foto nueva, aún sin enviar.</summary>
    [ObservableProperty]
    private byte[]? _newPhoto;

    /// <summary>Falló la carga inicial: no se puede guardar, solo reintentar.</summary>
    [ObservableProperty]
    private bool _loadFailed;

    // Una sola vez: al volver del selector de fotos no se debe perder lo escrito.
    public override Task OnAppearingAsync() => _isLoaded ? Task.CompletedTask : LoadAsync();

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        LoadFailed = false;
        var loadingUser = api.GetAsync<User>("api/accounts");
        var countries = await api.GetAsync<List<Country>>("api/countries/combo");
        var user = await loadingUser;
        if (!user.IsSuccess || !countries.IsSuccess)
        {
            ErrorMessage = (user.Error ?? countries.Error)!.Message;
            LoadFailed = true;
            return;
        }

        FirstName = user.Value.FirstName;
        LastName = user.Value.LastName;
        PhoneNumber = user.Value.PhoneNumber ?? string.Empty;
        PhotoUrl = user.Value.Photo;
        Countries = countries.Value;
        Country = Countries.FirstOrDefault(x => x.Id == user.Value.CountryId);
        _isLoaded = true;
    });

    [RelayCommand]
    private async Task PickPhotoAsync()
    {
        try
        {
            NewPhoto = await photoPicker.PickAsync() ?? NewPhoto;
        }
        catch (InvalidPhotoException)
        {
            ErrorMessage = Localizer.Get("ImageLoadError");
        }
    }

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        if (!_isLoaded)
        {
            return;
        }

        ErrorMessage = InputRules.Required(FirstName, "FirstName") ??
            InputRules.MaxLength(FirstName, NameMax, "FirstName") ??
            InputRules.Required(LastName, "LastName") ??
            InputRules.MaxLength(LastName, NameMax, "LastName") ??
            InputRules.Required(Country?.Name, "Country");
        if (HasError)
        {
            return;
        }

        var result = await api.PutAsync<TokenResponse>("api/accounts", new
        {
            FirstName = FirstName.Trim(),
            LastName = LastName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(PhoneNumber) ? null : PhoneNumber.Trim(),
            // Sin foto nueva, el API conserva la actual. La URL no se debe devolver: espera base64.
            Photo = NewPhoto is null ? null : Convert.ToBase64String(NewPhoto),
            CountryId = Country!.Id,
            Country = new { Country.Id, Country.Name }
        });
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        // El nombre y la foto van en el token: el API devuelve uno nuevo.
        await session.SignInAsync(result.Value.Token);
        await navigation.GoBackAsync();
    });
}
