using EsportsArena.Mobile.Services;
using EsportsArena.Shared;

namespace EsportsArena.Mobile.Pages;

public partial class RoomOpsPage : ContentPage
{
    private readonly ArenaApiClient _api;
    private readonly SessionService _session;
    private List<GamingStationDto> _stations = new();

    public RoomOpsPage(ArenaApiClient api, SessionService session)
    {
        InitializeComponent();
        _api = api;
        _session = session;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var isStaff = _session.IsOrganizer || _session.IsWorker;
        AddGameBtn.IsVisible = _session.IsOrganizer;
        AddMaintBtn.IsVisible = isStaff;
        AddShiftBtn.IsVisible = isStaff;
        WorkerShiftsSection.IsVisible = isStaff;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            GamesList.ItemsSource = await _api.GetGamesAsync();
            MaintList.ItemsSource = await _api.GetMaintenanceAsync();
            if (_session.IsOrganizer || _session.IsWorker)
            {
                ShiftsList.ItemsSource = await _api.GetShiftsAsync();
            }
            else
            {
                ShiftsList.ItemsSource = null;
            }
            _stations = await _api.GetStationsAsync();
            MaintStationPicker.ItemsSource = _stations.Select(s => s.StationCode).ToList();
            if (_stations.Count > 0) MaintStationPicker.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Connection Error", ex.Message, "OK");
        }
    }

    private void OnNewGameClicked(object? sender, EventArgs e) => GameEditor.IsVisible = true;
    private void OnCancelGameClicked(object? sender, EventArgs e) => GameEditor.IsVisible = false;

    private async void OnSaveGameClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(GameTitleEntry.Text)) return;
        await _api.CreateGameAsync(new GameDto
        {
            Title = GameTitleEntry.Text.Trim(),
            Genre = string.IsNullOrWhiteSpace(GameGenreEntry.Text) ? "Sports" : GameGenreEntry.Text.Trim(),
            Platform = string.IsNullOrWhiteSpace(GamePlatformEntry.Text) ? "PS4" : GamePlatformEntry.Text.Trim()
        });
        GameEditor.IsVisible = false;
        await LoadAsync();
    }

    private async void OnDeleteGameClicked(object? sender, EventArgs e)
    {
        if (!_session.IsOrganizer)
        {
            await DisplayAlertAsync("Role Restriction", "Only KOSISWA Admin can delete games.", "OK");
            return;
        }
        if ((sender as Button)?.CommandParameter is not GameDto g) return;
        await _api.DeleteGameAsync(g.Id);
        await LoadAsync();
    }

    private void OnNewMaintClicked(object? sender, EventArgs e) => MaintEditor.IsVisible = true;
    private void OnCancelMaintClicked(object? sender, EventArgs e) => MaintEditor.IsVisible = false;

    private async void OnSaveMaintClicked(object? sender, EventArgs e)
    {
        if (MaintStationPicker.SelectedIndex < 0 || string.IsNullOrWhiteSpace(MaintIssueEntry.Text)) return;
        await _api.CreateMaintenanceAsync(new MaintenanceLogDto
        {
            GamingStationId = _stations[MaintStationPicker.SelectedIndex].Id,
            IssueDescription = MaintIssueEntry.Text.Trim(),
            Status = MaintenanceStatus.Open
        });
        MaintEditor.IsVisible = false;
        await LoadAsync();
    }

    private async void OnResolveMaintClicked(object? sender, EventArgs e)
    {
        if (!_session.IsOrganizer && !_session.IsWorker)
        {
            await DisplayAlertAsync("Role Restriction", "Only Workers or Admin can resolve maintenance.", "OK");
            return;
        }
        if ((sender as Button)?.CommandParameter is not MaintenanceLogDto m) return;
        await _api.ResolveMaintenanceAsync(m.Id);
        await LoadAsync();
    }

    private async void OnSubmitQuickShiftClicked(object? sender, EventArgs e)
    {
        if (_session.CurrentUser == null) return;
        var notes = await DisplayPromptAsync("Submit Shift Availability", "Duty notes (20:00 - 23:45 tomorrow):", initialValue: "KOSISWA Room Supervision");
        if (string.IsNullOrWhiteSpace(notes)) return;

        await _api.CreateShiftAsync(new WorkerShiftDto
        {
            WorkerId = _session.CurrentUser.PlayerId,
            ShiftDate = DateTime.Today.AddDays(1),
            StartTime = new TimeSpan(20, 0, 0),
            EndTime = new TimeSpan(23, 45, 0),
            Notes = notes.Trim()
        });
        await LoadAsync();
    }

    private async void OnApproveShiftClicked(object? sender, EventArgs e)
    {
        if (!_session.IsOrganizer)
        {
            await DisplayAlertAsync("Role Restriction", "Only KOSISWA Admin can approve worker shifts.", "OK");
            return;
        }
        if ((sender as Button)?.CommandParameter is not WorkerShiftDto s) return;
        await _api.ApproveShiftAsync(s.Id, ShiftApprovalStatus.Approved);
        await LoadAsync();
    }
}
