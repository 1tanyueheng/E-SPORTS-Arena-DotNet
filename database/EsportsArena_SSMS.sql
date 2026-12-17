-- ============================================================================
-- E-S.P.O.R.T.S Arena (Group 7 - BIE33103 .NET Programming Sem 1 2026/2027)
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
SELECT 'GearLoans', COUNT(*) FROM dbo.GearLoans;
GO

SELECT TOP 20 * FROM dbo.Players;
SELECT TOP 20 * FROM dbo.Teams;
SELECT TOP 20 * FROM dbo.Tournaments;
SELECT TOP 20 * FROM dbo.Matches;
SELECT TOP 20 * FROM dbo.StationBookings;
SELECT TOP 20 * FROM dbo.GearItems;
GO
