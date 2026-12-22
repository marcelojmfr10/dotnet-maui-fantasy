using Fantasy.Mobile.Core.ViewModels;

namespace Fantasy.Mobile.Pages;

/// <summary>Página base: pasa al ViewModel los parámetros de navegación y el aviso de que se muestra.</summary>
public abstract class AppPage : ContentPage, IQueryAttributable
{
    protected AppPage(ViewModelBase viewModel) => BindingContext = viewModel;

    private ViewModelBase ViewModel => (ViewModelBase)BindingContext;

    public void ApplyQueryAttributes(IDictionary<string, object> query) => ViewModel.Receive(query);

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ViewModel.OnAppearingAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        ViewModel.OnDisappearing();
    }
}
