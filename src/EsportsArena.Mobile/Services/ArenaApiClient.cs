using System.Net.Http.Json;
using EsportsArena.Shared;

namespace EsportsArena.Mobile.Services;

public class ArenaApiClient
{
    private readonly HttpClient _http;
    private string _baseUrl;

    public ArenaApiClient()
    {
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        _baseUrl = DeviceInfo.Platform == DevicePlatform.Android
            ? "http://10.0.2.2:50210"
            : "http://localhost:50210";
    }

    public string BaseUrl
    {
        get => _baseUrl;
        set => _baseUrl = value.Trim().TrimEnd('/');
    }

    public void SetSession(AuthSessionDto? session)
    {
        _http.DefaultRequestHeaders.Remove("X-Arena-PlayerId");
        _http.DefaultRequestHeaders.Remove("X-Arena-Role");
        if (session != null)
        {
            _http.DefaultRequestHeaders.Add("X-Arena-PlayerId", session.PlayerId.ToString());
            _http.DefaultRequestHeaders.Add("X-Arena-Role", session.Role.ToString());
        }
    }

    public async Task<(AuthSessionDto? Session, string? Error)> LoginAsync(LoginRequestDto dto)
    {
        var resp = await _http.PostAsJsonAsync($"{_baseUrl}/api/auth/login", dto);
        if (!resp.IsSuccessStatusCode)
            return (null, await resp.Content.ReadAsStringAsync());
        var session = await resp.Content.ReadFromJsonAsync<AuthSessionDto>();
        return (session, null);
    }

    public async Task<(AuthSessionDto? Session, string? Error)> RegisterAsync(RegisterRequestDto dto)
    {
        var resp = await _http.PostAsJsonAsync($"{_baseUrl}/api/auth/register", dto);
        if (!resp.IsSuccessStatusCode)
            return (null, await resp.Content.ReadAsStringAsync());
        var session = await resp.Content.ReadFromJsonAsync<AuthSessionDto>();
        return (session, null);
    }

    public async Task<DashboardSummaryDto> GetDashboardAsync()
    {
        return await _http.GetFromJsonAsync<DashboardSummaryDto>($"{_baseUrl}/api/dashboard")
               ?? new DashboardSummaryDto();
    }

    // --- Players CRUD ---
    public async Task<List<PlayerDto>> GetPlayersAsync()
        => await _http.GetFromJsonAsync<List<PlayerDto>>($"{_baseUrl}/api/players") ?? new();

