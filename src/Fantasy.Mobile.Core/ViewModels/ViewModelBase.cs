using CommunityToolkit.Mvvm.ComponentModel;

namespace Fantasy.Mobile.Core.ViewModels;

public abstract partial class ViewModelBase : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    private IDisposable? _listening;

    /// <summary>Lo llama la página al mostrarse: activa el tiempo real y avisa al ViewModel.</summary>
    public Task AppearAsync()
    {
        _listening?.Dispose();
        _listening = Listen();
        return OnAppearingAsync();
    }

    /// <summary>Lo llama la página al ocultarse.</summary>
    public void Disappear()
    {
        _listening?.Dispose();
        _listening = null;
        OnDisappearing();
    }

    /// <summary>Suscripción a tiempo real mientras la página se ve. Lo perdido al estar oculta se recupera al volver a mostrarse.</summary>
    protected virtual IDisposable? Listen() => null;

    /// <summary>La página recibió parámetros de navegación.</summary>
    public virtual void Receive(IDictionary<string, object> parameters)
    {
    }

    /// <summary>La página se muestra; también al volver de otra o de otra app.</summary>
    public virtual Task OnAppearingAsync() => Task.CompletedTask;

    /// <summary>La página deja de verse: detener temporizadores.</summary>
    public virtual void OnDisappearing()
    {
    }

    public bool IsNotBusy => !IsBusy;

    public bool HasError => ErrorMessage is not null;

    /// <summary>Limpia el error y marca la pantalla como ocupada mientras dura la acción.</summary>
    protected async Task RunAsync(Func<Task> action)
    {
        if (IsBusy)
        {
            return;
        }

        ErrorMessage = null;
        IsBusy = true;
        try
        {
            await action();
        }
        finally
        {
            IsBusy = false;
        }
    }
}
