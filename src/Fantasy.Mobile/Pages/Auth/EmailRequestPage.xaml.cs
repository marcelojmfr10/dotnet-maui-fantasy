using Fantasy.Mobile.Core.ViewModels.Auth;

namespace Fantasy.Mobile.Pages.Auth;

public partial class EmailRequestPage : ContentPage, IQueryAttributable
{
    private readonly EmailRequestViewModel _viewModel;

    public EmailRequestPage(EmailRequestViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(nameof(EmailRequestViewModel.Email), out var email))
        {
            _viewModel.Email = (string)email;
        }
    }
}

public sealed class RecoverPasswordPage(RecoverPasswordViewModel viewModel) : EmailRequestPage(viewModel);

public sealed class ResendConfirmationPage(ResendConfirmationViewModel viewModel) : EmailRequestPage(viewModel);
