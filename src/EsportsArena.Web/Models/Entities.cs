using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using EsportsArena.Shared;

namespace EsportsArena.Web.Models;

public class Player
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    [Display(Name = "In-Game Name (IGN)")]
    public string InGameName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(60)]
    [Display(Name = "Primary Game")]
    public string PrimaryGame { get; set; } = "Valorant";

    [StringLength(40)]
    [Display(Name = "Rank Tier")]
    public string RankTier { get; set; } = "Ascendant";

    [StringLength(40)]
    [Display(Name = "In-Game Role")]
    public string InGameRole { get; set; } = "Duelist";

    [Required, StringLength(100)]
    public string Password { get; set; } = "123456";

    public UserRole Role { get; set; } = UserRole.Player;

    [Display(Name = "Team")]
    public int? TeamId { get; set; }
    public Team? Team { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public ICollection<StationBooking> Bookings { get; set; } = new List<StationBooking>();
    public ICollection<GearLoan> GearLoans { get; set; } = new List<GearLoan>();
    public ICollection<WorkerShift> WorkerShifts { get; set; } = new List<WorkerShift>();
}

public class Team
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    [Display(Name = "Team Name")]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(10)]
    [Display(Name = "Team Tag")]
    public string Tag { get; set; } = string.Empty;

    [Required, StringLength(60)]
    [Display(Name = "Game Title")]
    public string GameTitle { get; set; } = "Valorant";

    [StringLength(80)]
    [Display(Name = "Captain Name")]
    public string CaptainName { get; set; } = string.Empty;

    [StringLength(80)]
    [Display(Name = "Coach Name")]
    public string? CoachName { get; set; }

    [Display(Name = "Approval Status")]
    public ApprovalStatus ApprovalStatus { get; set; } = ApprovalStatus.Approved;

    [Display(Name = "Created Date")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Player> Players { get; set; } = new List<Player>();
    public ICollection<Match> HomeMatches { get; set; } = new List<Match>();
    public ICollection<Match> AwayMatches { get; set; } = new List<Match>();
    public ICollection<TournamentRegistration> TournamentRegistrations { get; set; } = new List<TournamentRegistration>();
}

public class Tournament
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    [Display(Name = "Tournament Name")]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(60)]
    [Display(Name = "Game Title")]
    public string GameTitle { get; set; } = "Valorant";

    [Required, StringLength(40)]
    public string Format { get; set; } = "Round Robin";

    [DataType(DataType.Date)]
    [Display(Name = "Start Date")]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [DataType(DataType.Date)]
    [Display(Name = "End Date")]
    public DateTime EndDate { get; set; } = DateTime.Today.AddDays(3);

    [Column(TypeName = "decimal(10,2)")]
    [Range(0, 1000000)]
    [Display(Name = "Prize Pool (RM)")]
    public decimal PrizePool { get; set; } = 1500m;

    [Range(2, 128)]
    [Display(Name = "Max Teams")]
    public int MaxTeams { get; set; } = 8;

    public TournamentStatus Status { get; set; } = TournamentStatus.Upcoming;

    public ICollection<Match> Matches { get; set; } = new List<Match>();
    public ICollection<TournamentRegistration> Registrations { get; set; } = new List<TournamentRegistration>();
}

public class TournamentRegistration
{
    public int Id { get; set; }

    public int TournamentId { get; set; }
    public Tournament? Tournament { get; set; }

    public int TeamId { get; set; }
    public Team? Team { get; set; }

    public DateTime RegisteredAt { get; set; } = DateTime.Now;
    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;

    [StringLength(150)]
    public string? Notes { get; set; }
}

public class Match
{
    public int Id { get; set; }

    [Display(Name = "Tournament")]
    public int TournamentId { get; set; }
    public Tournament? Tournament { get; set; }

    [Display(Name = "Team A")]
    public int TeamAId { get; set; }
    public Team? TeamA { get; set; }

    [Display(Name = "Team B")]
    public int TeamBId { get; set; }
    public Team? TeamB { get; set; }

    [Range(0, 99)]
    [Display(Name = "Score A")]
    public int ScoreA { get; set; }

    [Range(0, 99)]
    [Display(Name = "Score B")]
    public int ScoreB { get; set; }

    [Display(Name = "Scheduled At")]
    public DateTime ScheduledAt { get; set; } = DateTime.Now.AddHours(2);

    public MatchStatus Status { get; set; } = MatchStatus.Scheduled;

    [NotMapped]
    public string WinnerTeamName =>
        Status != MatchStatus.Completed
            ? "TBD"
            : ScoreA > ScoreB
                ? (TeamA?.Name ?? "Team A")
                : ScoreB > ScoreA
                    ? (TeamB?.Name ?? "Team B")
                    : "Draw";
}

