-- ============================================================================
-- KOSISWA E-Sport Room Booking System (Group 7 - BIE33103 .NET Programming)
-- Reference SQL Server Script for SQL Server Management Studio (SSMS)
-- Note: EF Core DbInitializer also creates & seeds EsportsArenaDb automatically.
-- ============================================================================

IF DB_ID('EsportsArenaDb') IS NULL
BEGIN
    CREATE DATABASE EsportsArenaDb;
END
GO

USE EsportsArenaDb;
GO

-- Quick verification queries for SSMS Demo / Screenshots:
SELECT 'Teams' AS TableName, COUNT(*) AS TotalRows FROM dbo.Teams
UNION ALL
SELECT 'Players', COUNT(*) FROM dbo.Players
UNION ALL
SELECT 'Tournaments', COUNT(*) FROM dbo.Tournaments
UNION ALL
SELECT 'Matches', COUNT(*) FROM dbo.Matches
UNION ALL
SELECT 'GamingStations', COUNT(*) FROM dbo.GamingStations
UNION ALL
SELECT 'StationBookings', COUNT(*) FROM dbo.StationBookings
UNION ALL
SELECT 'GearItems', COUNT(*) FROM dbo.GearItems
UNION ALL
SELECT 'GearLoans', COUNT(*) FROM dbo.GearLoans
UNION ALL
SELECT 'Games', COUNT(*) FROM dbo.Games
UNION ALL
SELECT 'MaintenanceLogs', COUNT(*) FROM dbo.MaintenanceLogs
UNION ALL
SELECT 'WorkerShifts', COUNT(*) FROM dbo.WorkerShifts
UNION ALL
SELECT 'Announcements', COUNT(*) FROM dbo.Announcements
UNION ALL
SELECT 'TournamentRegistrations', COUNT(*) FROM dbo.TournamentRegistrations;
GO

SELECT TOP 20 * FROM dbo.Players;
SELECT TOP 20 * FROM dbo.GamingStations;
SELECT TOP 20 * FROM dbo.StationBookings;
SELECT TOP 20 * FROM dbo.Games;
SELECT TOP 20 * FROM dbo.MaintenanceLogs;
SELECT TOP 20 * FROM dbo.WorkerShifts;
SELECT TOP 20 * FROM dbo.Announcements;
GO
