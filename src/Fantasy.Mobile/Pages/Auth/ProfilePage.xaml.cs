using Fantasy.Mobile.Core.ViewModels.Auth;

namespace Fantasy.Mobile.Pages.Auth;

public partial class ProfilePage : ContentPage
{
    public ProfilePage(ProfileViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
