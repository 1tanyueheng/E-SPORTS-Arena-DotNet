using EsportsArena.Shared;
using EsportsArena.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EsportsArena.Web.Data;

public static class DbInitializer
{
    public static void Initialize(AppDbContext context)
    {
        context.Database.EnsureCreated();

        // Idempotent schema upgrades for existing EsportsArenaDb instances
        context.Database.ExecuteSqlRaw(@"
            IF COL_LENGTH('dbo.Players', 'Password') IS NULL
            BEGIN
                ALTER TABLE dbo.Players
                ADD [Password] nvarchar(100) NOT NULL
                CONSTRAINT DF_Players_Password DEFAULT '123456';
            END

            IF OBJECT_ID('dbo.Games', 'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[Games] (
                    [Id] int NOT NULL IDENTITY(1,1) PRIMARY KEY,
                    [Title] nvarchar(100) NOT NULL,
                    [Genre] nvarchar(50) NOT NULL,
                    [Platform] nvarchar(30) NOT NULL,
                    [MaxPlayersPerStation] int NOT NULL,
                    [IsAvailable] bit NOT NULL
                );
            END

            IF OBJECT_ID('dbo.MaintenanceLogs', 'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[MaintenanceLogs] (
                    [Id] int NOT NULL IDENTITY(1,1) PRIMARY KEY,
                    [GamingStationId] int NOT NULL,
                    [IssueDescription] nvarchar(200) NOT NULL,
                    [ReportedAt] datetime2 NOT NULL,
                    [ResolvedAt] datetime2 NULL,
                    [Status] int NOT NULL,
                    CONSTRAINT [FK_MaintenanceLogs_GamingStations] FOREIGN KEY ([GamingStationId]) REFERENCES [dbo].[GamingStations]([Id]) ON DELETE CASCADE
                );
            END

            IF OBJECT_ID('dbo.WorkerShifts', 'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[WorkerShifts] (
                    [Id] int NOT NULL IDENTITY(1,1) PRIMARY KEY,
                    [WorkerId] int NOT NULL,
                    [ShiftDate] datetime2 NOT NULL,
                    [StartTime] time NOT NULL,
                    [EndTime] time NOT NULL,
                    [Notes] nvarchar(150) NOT NULL,
                    [ApprovalStatus] int NOT NULL,
                    CONSTRAINT [FK_WorkerShifts_Players] FOREIGN KEY ([WorkerId]) REFERENCES [dbo].[Players]([Id]) ON DELETE CASCADE
                );
            END

            IF COL_LENGTH('dbo.Teams', 'ApprovalStatus') IS NULL
            BEGIN
                ALTER TABLE dbo.Teams
                ADD [ApprovalStatus] int NOT NULL
                CONSTRAINT DF_Teams_ApprovalStatus DEFAULT 1;
            END

            IF OBJECT_ID('dbo.TournamentRegistrations', 'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[TournamentRegistrations] (
                    [Id] int NOT NULL IDENTITY(1,1) PRIMARY KEY,
                    [TournamentId] int NOT NULL,
                    [TeamId] int NOT NULL,
                    [RegisteredAt] datetime2 NOT NULL,
                    [Status] int NOT NULL,
                    [Notes] nvarchar(150) NULL,
                    CONSTRAINT [FK_TournamentRegistrations_Tournaments] FOREIGN KEY ([TournamentId]) REFERENCES [dbo].[Tournaments]([Id]) ON DELETE CASCADE,
                    CONSTRAINT [FK_TournamentRegistrations_Teams] FOREIGN KEY ([TeamId]) REFERENCES [dbo].[Teams]([Id]) ON DELETE CASCADE
                );
                CREATE UNIQUE INDEX [IX_TournamentRegistrations_TournamentId_TeamId] ON [dbo].[TournamentRegistrations] ([TournamentId], [TeamId]);
            END

            IF OBJECT_ID('dbo.Announcements', 'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[Announcements] (
                    [Id] int NOT NULL IDENTITY(1,1) PRIMARY KEY,
                    [Title] nvarchar(120) NOT NULL,
                    [Message] nvarchar(600) NOT NULL,
                    [Category] nvarchar(40) NOT NULL,
                    [PostedAt] datetime2 NOT NULL,
                    [PostedBy] nvarchar(80) NOT NULL,
                    [IsPinned] bit NOT NULL
                );
            END");

        if (!context.Teams.Any())
        {
            var teams = new List<Team>
            {
                new() { Name = "UTHM Vanguard", Tag = "VGD", GameTitle = "Valorant", CaptainName = "Aiman Hakim", CoachName = "Coach Faris", CreatedAt = DateTime.UtcNow.AddDays(-30) },
                new() { Name = "Parit Raja Phantoms", Tag = "PRP", GameTitle = "Valorant", CaptainName = "Wei Jie Tan", CoachName = "Coach Nadia", CreatedAt = DateTime.UtcNow.AddDays(-25) },
                new() { Name = "Johor CyberTitans", Tag = "JCT", GameTitle = "Mobile Legends", CaptainName = "Siti NurAisyah", CoachName = "Coach Syafiq", CreatedAt = DateTime.UtcNow.AddDays(-20) },
                new() { Name = "Perwira PS4 Strikers", Tag = "PWS", GameTitle = "EA FC 26", CaptainName = "Arvind Kumar", CoachName = "Coach Daniel", CreatedAt = DateTime.UtcNow.AddDays(-14) }
            };
            context.Teams.AddRange(teams);
            context.SaveChanges();

            var players = new List<Player>
            {
                new() { FullName = "Aiman Hakim", InGameName = "VGD_Kuro", Email = "aiman@uthm.edu.my", PrimaryGame = "Valorant", RankTier = "Immortal 2", InGameRole = "Duelist", Role = UserRole.Captain, TeamId = teams[0].Id, IsActive = true },
                new() { FullName = "Wei Jie Tan", InGameName = "PRP_WJT", Email = "weijie@uthm.edu.my", PrimaryGame = "Valorant", RankTier = "Ascendant 3", InGameRole = "Controller", Role = UserRole.Captain, TeamId = teams[1].Id, IsActive = true },
                new() { FullName = "Siti NurAisyah", InGameName = "JCT_Aura", Email = "aisyah@uthm.edu.my", PrimaryGame = "Mobile Legends", RankTier = "Mythical Glory", InGameRole = "Mid Laner", Role = UserRole.Captain, TeamId = teams[2].Id, IsActive = true },
                new() { FullName = "Arvind Kumar", InGameName = "PWS_Vortex", Email = "arvind@uthm.edu.my", PrimaryGame = "EA FC 26", RankTier = "Division 1", InGameRole = "Striker", Role = UserRole.Captain, TeamId = teams[3].Id, IsActive = true },
                new() { FullName = "Hafizuddin Zulkifli", InGameName = "VGD_ShroudMY", Email = "hafiz@uthm.edu.my", PrimaryGame = "Valorant", RankTier = "Diamond 3", InGameRole = "Sentinel", Role = UserRole.Player, TeamId = teams[0].Id, IsActive = true },
                new() { FullName = "Mei Ling Chong", InGameName = "KOSISWA_Admin", Email = "meiling@uthm.edu.my", PrimaryGame = "EA FC 26", RankTier = "Organizer", InGameRole = "KOSISWA Admin", Role = UserRole.Organizer, TeamId = null, IsActive = true }
            };
            context.Players.AddRange(players);
            context.SaveChanges();

            var tournaments = new List<Tournament>
            {
                new()
                {
                    Name = "KOSISWA Esports Open Day — PS4 & Arena Cup",
                    GameTitle = "EA FC 26",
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
                new() { StationCode = "PS4-01", Zone = "KOSISWA Room (Perwira)", HardwareSpecs = "PS4 Pro / 2x DualShock 4 / 1080p Monitor", Status = StationStatus.Available },
                new() { StationCode = "PS4-02", Zone = "KOSISWA Room (Perwira)", HardwareSpecs = "PS4 Slim / 2x DualShock 4 / 1080p Monitor", Status = StationStatus.Available },
                new() { StationCode = "PS5-01", Zone = "Console Lounge", HardwareSpecs = "PS5 Pro / 4K 120Hz OLED", Status = StationStatus.Available },
                new() { StationCode = "PC-A01", Zone = "Main Stage", HardwareSpecs = "RTX 4070 Super / 240Hz / 32GB", Status = StationStatus.Available },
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
                    Purpose = "PS4 Tournament Warmup",
                    StartTime = DateTime.Today.AddHours(20),
                    EndTime = DateTime.Today.AddHours(22),
                    Status = BookingStatus.Confirmed,
                    BookingCode = "KSW-2026-1001"
                },
                new()
                {
                    GamingStationId = stations[1].Id,
                    PlayerId = players[1].Id,
                    Purpose = "Free Play — EA FC 26",
                    StartTime = DateTime.Today.AddHours(20),
                    EndTime = DateTime.Today.AddHours(21).AddMinutes(30),
                    Status = BookingStatus.CheckedIn,
                    BookingCode = "KSW-2026-1002"
                },
                new()
                {
                    GamingStationId = stations[2].Id,
                    PlayerId = players[4].Id,
                    Purpose = "Training Session",
                    StartTime = DateTime.Today.AddDays(1).AddHours(20),
                    EndTime = DateTime.Today.AddDays(1).AddHours(22),
                    Status = BookingStatus.Confirmed,
                    BookingCode = "KSW-2026-1003"
                }
            };
            context.StationBookings.AddRange(bookings);
            context.SaveChanges();

            var gearItems = new List<GearItem>
            {
                new() { Name = "Sony DualShock 4 Controller (PS4)", Category = "Controller", SerialCode = "GEAR-PS4-01", Condition = GearCondition.Excellent, TotalQuantity = 8, AvailableQuantity = 7 },
                new() { Name = "HyperX Cloud III Wireless Headset", Category = "Headset", SerialCode = "GEAR-HD-01", Condition = GearCondition.Excellent, TotalQuantity = 10, AvailableQuantity = 8 },
                new() { Name = "Logitech G Pro X Superlight 2", Category = "Mouse", SerialCode = "GEAR-MS-02", Condition = GearCondition.Excellent, TotalQuantity = 12, AvailableQuantity = 11 },
                new() { Name = "Wooting 60HE+ Keyboard", Category = "Keyboard", SerialCode = "GEAR-KB-03", Condition = GearCondition.Good, TotalQuantity = 6, AvailableQuantity = 6 }
            };
            context.GearItems.AddRange(gearItems);
            context.SaveChanges();

            var loans = new List<GearLoan>
            {
                new() { GearItemId = gearItems[0].Id, PlayerId = players[4].Id, Quantity = 1, BorrowedAt = DateTime.Now.AddHours(-3), DueAt = DateTime.Now.AddDays(1), Status = LoanStatus.Active },
                new() { GearItemId = gearItems[1].Id, PlayerId = players[0].Id, Quantity = 2, BorrowedAt = DateTime.Now.AddHours(-5), DueAt = DateTime.Now.AddDays(2), Status = LoanStatus.Active }
            };
            context.GearLoans.AddRange(loans);
            context.SaveChanges();
        }

        // Seed KOSISWA Worker user if not present yet
        if (!context.Players.Any(p => p.Role == UserRole.Worker))
        {
            context.Players.Add(new Player
            {
                FullName = "Nurul Izzah (KOSISWA Crew)",
                InGameName = "KOSISWA_Worker1",
                Email = "worker@uthm.edu.my",
                PrimaryGame = "EA FC 26",
                RankTier = "Room Marshal",
                InGameRole = "Station Attendant",
                Password = "123456",
                Role = UserRole.Worker,
                IsActive = true
            });
            context.SaveChanges();
        }

        // Ensure PS4 stations exist on upgraded DBs
        if (!context.GamingStations.Any(s => s.StationCode.StartsWith("PS4")))
        {
            context.GamingStations.AddRange(
                new GamingStation { StationCode = "PS4-01", Zone = "KOSISWA Room (Perwira)", HardwareSpecs = "PS4 Pro / 2x DualShock 4 / 1080p Monitor", Status = StationStatus.Available },
                new GamingStation { StationCode = "PS4-02", Zone = "KOSISWA Room (Perwira)", HardwareSpecs = "PS4 Slim / 2x DualShock 4 / 1080p Monitor", Status = StationStatus.Available }
            );
            context.SaveChanges();
        }

        if (!context.Games.Any())
        {
            context.Games.AddRange(
                new Game { Title = "EA FC 26 (FIFA)", Genre = "Sports", Platform = "PS4 / PS5", MaxPlayersPerStation = 2, IsAvailable = true },
                new Game { Title = "Tekken 8", Genre = "Fighting", Platform = "PS4 / PS5", MaxPlayersPerStation = 2, IsAvailable = true },
                new Game { Title = "eFootball 2026", Genre = "Sports", Platform = "PS4", MaxPlayersPerStation = 2, IsAvailable = true },
                new Game { Title = "Valorant", Genre = "Tactical FPS", Platform = "PC", MaxPlayersPerStation = 1, IsAvailable = true },
                new Game { Title = "Mobile Legends: Bang Bang", Genre = "MOBA", Platform = "Mobile", MaxPlayersPerStation = 5, IsAvailable = true }
            );
            context.SaveChanges();
        }

        if (!context.MaintenanceLogs.Any())
        {
            var maintStation = context.GamingStations.FirstOrDefault(s => s.Status == StationStatus.Maintenance)
                               ?? context.GamingStations.FirstOrDefault();
            if (maintStation != null)
            {
                context.MaintenanceLogs.Add(new MaintenanceLog
                {
                    GamingStationId = maintStation.Id,
                    IssueDescription = "HDMI port & controller stick drift inspection",
                    ReportedAt = DateTime.Now.AddDays(-1),
                    Status = MaintenanceStatus.InProgress
                });
                context.SaveChanges();
            }
        }

        if (!context.WorkerShifts.Any())
        {
            var worker = context.Players.FirstOrDefault(p => p.Role == UserRole.Worker);
            if (worker != null)
            {
                context.WorkerShifts.AddRange(
                    new WorkerShift
                    {
                        WorkerId = worker.Id,
                        ShiftDate = DateTime.Today,
                        StartTime = new TimeSpan(20, 0, 0),
                        EndTime = new TimeSpan(23, 45, 0),
                        Notes = "Esports Open Day — Ruang Cerita, Kolej Kediaman Perwira",
                        ApprovalStatus = ShiftApprovalStatus.Approved
                    },
                    new WorkerShift
                    {
                        WorkerId = worker.Id,
                        ShiftDate = DateTime.Today.AddDays(1),
                        StartTime = new TimeSpan(20, 0, 0),
                        EndTime = new TimeSpan(23, 45, 0),
                        Notes = "Evening Free Play & PS4 Station Supervision",
                        ApprovalStatus = ShiftApprovalStatus.Pending
                    }
                );
                context.SaveChanges();
            }
        }

        if (!context.Announcements.Any())
        {
            context.Announcements.AddRange(
                new Announcement
                {
                    Title = "ESPORTS OPEN DAY KINI KEMBALI! (KOSISWA UTHM)",
                    Message = "Lokasi: Ruang Cerita, Kolej Kediaman Perwira | Masa: 8.00pm - 11.45pm. Pendaftaran PS4 Tournament & Free Play dibuka untuk semua warga UTHM!",
                    Category = "Event",
                    PostedAt = DateTime.Now.AddHours(-6),
                    PostedBy = "KOSISWA_Admin",
                    IsPinned = true
                },
                new Announcement
                {
                    Title = "Station Maintenance Notice (PC-C03)",
                    Message = "Station PC-C03 is temporarily under maintenance. Please book PS4-01, PS4-02, PS5-01, or PC-A01.",
                    Category = "Maintenance",
                    PostedAt = DateTime.Now.AddDays(-1),
                    PostedBy = "KOSISWA_Admin",
                    IsPinned = false
                }
            );
            context.SaveChanges();
        }

        if (!context.TournamentRegistrations.Any())
        {
            var firstT = context.Tournaments.OrderBy(t => t.Id).FirstOrDefault();
            var allTeams = context.Teams.OrderBy(t => t.Id).ToList();
            if (firstT != null && allTeams.Count >= 4)
            {
                context.TournamentRegistrations.AddRange(
                    new TournamentRegistration { TournamentId = firstT.Id, TeamId = allTeams[0].Id, RegisteredAt = DateTime.Now.AddDays(-3), Status = ApprovalStatus.Approved, Notes = "Registered by Captain VGD_Kuro" },
                    new TournamentRegistration { TournamentId = firstT.Id, TeamId = allTeams[1].Id, RegisteredAt = DateTime.Now.AddDays(-3), Status = ApprovalStatus.Approved, Notes = "Registered by Captain PRP_WJT" },
                    new TournamentRegistration { TournamentId = firstT.Id, TeamId = allTeams[3].Id, RegisteredAt = DateTime.Now.AddDays(-2), Status = ApprovalStatus.Approved, Notes = "Registered by Captain PWS_Vortex" },
                    new TournamentRegistration { TournamentId = firstT.Id, TeamId = allTeams[2].Id, RegisteredAt = DateTime.Now.AddHours(-4), Status = ApprovalStatus.Pending, Notes = "Awaiting KOSISWA Admin approval" }
                );
                context.SaveChanges();
            }
        }
    }
}
