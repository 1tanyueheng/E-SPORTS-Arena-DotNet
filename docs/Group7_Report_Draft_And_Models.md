# E-S.P.O.R.T.S Arena — Group 7 Report Starter & Structural Models

> **Course:** BIE33103 .NET Programming (Sem 1 2026/2027), FSKTM, UTHM  
> **Project Theme:** S.P.O.R.T.S (Esports Arena Management System)  
> **Group:** Group 7 (5 Members)  
> **Deliverables:** `Group7_Report.pdf`, `Group7_Slides.pptx`, `Group7_Video.mp4`, `Group7_Source.zip`

---

## 1. Report Outline Checklist (Per Project Instructions)
- **a. Cover Page:** Project title (*E-S.P.O.R.T.S Arena*), Group 7 (per AUTHOR), 5 team members' names, Matric Numbers, Section.
- **b. Introduction:** Rise of campus/community esports under the S.P.O.R.T.S theme and alignment with **SDG 9 (Industry, Innovation & Infrastructure)**.
- **c. Problem Statement:**
  1. Manual tournament registration and match tracking in spreadsheets/chat apps cause score disputes and delayed standings.
  2. Gaming arena PCs/consoles suffer double-bookings without centralized time-slot conflict validation.
  3. Esports peripherals (headsets, mice, keyboards) lack loan/return accountability.
- **d. Project Objectives:**
  1. Design and develop an ASP.NET Core MVC (.NET 10) web application backed by SQL Server with at least 4 full CRUD modules running on IIS localhost.
  2. Replicate core modules into a .NET MAUI mobile application connected via REST API with full CRUD support.
  3. Automate tournament standings calculation, double-booking prevention, and QR check-in pass generation.
- **e. Proposed System Modules & Structural Models (Cognitive C3 & C4):**

### 5 Core Modules
1. **Player & Gamer Profile Management** (`PlayersController` / `PlayersPage`) — CRUD + search & game filter.
2. **Esports Team & Roster Management** (`TeamsController` / `TeamsPage`) — CRUD + captain/coach & roster view.
3. **Tournament, Match Fixtures & Auto-Standings** (`TournamentsController`, `MatchesController` / `TournamentsPage`) — CRUD + automatic W/D/L & points leaderboard + CSV export.
4. **Gaming Stations, Scrim Bookings & QR Pass** (`StationsController`, `BookingsController` / `BookingsPage`) — CRUD + time-overlap conflict guard + QR SVG check-in pass + CSV export.
5. **Esports Gear Inventory & Loan Tracking** (`GearController`, `LoansController` / `GearPage`) — CRUD + automatic stock deduction/restoration on borrow/return.

---

## 2. Structural Models (Cognitive C4)

### System Architecture Diagram
```mermaid
flowchart LR
    WebBrowser[Web Browser] -->|HTTP MVC Views| WebApp[EsportsArena.Web<br/>ASP.NET Core MVC .NET 10<br/>IIS Express / Local IIS]
    MauiApp[EsportsArena.Mobile<br/>.NET MAUI Windows & Android] -->|JSON REST API /api/*| WebApp
    WebApp -->|EF Core 10| SqlServer[(SQL Server Express<br/>EsportsArenaDb)]
```

### Entity Relationship Diagram (ERD)
```mermaid
erDiagram
    TEAM ||--o{ PLAYER : has
    TEAM ||--o{ MATCH : plays_home
    TEAM ||--o{ MATCH : plays_away
    TOURNAMENT ||--o{ MATCH : contains
    GAMING_STATION ||--o{ STATION_BOOKING : reserved_in
    PLAYER ||--o{ STATION_BOOKING : books
    GEAR_ITEM ||--o{ GEAR_LOAN : loaned_in
    PLAYER ||--o{ GEAR_LOAN : borrows

    TEAM {
        int Id PK
        string Name
        string Tag UK
        string GameTitle
        string CaptainName
        string CoachName
    }
    PLAYER {
        int Id PK
        string FullName
        string InGameName
        string Email UK
        string PrimaryGame
        string RankTier
        string InGameRole
        int TeamId FK
    }
    TOURNAMENT {
        int Id PK
        string Name
        string GameTitle
        string Format
        datetime StartDate
        datetime EndDate
        decimal PrizePool
        int Status
    }
    MATCH {
        int Id PK
        int TournamentId FK
        int TeamAId FK
        int TeamBId FK
        int ScoreA
        int ScoreB
        datetime ScheduledAt
        int Status
    }
    GAMING_STATION {
        int Id PK
        string StationCode UK
        string Zone
        string HardwareSpecs
        int Status
    }
    STATION_BOOKING {
        int Id PK
        int GamingStationId FK
        int PlayerId FK
        string Purpose
        datetime StartTime
        datetime EndTime
        string BookingCode
        int Status
    }
    GEAR_ITEM {
        int Id PK
        string Name
        string Category
        string SerialCode UK
        int TotalQuantity
        int AvailableQuantity
    }
    GEAR_LOAN {
        int Id PK
        int GearItemId FK
        int PlayerId FK
        int Quantity
        datetime BorrowedAt
        datetime DueAt
        datetime ReturnedAt
        int Status
    }
```

### Use Case Overview
- **Organizer / Admin:** Manage Tournaments, Match Scores, Gaming Stations, Gear Inventory & Loans, View Analytics Dashboard.
- **Team Captain:** Create/Update Team Roster, Schedule Scrim Bookings, Export Match Schedules, View QR Check-In Pass.
- **Player:** Register/Update Profile, Check Live Standings, Book Available Stations, Borrow/Return Gear.
