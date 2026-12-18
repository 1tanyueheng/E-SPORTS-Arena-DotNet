using EsportsArena.Mobile.Services;
using EsportsArena.Shared;

namespace EsportsArena.Mobile;

public partial class MainPage : ContentPage
{
    private readonly ArenaApiClient _api;
    private readonly SessionService _session;

    public MainPage(ArenaApiClient api, SessionService session)
    {
        InitializeComponent();
        _api = api;
        _session = session;
        ApiUrlEntry.Text = _api.BaseUrl;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!_session.IsLoggedIn)
        {
            await Shell.Current.GoToAsync("//LoginPage");
            return;
        }

        ApiUrlEntry.Text = _api.BaseUrl;
        ApplyRoleView();
        await LoadSummaryAsync();
    }

    private void ApplyRoleView()
    {
        var user = _session.CurrentUser!;
        UserRoleLabel.Text = $"{user.InGameName} ({user.Role}) • {user.PrimaryGame}";

        if (user.Role == UserRole.Organizer)
        {
            PortalTitleLabel.Text = "KOSISWA ADMIN COMMAND CENTER";
            MenuHeaderLabel.Text = "ADMIN FULL CRUD MODULES";
            PlayersBtn.Text = "Players (CRUD)";
            TeamsBtn.Text = "Teams (CRUD)";
            TournamentsBtn.Text = "Tournaments (CRUD)";
            BookingsBtn.Text = "Bookings (CRUD)";
            GearBtn.Text = "Gear (CRUD)";
            RoomOpsBtn.Text = "Games, Maint & Shifts";
        }
        else if (user.Role == UserRole.Worker)
        {
            PortalTitleLabel.Text = "KOSISWA WORKER PORTAL";
            MenuHeaderLabel.Text = "WORKER DUTY & MAINTENANCE";
            PlayersBtn.Text = "Players Directory";
            TeamsBtn.Text = "Teams Directory";
            TournamentsBtn.Text = "Standings";
            BookingsBtn.Text = "Booking Slots";
            GearBtn.Text = "Gear Inventory";
            RoomOpsBtn.Text = "My Shifts & Maint";
        }
        else if (user.Role == UserRole.Captain)
        {
            PortalTitleLabel.Text = "TEAM CAPTAIN PORTAL";
            MenuHeaderLabel.Text = $"CAPTAIN ACCESS ({user.TeamName ?? "Squad"})";
            PlayersBtn.Text = "Players Directory";
            TeamsBtn.Text = "Teams & Roster (Edit)";
            TournamentsBtn.Text = "Standings & Brackets";
            BookingsBtn.Text = "Scrim Bookings (CRUD)";
            GearBtn.Text = "Gear Catalog";
        }
        else
        {
            PortalTitleLabel.Text = "PLAYER PORTAL";
            MenuHeaderLabel.Text = "PLAYER ACCESS";
            PlayersBtn.Text = "My Profile & Players";
            TeamsBtn.Text = "Teams Directory";
            TournamentsBtn.Text = "Standings & Matches";
            BookingsBtn.Text = "My Bookings & Pass (CRUD)";
            GearBtn.Text = "Gear Catalog";
        }
    }

    private async void OnSyncClicked(object? sender, EventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(ApiUrlEntry.Text))
        {
            _api.BaseUrl = ApiUrlEntry.Text;
        }
        await LoadSummaryAsync();
    }

    private async void OnLogoutClicked(object? sender, EventArgs e)
    {
        _session.SignOut();
        _api.SetSession(null);
        await Shell.Current.GoToAsync("//LoginPage");
    }

    private async Task LoadSummaryAsync()
    {
        try
        {
            StatusLabel.Text = "Syncing with API...";
            StatusLabel.TextColor = Colors.Gold;
            var s = await _api.GetDashboardAsync();
            PlayersCountLabel.Text = s.TotalPlayers.ToString();
            TeamsCountLabel.Text = s.TotalTeams.ToString();
            TournamentsCountLabel.Text = s.ActiveTournaments.ToString();
            StationsCountLabel.Text = s.AvailableStations.ToString();
            BookingsCountLabel.Text = s.ActiveBookings.ToString();
            LoansCountLabel.Text = s.ActiveGearLoans.ToString();
            StatusLabel.Text = $"Connected to {_api.BaseUrl}";
            StatusLabel.TextColor = Color.FromArgb("#10b981");
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Offline: Start EsportsArena.Web first ({ex.Message})";
            StatusLabel.TextColor = Color.FromArgb("#f43f5e");
        }
    }

    private async void GoToPlayers(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//PlayersPage");
    private async void GoToTeams(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//TeamsPage");
    private async void GoToTournaments(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//TournamentsPage");
    private async void GoToBookings(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//BookingsPage");
    private async void GoToGear(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//GearPage");
    private async void GoToRoomOps(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//RoomOpsPage");
    private async void GoToNotices(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//AnnouncementsPage");
}
