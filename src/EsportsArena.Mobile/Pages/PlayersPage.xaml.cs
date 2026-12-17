using EsportsArena.Mobile.Services;
using EsportsArena.Shared;

namespace EsportsArena.Mobile.Pages;

public partial class PlayersPage : ContentPage
{
    private readonly ArenaApiClient _api;
    private readonly SessionService _session;
    private List<PlayerDto> _all = new();
    private PlayerDto? _editing;

    public PlayersPage(ArenaApiClient api, SessionService session)
    {
        InitializeComponent();
        _api = api;
        _session = session;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        AddBtn.IsVisible = _session.IsOrganizer;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            _all = await _api.GetPlayersAsync();
            ApplyFilter();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Connection Error", ex.Message, "OK");
        }
    }

    private void ApplyFilter()
    {
        var q = PlayerSearch.Text?.Trim() ?? string.Empty;
        PlayersList.ItemsSource = string.IsNullOrEmpty(q)
            ? _all
            : _all.Where(p => p.InGameName.Contains(q, StringComparison.OrdinalIgnoreCase)
                           || p.FullName.Contains(q, StringComparison.OrdinalIgnoreCase)
                           || p.PrimaryGame.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    private void OnSearchChanged(object? sender, TextChangedEventArgs e) => ApplyFilter();

    private void OnNewClicked(object? sender, EventArgs e)
    {
        _editing = null;
        EditorTitle.Text = "Register New Player";
        IgnEntry.Text = "";
        FullNameEntry.Text = "";
        EmailEntry.Text = "";
        GameEntry.Text = "Valorant";
        RankEntry.Text = "Diamond 1";
        RoleEntry.Text = "Flex";
        EditorCard.IsVisible = true;
    }

    private async void OnEditItemClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not PlayerDto p) return;
        if (!_session.IsOrganizer && _session.CurrentUser?.PlayerId != p.Id)
        {
            await DisplayAlertAsync("Role Restriction", "Players & Captains can only edit their own profile.", "OK");
            return;
        }
        _editing = p;
        EditorTitle.Text = $"Edit {p.InGameName}";
        IgnEntry.Text = p.InGameName;
        FullNameEntry.Text = p.FullName;
        EmailEntry.Text = p.Email;
        GameEntry.Text = p.PrimaryGame;
        RankEntry.Text = p.RankTier;
        RoleEntry.Text = p.InGameRole;
        EditorCard.IsVisible = true;
    }

    private void OnCancelClicked(object? sender, EventArgs e) => EditorCard.IsVisible = false;

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        var dto = _editing ?? new PlayerDto();
        dto.InGameName = IgnEntry.Text?.Trim() ?? "";
        dto.FullName = FullNameEntry.Text?.Trim() ?? "";
        dto.Email = EmailEntry.Text?.Trim() ?? "";
        dto.PrimaryGame = string.IsNullOrWhiteSpace(GameEntry.Text) ? "Valorant" : GameEntry.Text.Trim();
        dto.RankTier = string.IsNullOrWhiteSpace(RankEntry.Text) ? "Unranked" : RankEntry.Text.Trim();
        dto.InGameRole = string.IsNullOrWhiteSpace(RoleEntry.Text) ? "Flex" : RoleEntry.Text.Trim();

        if (string.IsNullOrWhiteSpace(dto.InGameName) || string.IsNullOrWhiteSpace(dto.FullName) || string.IsNullOrWhiteSpace(dto.Email))
        {
            await DisplayAlertAsync("Validation", "IGN, Full Name, and Email are required.", "OK");
            return;
        }

        var (ok, err) = _editing == null
            ? await _api.CreatePlayerAsync(dto)
            : await _api.UpdatePlayerAsync(dto);

        if (!ok)
        {
            await DisplayAlertAsync("Error", err ?? "Failed to save player.", "OK");
            return;
        }

        EditorCard.IsVisible = false;
        await LoadAsync();
    }

    private async void OnDeleteItemClicked(object? sender, EventArgs e)
    {
        if (!_session.IsOrganizer)
        {
            await DisplayAlertAsync("Role Restriction", "Only Organizers can delete player records.", "OK");
            return;
        }
        if ((sender as Button)?.CommandParameter is not PlayerDto p) return;
        if (!await DisplayAlertAsync("Confirm Delete", $"Delete player {p.InGameName}?", "Delete", "Cancel")) return;

        var (ok, err) = await _api.DeletePlayerAsync(p.Id);
        if (!ok)
        {
            await DisplayAlertAsync("Error", err ?? "Delete failed.", "OK");
            return;
        }
        await LoadAsync();
    }
}
