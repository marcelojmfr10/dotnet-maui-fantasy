using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Resources;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Groups;

/// <summary>Crea un grupo o, si recibe un Id, lo edita. El torneo no se puede cambiar después.</summary>
public sealed partial class GroupFormViewModel(IApiClient api, ApiSettings settings, INavigationService navigation,
    IDialogService dialogs, IShareService share, IPhotoPicker photoPicker) : ViewModelBase
{
    private const int NameMax = 100;

    // El API exige estos campos al crear, pero asigna él los valores.
    private const string AssignedByApi = "123456";

    private Group? _original;
    private bool _isLoaded;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNew), nameof(Title))]
    private int? _groupId;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _remarks = string.Empty;

    [ObservableProperty]
    private bool _isActive = true;

    [ObservableProperty]
    private Tournament? _tournament;

    [ObservableProperty]
    private IReadOnlyList<Tournament> _tournaments = [];

    /// <summary>Imagen que ya tiene el grupo.</summary>
    [ObservableProperty]
    private string? _imageUrl;

    /// <summary>Imagen nueva, aún sin enviar.</summary>
    [ObservableProperty]
    private byte[]? _newImage;

    /// <summary>Falló la carga inicial: no se puede guardar, solo reintentar.</summary>
    [ObservableProperty]
    private bool _loadFailed;

    public bool IsNew => GroupId is null;

    public string Title => Localizer.Get(IsNew ? "NewGroup" : "EditGroup");

    public override void Receive(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue(Routes.GroupId, out var id))
        {
            GroupId = (int)id;
        }
    }

    // Una sola vez: al volver del selector de fotos no se debe perder lo escrito.
    public override Task OnAppearingAsync() => _isLoaded ? Task.CompletedTask : LoadAsync();

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        LoadFailed = false;
        var error = IsNew ? await LoadTournamentsAsync() : await LoadGroupAsync();
        ErrorMessage = error?.Message;
        LoadFailed = error is not null;
        _isLoaded = error is null;
    });

    [RelayCommand]
    private async Task PickImageAsync()
    {
        try
        {
            NewImage = await photoPicker.PickAsync() ?? NewImage;
        }
        catch (InvalidPhotoException)
        {
            ErrorMessage = Localizer.Get("ImageLoadError");
        }
    }

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        ErrorMessage = InputRules.Required(Name, "Name") ??
            InputRules.MaxLength(Name, NameMax, "Name") ??
            (IsNew ? InputRules.Required(Tournament?.Name, "Tournament") : null);
        if (HasError)
        {
            return;
        }

        var body = new
        {
            Id = GroupId ?? 0,
            Name = Name.Trim(),
            AdminId = _original?.AdminId ?? AssignedByApi,
            Code = _original?.Code ?? AssignedByApi,
            TournamentId = _original?.TournamentId ?? Tournament!.Id,
            Image = NewImage is null ? null : Convert.ToBase64String(NewImage),
            IsActive,
            Remarks = string.IsNullOrWhiteSpace(Remarks) ? null : Remarks.Trim()
        };

        if (IsNew)
        {
            await CreateAsync(body);
            return;
        }

        var result = await api.PutAsync("api/groups/full", body);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        await navigation.GoBackAsync();
    });

    private async Task CreateAsync(object body)
    {
        var result = await api.PostAsync<Group>("api/groups/full", body);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        var group = result.Value;
        await navigation.GoBackAsync();
        if (await dialogs.ConfirmAsync(Localizer.Get("NewGroup"),
            Localizer.Format("GroupReady", group.Name, group.Code), Localizer.Get("ShareInvitation")))
        {
            await share.ShareTextAsync(Localizer.Get("ShareInvitation"), GroupInvitation.Text(group, settings));
        }
    }

    private async Task<ApiError?> LoadTournamentsAsync()
    {
        var result = await api.GetAsync<List<Tournament>>("api/tournaments/combo");
        Tournaments = result.Value ?? [];
        return result.Error;
    }

    private async Task<ApiError?> LoadGroupAsync()
    {
        var result = await api.GetAsync<Group>($"api/groups/{GroupId}");
        if (result.IsSuccess)
        {
            _original = result.Value;
            Name = _original.Name;
            Remarks = _original.Remarks ?? string.Empty;
            IsActive = _original.IsActive;
            ImageUrl = _original.Image;
        }

        return result.Error;
    }
}
