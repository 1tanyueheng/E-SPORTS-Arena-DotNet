using EsportsArena.Mobile.Services;
using EsportsArena.Shared;

namespace EsportsArena.Mobile.Pages;

public partial class TournamentsPage : ContentPage
{
    private readonly ArenaApiClient _api;
    private readonly SessionService _session;
    private TournamentDto? _editing;

    public TournamentsPage(ArenaApiClient api, SessionService session)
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
            TournamentsList.ItemsSource = await _api.GetTournamentsAsync();
            StandingsList.ItemsSource = await _api.GetStandingsAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Connection Error", ex.Message, "OK");
        }
    }

    private void OnNewClicked(object? sender, EventArgs e)
    {
        _editing = null;
        EditorTitle.Text = "New Tournament";
        NameEntry.Text = "";
        GameEntry.Text = "Valorant";
        FormatEntry.Text = "Round Robin";
        PrizeEntry.Text = "1500";
        MaxTeamsEntry.Text = "8";
        EditorCard.IsVisible = true;
    }

    private async void OnEditItemClicked(object? sender, EventArgs e)
    {
        if (!_session.IsOrganizer)
        {
            await DisplayAlertAsync("Role Restriction", "Only Organizers can edit tournaments.", "OK");
            return;
        }
        if ((sender as Button)?.CommandParameter is not TournamentDto t) return;
        _editing = t;
        EditorTitle.Text = $"Edit {t.Name}";
        NameEntry.Text = t.Name;
        GameEntry.Text = t.GameTitle;
        FormatEntry.Text = t.Format;
        PrizeEntry.Text = t.PrizePool.ToString("0");
        MaxTeamsEntry.Text = t.MaxTeams.ToString();
        EditorCard.IsVisible = true;
    }

    private void OnCancelClicked(object? sender, EventArgs e) => EditorCard.IsVisible = false;

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        var dto = _editing ?? new TournamentDto();
        dto.Name = NameEntry.Text?.Trim() ?? "";
        dto.GameTitle = string.IsNullOrWhiteSpace(GameEntry.Text) ? "Valorant" : GameEntry.Text.Trim();
        dto.Format = string.IsNullOrWhiteSpace(FormatEntry.Text) ? "Round Robin" : FormatEntry.Text.Trim();
        dto.PrizePool = decimal.TryParse(PrizeEntry.Text, out var prize) ? prize : 1000m;
        dto.MaxTeams = int.TryParse(MaxTeamsEntry.Text, out var max) ? max : 8;

        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            await DisplayAlertAsync("Validation", "Tournament Name is required.", "OK");
            return;
        }

        var (ok, err) = _editing == null
            ? await _api.CreateTournamentAsync(dto)
            : await _api.UpdateTournamentAsync(dto);

        if (!ok)
        {
            await DisplayAlertAsync("Error", err ?? "Failed to save tournament.", "OK");
            return;
        }

        EditorCard.IsVisible = false;
        await LoadAsync();
    }

    private async void OnDeleteItemClicked(object? sender, EventArgs e)
    {
        if (!_session.IsOrganizer)
        {
            await DisplayAlertAsync("Role Restriction", "Only Organizers can delete tournaments.", "OK");
            return;
        }
        if ((sender as Button)?.CommandParameter is not TournamentDto t) return;
        if (!await DisplayAlertAsync("Confirm Delete", $"Delete tournament '{t.Name}'?", "Delete", "Cancel")) return;

        var (ok, err) = await _api.DeleteTournamentAsync(t.Id);
        if (!ok)
        {
            await DisplayAlertAsync("Error", err ?? "Delete failed.", "OK");
            return;
        }
        await LoadAsync();
    }

    private async void OnViewStandingsClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not TournamentDto t) return;
        StandingsHeader.Text = $"STANDINGS — {t.Name.ToUpperInvariant()}";
        StandingsList.ItemsSource = await _api.GetStandingsAsync(t.Id);
    }
}
