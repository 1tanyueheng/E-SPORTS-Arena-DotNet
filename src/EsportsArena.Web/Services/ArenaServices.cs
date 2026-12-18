using EsportsArena.Shared;
using EsportsArena.Web.Data;
using Microsoft.EntityFrameworkCore;
using QRCoder;

namespace EsportsArena.Web.Services;

public class ArenaService
{
    private readonly AppDbContext _db;

    public ArenaService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<bool> HasBookingConflictAsync(int stationId, DateTime start, DateTime end, int? excludeBookingId = null)
    {
        return await _db.StationBookings.AnyAsync(b =>
            b.GamingStationId == stationId &&
            b.Status != BookingStatus.Cancelled &&
            (!excludeBookingId.HasValue || b.Id != excludeBookingId.Value) &&
            b.StartTime < end &&
            start < b.EndTime);
    }

    public async Task<List<StandingRowDto>> GetStandingsAsync(int? tournamentId = null)
    {
        var query = _db.Matches.Where(m => m.Status == MatchStatus.Completed);

        if (tournamentId.HasValue)
        {
            query = query.Where(m => m.TournamentId == tournamentId.Value);
        }

        // Stream scores and labels so memory grows with the team count, not the match history.
        var completedMatches = query.Select(m => new
        {
            m.TeamAId, NameA = m.TeamA!.Name, TagA = m.TeamA.Tag, m.ScoreA,
            m.TeamBId, NameB = m.TeamB!.Name, TagB = m.TeamB.Tag, m.ScoreB
        }).AsAsyncEnumerable();
        var map = new Dictionary<int, StandingRowDto>();

        StandingRowDto GetOrCreate(int teamId, string? name, string? tag)
        {
            if (map.TryGetValue(teamId, out var row)) return row;
            row = new StandingRowDto
            {
                TeamId = teamId,
                TeamName = name ?? $"Team #{teamId}",
                TeamTag = tag ?? "TM"
            };
            map[teamId] = row;
            return row;
        }

        await foreach (var match in completedMatches)
        {
            var rowA = GetOrCreate(match.TeamAId, match.NameA, match.TagA);
            var rowB = GetOrCreate(match.TeamBId, match.NameB, match.TagB);

            rowA.Played++;
            rowB.Played++;
            rowA.ScoreDiff += match.ScoreA - match.ScoreB;
            rowB.ScoreDiff += match.ScoreB - match.ScoreA;

            if (match.ScoreA > match.ScoreB)
            {
                rowA.Wins++;
                rowA.Points += 3;
                rowB.Losses++;
            }
            else if (match.ScoreB > match.ScoreA)
            {
                rowB.Wins++;
                rowB.Points += 3;
                rowA.Losses++;
            }
            else
            {
                rowA.Draws++;
                rowB.Draws++;
                rowA.Points += 1;
                rowB.Points += 1;
            }
        }

        var ordered = map.Values
            .OrderByDescending(x => x.Points)
            .ThenByDescending(x => x.ScoreDiff)
            .ThenByDescending(x => x.Wins)
            .ThenBy(x => x.TeamName)
            .ToList();

        for (int i = 0; i < ordered.Count; i++)
        {
            ordered[i].Rank = i + 1;
        }

        return ordered;
    }

    public async Task<List<StandingRowDto>> GetTopStandingsAsync()
        => (await GetStandingsAsync()).Take(5).ToList();

    public Task<List<MatchDto>> GetRecentMatchesAsync()
    {
        return _db.Matches
            .OrderByDescending(m => m.ScheduledAt)
            .ThenByDescending(m => m.Id)
            .Take(5)
            .Select(m => new MatchDto
            {
                Id = m.Id,
                TournamentId = m.TournamentId,
                TournamentName = m.Tournament != null ? m.Tournament.Name : "",
                TeamAId = m.TeamAId,
                TeamAName = m.TeamA != null ? m.TeamA.Name : "",
                TeamBId = m.TeamBId,
                TeamBName = m.TeamB != null ? m.TeamB.Name : "",
                ScoreA = m.ScoreA,
                ScoreB = m.ScoreB,
                ScheduledAt = m.ScheduledAt,
                Status = m.Status,
                WinnerTeamName = m.Status != MatchStatus.Completed
                    ? "TBD"
                    : m.ScoreA > m.ScoreB ? (m.TeamA != null ? m.TeamA.Name : "Team A")
                    : m.ScoreB > m.ScoreA ? (m.TeamB != null ? m.TeamB.Name : "Team B")
                    : "Draw"
            })
            .ToListAsync();
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync()
    {
        var playersByGame = await _db.Players
            .GroupBy(p => p.PrimaryGame)
            .Select(g => new { Game = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Game, x => x.Count);

        var bookingsByStatus = await _db.StationBookings
            .GroupBy(b => b.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count);

        var announcements = await _db.Announcements
            .OrderByDescending(a => a.IsPinned)
            .ThenByDescending(a => a.PostedAt)
            .Take(5)
            .Select(a => new AnnouncementDto
            {
                Id = a.Id,
                Title = a.Title,
                Message = a.Message,
                Category = a.Category,
                PostedAt = a.PostedAt,
                PostedBy = a.PostedBy,
                IsPinned = a.IsPinned
            })
            .ToListAsync();

        return new DashboardSummaryDto
        {
            TotalPlayers = playersByGame.Values.Sum(),
            TotalTeams = await _db.Teams.CountAsync(),
            ActiveTournaments = await _db.Tournaments.CountAsync(t => t.Status != TournamentStatus.Completed),
            UpcomingMatches = await _db.Matches.CountAsync(m => m.Status == MatchStatus.Scheduled || m.Status == MatchStatus.Live),
            AvailableStations = await _db.GamingStations.CountAsync(s => s.Status == StationStatus.Available),
            ActiveBookings = bookingsByStatus.GetValueOrDefault(BookingStatus.Confirmed)
                + bookingsByStatus.GetValueOrDefault(BookingStatus.CheckedIn),
            ActiveGearLoans = await _db.GearLoans.CountAsync(l => l.Status == LoanStatus.Active || l.Status == LoanStatus.Overdue),
            TotalGames = await _db.Games.CountAsync(g => g.IsAvailable),
            PendingShifts = await _db.WorkerShifts.CountAsync(w => w.ApprovalStatus == ShiftApprovalStatus.Pending),
            RecentMatches = await GetRecentMatchesAsync(),
            TopStandings = await GetTopStandingsAsync(),
            Announcements = announcements,
            PlayersByGame = playersByGame,
            BookingsByStatus = bookingsByStatus.ToDictionary(x => x.Key.ToString(), x => x.Value)
        };
    }

    public static string GenerateQrSvg(string payload)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q);
        var svgQr = new SvgQRCode(data);
        return svgQr.GetGraphic(5);
    }
}