    public async Task<(bool Ok, string? Error)> CreatePlayerAsync(PlayerDto dto)
    {
        var resp = await _http.PostAsJsonAsync($"{_baseUrl}/api/players", dto);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> UpdatePlayerAsync(PlayerDto dto)
    {
        var resp = await _http.PutAsJsonAsync($"{_baseUrl}/api/players/{dto.Id}", dto);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> DeletePlayerAsync(int id)
    {
        var resp = await _http.DeleteAsync($"{_baseUrl}/api/players/{id}");
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    // --- Teams & Roster CRUD ---
    public async Task<List<TeamDto>> GetTeamsAsync()
        => await _http.GetFromJsonAsync<List<TeamDto>>($"{_baseUrl}/api/teams") ?? new();

    public async Task<List<PlayerDto>> GetTeamMembersAsync(int teamId)
        => await _http.GetFromJsonAsync<List<PlayerDto>>($"{_baseUrl}/api/teams/{teamId}/members") ?? new();

    public async Task<(bool Ok, string? Error)> AddTeamMemberAsync(int teamId, int playerId, string role)
    {
        var resp = await _http.PostAsync($"{_baseUrl}/api/teams/{teamId}/members/{playerId}?inGameRole={Uri.EscapeDataString(role)}", null);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> UpdateTeamMemberRoleAsync(int teamId, int playerId, string role)
    {
        var resp = await _http.PutAsync($"{_baseUrl}/api/teams/{teamId}/members/{playerId}?inGameRole={Uri.EscapeDataString(role)}", null);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> RemoveTeamMemberAsync(int teamId, int playerId)
    {
        var resp = await _http.DeleteAsync($"{_baseUrl}/api/teams/{teamId}/members/{playerId}");
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> CreateTeamAsync(TeamDto dto)
    {
        var resp = await _http.PostAsJsonAsync($"{_baseUrl}/api/teams", dto);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> UpdateTeamAsync(TeamDto dto)
    {
        var resp = await _http.PutAsJsonAsync($"{_baseUrl}/api/teams/{dto.Id}", dto);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> DeleteTeamAsync(int id)
    {
        var resp = await _http.DeleteAsync($"{_baseUrl}/api/teams/{id}");
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> ApproveTeamAsync(int id, ApprovalStatus status)
    {
        var resp = await _http.PostAsync($"{_baseUrl}/api/teams/{id}/approve?status={status}", null);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    // --- Tournaments & Standings CRUD ---
    public async Task<List<TournamentDto>> GetTournamentsAsync()
        => await _http.GetFromJsonAsync<List<TournamentDto>>($"{_baseUrl}/api/tournaments") ?? new();

    public async Task<List<StandingRowDto>> GetStandingsAsync(int? tournamentId = null)
    {
        var url = tournamentId.HasValue
            ? $"{_baseUrl}/api/tournaments/{tournamentId}/standings"
            : $"{_baseUrl}/api/tournaments/standings";
        return await _http.GetFromJsonAsync<List<StandingRowDto>>(url) ?? new();
    }

    public async Task<List<TournamentRegistrationDto>> GetTournamentRegistrationsAsync(int tournamentId)
        => await _http.GetFromJsonAsync<List<TournamentRegistrationDto>>($"{_baseUrl}/api/tournaments/{tournamentId}/registrations") ?? new();

    public async Task<(bool Ok, string? Error)> RegisterTeamForTournamentAsync(int tournamentId, int teamId, string? notes = null)
    {
        var url = $"{_baseUrl}/api/tournaments/{tournamentId}/register?teamId={teamId}";
        if (!string.IsNullOrWhiteSpace(notes)) url += $"&notes={Uri.EscapeDataString(notes)}";
        var resp = await _http.PostAsync(url, null);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> ApproveTournamentRegistrationAsync(int regId, ApprovalStatus status)
    {
        var resp = await _http.PostAsync($"{_baseUrl}/api/tournaments/registrations/{regId}/approve?status={status}", null);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error, int Count)> ArrangeMatchesAsync(int tournamentId)
    {
        var resp = await _http.PostAsync($"{_baseUrl}/api/tournaments/{tournamentId}/arrange", null);
        if (!resp.IsSuccessStatusCode)
            return (false, await resp.Content.ReadAsStringAsync(), 0);
        var count = await resp.Content.ReadFromJsonAsync<int>();
        return (true, null, count);
    }

    public async Task<(bool Ok, string? Error)> CreateTournamentAsync(TournamentDto dto)
    {
        var resp = await _http.PostAsJsonAsync($"{_baseUrl}/api/tournaments", dto);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> UpdateTournamentAsync(TournamentDto dto)
    {
        var resp = await _http.PutAsJsonAsync($"{_baseUrl}/api/tournaments/{dto.Id}", dto);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> DeleteTournamentAsync(int id)
    {
        var resp = await _http.DeleteAsync($"{_baseUrl}/api/tournaments/{id}");
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    // --- Stations & Bookings CRUD ---
    public async Task<List<GamingStationDto>> GetStationsAsync()
        => await _http.GetFromJsonAsync<List<GamingStationDto>>($"{_baseUrl}/api/stations") ?? new();

    public async Task<List<StationBookingDto>> GetBookingsAsync()
        => await _http.GetFromJsonAsync<List<StationBookingDto>>($"{_baseUrl}/api/bookings") ?? new();

    public async Task<(bool Ok, string? Error)> CreateBookingAsync(StationBookingDto dto)
    {
        var resp = await _http.PostAsJsonAsync($"{_baseUrl}/api/bookings", dto);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> UpdateBookingAsync(StationBookingDto dto)
    {
        var resp = await _http.PutAsJsonAsync($"{_baseUrl}/api/bookings/{dto.Id}", dto);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> DeleteBookingAsync(int id)
    {
        var resp = await _http.DeleteAsync($"{_baseUrl}/api/bookings/{id}");
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    // --- Gear CRUD ---
    public async Task<List<GearItemDto>> GetGearAsync()
        => await _http.GetFromJsonAsync<List<GearItemDto>>($"{_baseUrl}/api/gear") ?? new();

    public async Task<(bool Ok, string? Error)> CreateGearAsync(GearItemDto dto)
    {
        var resp = await _http.PostAsJsonAsync($"{_baseUrl}/api/gear", dto);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> UpdateGearAsync(GearItemDto dto)
    {
        var resp = await _http.PutAsJsonAsync($"{_baseUrl}/api/gear/{dto.Id}", dto);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> DeleteGearAsync(int id)
    {
        var resp = await _http.DeleteAsync($"{_baseUrl}/api/gear/{id}");
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    // --- Games, Maintenance, Shifts & Announcements (KOSISWA) ---
    public async Task<List<GameDto>> GetGamesAsync()
        => await _http.GetFromJsonAsync<List<GameDto>>($"{_baseUrl}/api/games") ?? new();

    public async Task<(bool Ok, string? Error)> CreateGameAsync(GameDto dto)
    {
        var resp = await _http.PostAsJsonAsync($"{_baseUrl}/api/games", dto);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> DeleteGameAsync(int id)
    {
        var resp = await _http.DeleteAsync($"{_baseUrl}/api/games/{id}");
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<List<MaintenanceLogDto>> GetMaintenanceAsync()
        => await _http.GetFromJsonAsync<List<MaintenanceLogDto>>($"{_baseUrl}/api/maintenance") ?? new();

    public async Task<(bool Ok, string? Error)> CreateMaintenanceAsync(MaintenanceLogDto dto)
    {
        var resp = await _http.PostAsJsonAsync($"{_baseUrl}/api/maintenance", dto);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> ResolveMaintenanceAsync(int id)
    {
        var resp = await _http.PostAsync($"{_baseUrl}/api/maintenance/{id}/resolve", null);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<List<WorkerShiftDto>> GetShiftsAsync()
        => await _http.GetFromJsonAsync<List<WorkerShiftDto>>($"{_baseUrl}/api/shifts") ?? new();

    public async Task<(bool Ok, string? Error)> CreateShiftAsync(WorkerShiftDto dto)
    {
        var resp = await _http.PostAsJsonAsync($"{_baseUrl}/api/shifts", dto);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> ApproveShiftAsync(int id, ShiftApprovalStatus status)
    {
        var resp = await _http.PostAsync($"{_baseUrl}/api/shifts/{id}/approve?status={status}", null);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<List<AnnouncementDto>> GetAnnouncementsAsync()
        => await _http.GetFromJsonAsync<List<AnnouncementDto>>($"{_baseUrl}/api/announcements") ?? new();

    public async Task<(bool Ok, string? Error)> CreateAnnouncementAsync(AnnouncementDto dto)
    {
        var resp = await _http.PostAsJsonAsync($"{_baseUrl}/api/announcements", dto);
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }

    public async Task<(bool Ok, string? Error)> DeleteAnnouncementAsync(int id)
    {
        var resp = await _http.DeleteAsync($"{_baseUrl}/api/announcements/{id}");
        return resp.IsSuccessStatusCode ? (true, null) : (false, await resp.Content.ReadAsStringAsync());
    }
}
