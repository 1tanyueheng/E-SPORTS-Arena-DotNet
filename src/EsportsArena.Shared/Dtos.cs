using System.ComponentModel.DataAnnotations;

namespace EsportsArena.Shared;

public class PlayerDto
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string InGameName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string PrimaryGame { get; set; } = "Valorant";

    [StringLength(40)]
    public string RankTier { get; set; } = "Gold";

    [StringLength(40)]
    public string InGameRole { get; set; } = "Flex";

    public UserRole Role { get; set; } = UserRole.Player;

    public int? TeamId { get; set; }
    public string? TeamName { get; set; }
    public bool IsActive { get; set; } = true;
}

public class TeamDto
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(10)]
    public string Tag { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string GameTitle { get; set; } = "Valorant";

    [StringLength(80)]
    public string CaptainName { get; set; } = string.Empty;

    [StringLength(80)]
    public string? CoachName { get; set; }

    public int MemberCount { get; set; }
    public ApprovalStatus ApprovalStatus { get; set; } = ApprovalStatus.Approved;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class TournamentRegistrationDto
{
    public int Id { get; set; }
    public int TournamentId { get; set; }
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public string TeamTag { get; set; } = string.Empty;
    public string CaptainName { get; set; } = string.Empty;
    public DateTime RegisteredAt { get; set; }
    public ApprovalStatus Status { get; set; }
    public string? Notes { get; set; }
}

public class TournamentDto
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string GameTitle { get; set; } = "Valorant";

    [Required, StringLength(40)]
    public string Format { get; set; } = "Round Robin";

    public DateTime StartDate { get; set; } = DateTime.Today.AddDays(1);
    public DateTime EndDate { get; set; } = DateTime.Today.AddDays(3);

    [Range(0, 1000000)]
    public decimal PrizePool { get; set; }

    [Range(2, 128)]
    public int MaxTeams { get; set; } = 8;

    public TournamentStatus Status { get; set; } = TournamentStatus.Upcoming;
    public int MatchCount { get; set; }
}

public class MatchDto
{
    public int Id { get; set; }
    public int TournamentId { get; set; }
    public string? TournamentName { get; set; }

    public int TeamAId { get; set; }
    public string? TeamAName { get; set; }

    public int TeamBId { get; set; }
    public string? TeamBName { get; set; }

    [Range(0, 99)]
    public int ScoreA { get; set; }

    [Range(0, 99)]
    public int ScoreB { get; set; }

    public DateTime ScheduledAt { get; set; } = DateTime.Now.AddHours(2);
    public MatchStatus Status { get; set; } = MatchStatus.Scheduled;
    public string? WinnerTeamName { get; set; }
}

public class StandingRowDto
{
    public int Rank { get; set; }
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public string TeamTag { get; set; } = string.Empty;
    public int Played { get; set; }
    public int Wins { get; set; }
    public int Draws { get; set; }
    public int Losses { get; set; }
    public int ScoreDiff { get; set; }
    public int Points { get; set; }
}

public class GamingStationDto
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    public string StationCode { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Zone { get; set; } = "Main Arena";

    [Required, StringLength(120)]
    public string HardwareSpecs { get; set; } = "RTX 4070 / 240Hz / 32GB";

    public StationStatus Status { get; set; } = StationStatus.Available;
}

public class StationBookingDto
{
    public int Id { get; set; }
    public int GamingStationId { get; set; }
    public string? StationCode { get; set; }

    public int PlayerId { get; set; }
    public string? PlayerIgn { get; set; }

    [Required, StringLength(100)]
    public string Purpose { get; set; } = "Team Scrim";

    public DateTime StartTime { get; set; } = DateTime.Now.AddHours(1);
    public DateTime EndTime { get; set; } = DateTime.Now.AddHours(3);
    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;
    public string BookingCode { get; set; } = string.Empty;
}

