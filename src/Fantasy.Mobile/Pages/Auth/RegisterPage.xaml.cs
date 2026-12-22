using Fantasy.Mobile.Core.ViewModels.Auth;

namespace Fantasy.Mobile.Pages.Auth;

public partial class RegisterPage : ContentPage
{
    private readonly RegisterViewModel _viewModel;

    public RegisterPage(RegisterViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadCountriesCommand.Execute(null);
    }
}
