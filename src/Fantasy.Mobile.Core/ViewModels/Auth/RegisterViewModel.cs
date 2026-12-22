using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Resources;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Auth;

public sealed partial class RegisterViewModel(IApiClient api, INavigationService navigation, IDialogService dialogs) : ViewModelBase
{
    private const int NameMax = 50;

    [ObservableProperty]
    private string _firstName = string.Empty;

    [ObservableProperty]
    private string _lastName = string.Empty;

    [ObservableProperty]
    private string _phoneNumber = string.Empty;

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _passwordConfirm = string.Empty;

    [ObservableProperty]
    private Country? _country;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRetryCountries))]
    private IReadOnlyList<Country> _countries = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRetryCountries))]
    private bool _countriesFailed;

    public bool CanRetryCountries => CountriesFailed && Countries.Count == 0;

    public override Task OnAppearingAsync() => LoadCountriesAsync();

    [RelayCommand]
    private Task LoadCountriesAsync() => Countries.Count > 0 ? Task.CompletedTask : RunAsync(async () =>
    {
        CountriesFailed = false;
        var result = await api.GetAsync<List<Country>>("api/countries/combo");
        if (!result.IsSuccess)
        {
            CountriesFailed = true;
            ErrorMessage = result.Error.Message;
            return;
        }

        Countries = result.Value;
    });

    [RelayCommand]
    private Task RegisterAsync() => RunAsync(async () =>
    {
        ErrorMessage = Validate();
        if (HasError)
        {
            return;
        }

        var email = Email.Trim();
        var result = await api.PostAsync("api/accounts/CreateUser", new
        {
            FirstName = FirstName.Trim(),
            LastName = LastName.Trim(),
            PhoneNumber = PhoneNumber.Trim(),
            Email = email,
            UserName = email,
            CountryId = Country!.Id,
            Country = new { Country.Id, Country.Name },
            UserType = UserType.User,
            Password,
            PasswordConfirm,
            Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
        });
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        await dialogs.AlertAsync(Localizer.Get("UserRegister"), Localizer.Get("SendEmailConfirmationMessage"));
        await navigation.GoBackAsync();
    });

    private string? Validate() =>
        InputRules.Required(FirstName, "FirstName") ??
        InputRules.MaxLength(FirstName, NameMax, "FirstName") ??
        InputRules.Required(LastName, "LastName") ??
        InputRules.MaxLength(LastName, NameMax, "LastName") ??
        InputRules.Required(Country?.Name, "Country") ??
        InputRules.Required(PhoneNumber, "PhoneNumber") ??
        InputRules.Email(Email) ??
        InputRules.NewPassword(Password, PasswordConfirm);
}