public class GearItemDto
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(40)]
    public string Category { get; set; } = "Headset";

    [Required, StringLength(40)]
    public string SerialCode { get; set; } = string.Empty;

    public GearCondition Condition { get; set; } = GearCondition.Excellent;

    [Range(1, 500)]
    public int TotalQuantity { get; set; } = 1;

    [Range(0, 500)]
    public int AvailableQuantity { get; set; } = 1;
}

public class GearLoanDto
{
    public int Id { get; set; }
    public int GearItemId { get; set; }
    public string? GearName { get; set; }

    public int PlayerId { get; set; }
    public string? PlayerIgn { get; set; }

    [Range(1, 20)]
    public int Quantity { get; set; } = 1;

    public DateTime BorrowedAt { get; set; } = DateTime.Now;
    public DateTime DueAt { get; set; } = DateTime.Now.AddDays(2);
    public DateTime? ReturnedAt { get; set; }
    public LoanStatus Status { get; set; } = LoanStatus.Active;
}

public class DashboardSummaryDto
{
    public int TotalPlayers { get; set; }
    public int TotalTeams { get; set; }
    public int ActiveTournaments { get; set; }
    public int UpcomingMatches { get; set; }
    public int AvailableStations { get; set; }
    public int ActiveBookings { get; set; }
    public int ActiveGearLoans { get; set; }
    public int TotalGames { get; set; }
    public int PendingShifts { get; set; }
    public List<MatchDto> RecentMatches { get; set; } = new();
    public List<StandingRowDto> TopStandings { get; set; } = new();
    public List<AnnouncementDto> Announcements { get; set; } = new();
    public Dictionary<string, int> PlayersByGame { get; set; } = new();
    public Dictionary<string, int> BookingsByStatus { get; set; } = new();
}

public class GameDto
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Genre { get; set; } = "Sports";

    [Required, StringLength(30)]
    public string Platform { get; set; } = "PS4";

    [Range(1, 32)]
    public int MaxPlayersPerStation { get; set; } = 2;

    public bool IsAvailable { get; set; } = true;
}

public class MaintenanceLogDto
{
    public int Id { get; set; }
    public int GamingStationId { get; set; }
    public string? StationCode { get; set; }

    [Required, StringLength(200)]
    public string IssueDescription { get; set; } = string.Empty;

    public DateTime ReportedAt { get; set; } = DateTime.Now;
    public DateTime? ResolvedAt { get; set; }
    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Open;
}

public class WorkerShiftDto
{
    public int Id { get; set; }
    public int WorkerId { get; set; }
    public string? WorkerName { get; set; }

    public DateTime ShiftDate { get; set; } = DateTime.Today.AddDays(1);
    public TimeSpan StartTime { get; set; } = new(20, 0, 0);
    public TimeSpan EndTime { get; set; } = new(23, 45, 0);

    [StringLength(150)]
    public string Notes { get; set; } = "KOSISWA E-Sport Room Duty";

    public ShiftApprovalStatus ApprovalStatus { get; set; } = ShiftApprovalStatus.Pending;
}

public class AnnouncementDto
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(600)]
    public string Message { get; set; } = string.Empty;

    [StringLength(40)]
    public string Category { get; set; } = "Event";

    public DateTime PostedAt { get; set; } = DateTime.Now;
    public string PostedBy { get; set; } = "KOSISWA Admin";
    public bool IsPinned { get; set; } = true;
}

public class LoginRequestDto
{
    [Required]
    public string Identifier { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class RegisterRequestDto
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string InGameName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string PrimaryGame { get; set; } = "Valorant";

    [Required, MinLength(4), StringLength(100)]
    public string Password { get; set; } = "123456";

    public UserRole Role { get; set; } = UserRole.Player;
}

public class AuthSessionDto
{
    public int PlayerId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string InGameName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public int? TeamId { get; set; }
    public string? TeamName { get; set; }
    public string PrimaryGame { get; set; } = string.Empty;
    public string RankTier { get; set; } = string.Empty;
}