public class GamingStation
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    [Display(Name = "Station Code")]
    public string StationCode { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Zone { get; set; } = "Main Arena";

    [Required, StringLength(120)]
    [Display(Name = "Hardware Specs")]
    public string HardwareSpecs { get; set; } = "RTX 4070 / 240Hz / 32GB RAM";

    public StationStatus Status { get; set; } = StationStatus.Available;

    public ICollection<StationBooking> Bookings { get; set; } = new List<StationBooking>();
    public ICollection<MaintenanceLog> MaintenanceLogs { get; set; } = new List<MaintenanceLog>();
}

public class StationBooking
{
    public int Id { get; set; }

    [Display(Name = "Gaming Station")]
    public int GamingStationId { get; set; }
    public GamingStation? GamingStation { get; set; }

    [Display(Name = "Player")]
    public int PlayerId { get; set; }
    public Player? Player { get; set; }

    [Required, StringLength(100)]
    public string Purpose { get; set; } = "Team Scrim";

    [Display(Name = "Start Time")]
    public DateTime StartTime { get; set; } = DateTime.Now.AddHours(1);

    [Display(Name = "End Time")]
    public DateTime EndTime { get; set; } = DateTime.Now.AddHours(3);

    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;

    [StringLength(24)]
    [Display(Name = "Pass Code")]
    public string BookingCode { get; set; } = string.Empty;
}

public class GearItem
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    [Display(Name = "Gear Name")]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(40)]
    public string Category { get; set; } = "Headset";

    [Required, StringLength(40)]
    [Display(Name = "Serial / Asset Code")]
    public string SerialCode { get; set; } = string.Empty;

    public GearCondition Condition { get; set; } = GearCondition.Excellent;

    [Range(1, 500)]
    [Display(Name = "Total Quantity")]
    public int TotalQuantity { get; set; } = 1;

    [Range(0, 500)]
    [Display(Name = "Available Quantity")]
    public int AvailableQuantity { get; set; } = 1;

    public ICollection<GearLoan> GearLoans { get; set; } = new List<GearLoan>();
}

public class GearLoan
{
    public int Id { get; set; }

    [Display(Name = "Gear Item")]
    public int GearItemId { get; set; }
    public GearItem? GearItem { get; set; }

    [Display(Name = "Player")]
    public int PlayerId { get; set; }
    public Player? Player { get; set; }

    [Range(1, 20)]
    public int Quantity { get; set; } = 1;

    [Display(Name = "Borrowed At")]
    public DateTime BorrowedAt { get; set; } = DateTime.Now;

    [Display(Name = "Due At")]
    public DateTime DueAt { get; set; } = DateTime.Now.AddDays(2);

    [Display(Name = "Returned At")]
    public DateTime? ReturnedAt { get; set; }

    public LoanStatus Status { get; set; } = LoanStatus.Active;
}

public class Game
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Game Title")]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Genre { get; set; } = "Sports";

    [Required, StringLength(30)]
    public string Platform { get; set; } = "PS4";

    [Range(1, 32)]
    [Display(Name = "Max Players / Station")]
    public int MaxPlayersPerStation { get; set; } = 2;

    [Display(Name = "Available")]
    public bool IsAvailable { get; set; } = true;
}

public class MaintenanceLog
{
    public int Id { get; set; }

    [Display(Name = "Station")]
    public int GamingStationId { get; set; }
    public GamingStation? GamingStation { get; set; }

    [Required, StringLength(200)]
    [Display(Name = "Issue Description")]
    public string IssueDescription { get; set; } = string.Empty;

    [Display(Name = "Reported At")]
    public DateTime ReportedAt { get; set; } = DateTime.Now;

    [Display(Name = "Resolved At")]
    public DateTime? ResolvedAt { get; set; }

    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Open;
}

public class WorkerShift
{
    public int Id { get; set; }

    [Display(Name = "Worker")]
    public int WorkerId { get; set; }
    public Player? Worker { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Shift Date")]
    public DateTime ShiftDate { get; set; } = DateTime.Today.AddDays(1);

    [DataType(DataType.Time)]
    [Display(Name = "Start Time")]
    public TimeSpan StartTime { get; set; } = new(20, 0, 0);

    [DataType(DataType.Time)]
    [Display(Name = "End Time")]
    public TimeSpan EndTime { get; set; } = new(23, 45, 0);

    [StringLength(150)]
    public string Notes { get; set; } = "KOSISWA E-Sport Room Duty";

    [Display(Name = "Approval Status")]
    public ShiftApprovalStatus ApprovalStatus { get; set; } = ShiftApprovalStatus.Pending;
}

public class Announcement
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(600)]
    public string Message { get; set; } = string.Empty;

    [StringLength(40)]
    public string Category { get; set; } = "Event";

    [Display(Name = "Posted At")]
    public DateTime PostedAt { get; set; } = DateTime.Now;

    [StringLength(80)]
    [Display(Name = "Posted By")]
    public string PostedBy { get; set; } = "KOSISWA Admin";

    [Display(Name = "Pinned")]
    public bool IsPinned { get; set; } = true;
}
