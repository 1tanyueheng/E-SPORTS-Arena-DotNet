using EsportsArena.Shared;
using EsportsArena.Web.Data;
using EsportsArena.Web.Models;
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
        var query = _db.Matches
            .Include(m => m.TeamA)
            .Include(m => m.TeamB)
            .Where(m => m.Status == MatchStatus.Completed);

        if (tournamentId.HasValue)
        {
            query = query.Where(m => m.TournamentId == tournamentId.Value);
        }

        var completedMatches = await query.ToListAsync();
        var map = new Dictionary<int, StandingRowDto>();

        StandingRowDto GetOrCreate(Team? team, int fallbackId)
        {
            if (map.TryGetValue(fallbackId, out var row)) return row;
            row = new StandingRowDto
            {
                TeamId = fallbackId,
                TeamName = team?.Name ?? $"Team #{fallbackId}",
                TeamTag = team?.Tag ?? "TM"
            };
            map[fallbackId] = row;
            return row;
        }

        foreach (var match in completedMatches)
        {
            var rowA = GetOrCreate(match.TeamA, match.TeamAId);
            var rowB = GetOrCreate(match.TeamB, match.TeamBId);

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

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync()
    {
        var standings = await GetStandingsAsync();
        var recentMatches = await _db.Matches
            .Include(m => m.Tournament)
            .Include(m => m.TeamA)
            .Include(m => m.TeamB)
            .OrderByDescending(m => m.ScheduledAt)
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

        var playersByGame = await _db.Players
            .GroupBy(p => p.PrimaryGame)
            .Select(g => new { Game = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Game, x => x.Count);

        var bookingsByStatus = await _db.StationBookings
            .GroupBy(b => b.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count);

        return new DashboardSummaryDto
        {
            TotalPlayers = await _db.Players.CountAsync(),
            TotalTeams = await _db.Teams.CountAsync(),
            ActiveTournaments = await _db.Tournaments.CountAsync(t => t.Status != TournamentStatus.Completed),
            UpcomingMatches = await _db.Matches.CountAsync(m => m.Status == MatchStatus.Scheduled || m.Status == MatchStatus.Live),
            AvailableStations = await _db.GamingStations.CountAsync(s => s.Status == StationStatus.Available),
            ActiveBookings = await _db.StationBookings.CountAsync(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn),
            ActiveGearLoans = await _db.GearLoans.CountAsync(l => l.Status == LoanStatus.Active || l.Status == LoanStatus.Overdue),
            RecentMatches = recentMatches,
            TopStandings = standings.Take(5).ToList(),
            PlayersByGame = playersByGame,
            BookingsByStatus = bookingsByStatus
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
