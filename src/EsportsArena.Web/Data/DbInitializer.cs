using EsportsArena.Shared;
using EsportsArena.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Data;

public static class DbInitializer
{
    public static void Initialize(AppDbContext context)
    {
        context.Database.EnsureCreated();

        // Ensure existing SQL Server databases get the Password column seamlessly
        context.Database.ExecuteSqlRaw(@"
            IF COL_LENGTH('dbo.Players', 'Password') IS NULL
            BEGIN
                ALTER TABLE dbo.Players
                ADD [Password] nvarchar(100) NOT NULL
                CONSTRAINT DF_Players_Password DEFAULT '123456';
            END");

        if (context.Teams.Any())
        {
            return;
        }

        var teams = new List<Team>
        {
            new() { Name = "UTHM Vanguard", Tag = "VGD", GameTitle = "Valorant", CaptainName = "Aiman Hakim", CoachName = "Coach Faris", CreatedAt = DateTime.UtcNow.AddDays(-30) },
            new() { Name = "Parit Raja Phantoms", Tag = "PRP", GameTitle = "Valorant", CaptainName = "Wei Jie Tan", CoachName = "Coach Nadia", CreatedAt = DateTime.UtcNow.AddDays(-25) },
            new() { Name = "Johor CyberTitans", Tag = "JCT", GameTitle = "Mobile Legends", CaptainName = "Siti Nurhaliza", CoachName = "Coach Syafiq", CreatedAt = DateTime.UtcNow.AddDays(-20) },
            new() { Name = "Southern Apex", Tag = "SAX", GameTitle = "Valorant", CaptainName = "Arvind Kumar", CoachName = "Coach Daniel", CreatedAt = DateTime.UtcNow.AddDays(-14) }
        };
        context.Teams.AddRange(teams);
        context.SaveChanges();

        var players = new List<Player>
        {
            new() { FullName = "Aiman Hakim", InGameName = "VGD_Kuro", Email = "aiman@uthm.edu.my", PrimaryGame = "Valorant", RankTier = "Immortal 2", InGameRole = "Duelist", Role = UserRole.Captain, TeamId = teams[0].Id, IsActive = true },
            new() { FullName = "Wei Jie Tan", InGameName = "PRP_WJT", Email = "weijie@uthm.edu.my", PrimaryGame = "Valorant", RankTier = "Ascendant 3", InGameRole = "Controller", Role = UserRole.Captain, TeamId = teams[1].Id, IsActive = true },
            new() { FullName = "Siti NurAisyah", InGameName = "JCT_Aura", Email = "aisyah@uthm.edu.my", PrimaryGame = "Mobile Legends", RankTier = "Mythical Glory", InGameRole = "Mid Laner", Role = UserRole.Captain, TeamId = teams[2].Id, IsActive = true },
            new() { FullName = "Arvind Kumar", InGameName = "SAX_Vortex", Email = "arvind@uthm.edu.my", PrimaryGame = "Valorant", RankTier = "Immortal 1", InGameRole = "Initiator", Role = UserRole.Captain, TeamId = teams[3].Id, IsActive = true },
            new() { FullName = "Hafizuddin Zulkifli", InGameName = "VGD_ShroudMY", Email = "hafiz@uthm.edu.my", PrimaryGame = "Valorant", RankTier = "Diamond 3", InGameRole = "Sentinel", Role = UserRole.Player, TeamId = teams[0].Id, IsActive = true },
            new() { FullName = "Mei Ling Chong", InGameName = "Admin_Lynx", Email = "meiling@uthm.edu.my", PrimaryGame = "EA FC 26", RankTier = "Elite Division", InGameRole = "Organizer", Role = UserRole.Organizer, TeamId = null, IsActive = true }
        };
        context.Players.AddRange(players);
        context.SaveChanges();

        var tournaments = new List<Tournament>
        {
            new()
            {
                Name = "UTHM S.P.O.R.T.S Valorant Inter-Faculty Cup",
                GameTitle = "Valorant",
                Format = "Round Robin",
                StartDate = DateTime.Today.AddDays(-2),
                EndDate = DateTime.Today.AddDays(5),
                PrizePool = 3000m,
                MaxTeams = 8,
                Status = TournamentStatus.Ongoing
            },
            new()
            {
                Name = "FSKTM Mobile Legends Championship 2026",
                GameTitle = "Mobile Legends",
                Format = "Double Elimination",
                StartDate = DateTime.Today.AddDays(7),
                EndDate = DateTime.Today.AddDays(10),
                PrizePool = 2000m,
                MaxTeams = 16,
                Status = TournamentStatus.Upcoming
            }
        };
        context.Tournaments.AddRange(tournaments);
        context.SaveChanges();

        var matches = new List<Match>
        {
            new() { TournamentId = tournaments[0].Id, TeamAId = teams[0].Id, TeamBId = teams[1].Id, ScoreA = 13, ScoreB = 9, ScheduledAt = DateTime.Now.AddDays(-1), Status = MatchStatus.Completed },
            new() { TournamentId = tournaments[0].Id, TeamAId = teams[0].Id, TeamBId = teams[3].Id, ScoreA = 13, ScoreB = 11, ScheduledAt = DateTime.Now.AddHours(-4), Status = MatchStatus.Completed },
            new() { TournamentId = tournaments[0].Id, TeamAId = teams[1].Id, TeamBId = teams[3].Id, ScoreA = 8, ScoreB = 13, ScheduledAt = DateTime.Now.AddHours(-2), Status = MatchStatus.Completed },
            new() { TournamentId = tournaments[0].Id, TeamAId = teams[2].Id, TeamBId = teams[0].Id, ScoreA = 0, ScoreB = 0, ScheduledAt = DateTime.Now.AddHours(3), Status = MatchStatus.Scheduled }
        };
        context.Matches.AddRange(matches);
        context.SaveChanges();

        var stations = new List<GamingStation>
        {
            new() { StationCode = "PC-A01", Zone = "Main Stage", HardwareSpecs = "RTX 4070 Super / 240Hz / 32GB", Status = StationStatus.Available },
            new() { StationCode = "PC-A02", Zone = "Main Stage", HardwareSpecs = "RTX 4070 Super / 240Hz / 32GB", Status = StationStatus.Available },
            new() { StationCode = "PC-B01", Zone = "Scrim Room B", HardwareSpecs = "RTX 4060 Ti / 165Hz / 16GB", Status = StationStatus.Available },
            new() { StationCode = "PS5-01", Zone = "Console Lounge", HardwareSpecs = "PS5 Pro / 4K 120Hz OLED", Status = StationStatus.Available },
            new() { StationCode = "PC-C03", Zone = "Training Lab", HardwareSpecs = "RTX 4060 / 165Hz / 16GB", Status = StationStatus.Maintenance }
        };
        context.GamingStations.AddRange(stations);
        context.SaveChanges();

        var bookings = new List<StationBooking>
        {
            new()
            {
                GamingStationId = stations[0].Id,
                PlayerId = players[0].Id,
                Purpose = "Valorant Ranked Scrim vs PRP",
                StartTime = DateTime.Today.AddHours(14),
                EndTime = DateTime.Today.AddHours(16),
                Status = BookingStatus.Confirmed,
                BookingCode = "ESP-2026-1001"
            },
            new()
            {
                GamingStationId = stations[1].Id,
                PlayerId = players[1].Id,
                Purpose = "VOD Review & Strategy Prep",
                StartTime = DateTime.Today.AddHours(16),
                EndTime = DateTime.Today.AddHours(18),
                Status = BookingStatus.CheckedIn,
                BookingCode = "ESP-2026-1002"
            },
            new()
            {
                GamingStationId = stations[3].Id,
                PlayerId = players[5].Id,
                Purpose = "EA FC 26 Bracket Warmup",
                StartTime = DateTime.Today.AddDays(1).AddHours(10),
                EndTime = DateTime.Today.AddDays(1).AddHours(12),
                Status = BookingStatus.Confirmed,
                BookingCode = "ESP-2026-1003"
            }
        };
        context.StationBookings.AddRange(bookings);
        context.SaveChanges();

        var gearItems = new List<GearItem>
        {
            new() { Name = "HyperX Cloud III Wireless Headset", Category = "Headset", SerialCode = "GEAR-HD-01", Condition = GearCondition.Excellent, TotalQuantity = 10, AvailableQuantity = 8 },
            new() { Name = "Logitech G Pro X Superlight 2", Category = "Mouse", SerialCode = "GEAR-MS-02", Condition = GearCondition.Excellent, TotalQuantity = 12, AvailableQuantity = 11 },
            new() { Name = "Wooting 60HE+ Keyboard", Category = "Keyboard", SerialCode = "GEAR-KB-03", Condition = GearCondition.Good, TotalQuantity = 6, AvailableQuantity = 6 },
            new() { Name = "Sony DualSense Edge Controller", Category = "Controller", SerialCode = "GEAR-CT-04", Condition = GearCondition.Excellent, TotalQuantity = 4, AvailableQuantity = 4 }
        };
        context.GearItems.AddRange(gearItems);
        context.SaveChanges();

        var loans = new List<GearLoan>
        {
            new() { GearItemId = gearItems[0].Id, PlayerId = players[0].Id, Quantity = 2, BorrowedAt = DateTime.Now.AddHours(-5), DueAt = DateTime.Now.AddDays(2), Status = LoanStatus.Active },
            new() { GearItemId = gearItems[1].Id, PlayerId = players[3].Id, Quantity = 1, BorrowedAt = DateTime.Now.AddDays(-1), DueAt = DateTime.Now.AddDays(1), Status = LoanStatus.Active }
        };
        context.GearLoans.AddRange(loans);
        context.SaveChanges();
    }
}
