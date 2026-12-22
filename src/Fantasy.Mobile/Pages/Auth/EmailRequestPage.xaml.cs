using Fantasy.Mobile.Core.ViewModels.Auth;

namespace Fantasy.Mobile.Pages.Auth;

public partial class EmailRequestPage : AppPage
{
    public EmailRequestPage(EmailRequestViewModel viewModel) : base(viewModel)
    {
        InitializeComponent();
    }
}

public sealed class RecoverPasswordPage(RecoverPasswordViewModel viewModel) : EmailRequestPage(viewModel);

public sealed class ResendConfirmationPage(ResendConfirmationViewModel viewModel) : EmailRequestPage(viewModel);
