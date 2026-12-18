# E-S.P.O.R.T.S Arena — Group 7 (BIE33103 .NET Programming)

Campus & Community Esports Management System built on **.NET 10** with **ASP.NET Core MVC**, **SQL Server Express (SSMS)**, and **.NET MAUI** — developed under the **S.P.O.R.T.S** theme for **BIE33103 .NET Programming (Sem 1 2026/2027), FSKTM, UTHM** in alignment with **SDG 9 (Industry, Innovation & Infrastructure)**.

---

## System Architecture

```text
EsportsArena.slnx
├── src/
│   ├── EsportsArena.Shared/   # Shared DTOs, Auth Contracts & Enums (net10.0)
│   ├── EsportsArena.Web/      # ASP.NET Core MVC (.NET 10) + EF Core SQL Server + REST API (/api/*)
│   └── EsportsArena.Mobile/   # .NET MAUI (net10.0-android & net10.0-windows10.0.19041.0)
├── database/
│   └── EsportsArena_SSMS.sql  # SSMS verification & query script
└── docs/
    ├── Group7_Report_Draft_And_Models.md
    └── screenshots/
```

---

## Key Features & Role-Based Access Control

### 1. Sign In & Quick Role Switching
Supports Email or In-Game Name (IGN) authentication, new player/captain registration, and one-click **Quick Role Demo Login** buttons on both Web and Mobile (`Password: 123456` for seeded demo accounts):

| Role | Demo Account | Permissions |
|---|---|---|
| **Organizer** | `Admin_Lynx` (`meiling@uthm.edu.my`) | Full CRUD on Players, Teams, Tournaments, Matches/Scores, Gaming Stations, Bookings (incl. Check-In), Gear & Loans + Analytics Dashboard |
| **Team Captain** | `VGD_Kuro` (`aiman@uthm.edu.my`) | Captain Portal, manage **own team** info & roster (recruit Free Agents, edit member roles, remove members), book & manage own scrim slots + QR Pass, borrow gear |
| **Player** | `VGD_ShroudMY` (`hafiz@uthm.edu.my`) | Player Portal, edit own profile, book & manage own gaming station slots + QR Pass, view tournament standings, borrow gear (Organizer marks returned) |

![Login and Quick Role Demo](docs/screenshots/01-web-login-roles.png)

---

### 2. Organizer Command Center Dashboard
Real-time KPI cards (Players, Teams, Active Tournaments, Open Matches, Available Stations, Active Gear Loans), interactive **Chart.js** breakdowns (*Players by Game Title* & *Station Bookings Breakdown*), live standings, and recent/upcoming fixtures.

![Organizer Dashboard](docs/screenshots/02-organizer-dashboard.png)

---

### 3. Team Captain Portal & Roster Management
Team Captains get a dedicated **Captain Portal** showing their squad roster, scrim QR passes, and tournament leaderboard. Inside **Manage Roster**, Captains can recruit Free Agents, update teammate in-game roles (*IGL, Duelist, Sentinel*, etc.), and remove players from their own team.

![Captain Portal](docs/screenshots/06-captain-portal.png)

![Captain Roster Management](docs/screenshots/07-captain-roster-management.png)

---

### 4. Player Portal
Players view their personal station bookings, QR check-in passes, active gear loans, upcoming matches, and can update their own profile.

![Player Portal](docs/screenshots/08-player-portal.png)

---

### 5. Tournaments, Auto-Calculated Standings & CSV Export
Updating a match score automatically recalculates Wins, Draws, Losses, Score Differential, and Points across the tournament leaderboard, with one-click CSV schedule export.

![Tournament Standings and Fixtures](docs/screenshots/03-tournament-standings.png)

---

### 6. Gaming Station Bookings, Overlap Prevention & QR Check-In Pass
Time-slot reservations validate against existing confirmed bookings to prevent double-booking conflicts and generate a printable **QR Check-In Pass** using `QRCoder`.

![Booking QR Check-In Pass](docs/screenshots/04-booking-qr-pass.png)

---

### 7. Esports Gear Inventory & Loan Tracking
Tracks headsets, mice, keyboards, and controllers (`Available / Total`). Issuing or returning a loan automatically deducts or restores available stock.

![Esports Gear Inventory](docs/screenshots/05-gear-inventory.png)

---

## .NET MAUI Mobile App (`EsportsArena.Mobile`)
Replicates the web platform on **Windows** and **Android** (`net10.0-android`) using Shell flyout navigation and `ArenaApiClient` connected to `EsportsArena.Web`'s `/api/*` endpoints:
- Role-aware Login (`LoginPage`) with Quick Demo buttons for Organizer, Captain, and Player
- Live Command Center metrics (`MainPage`)
- Full CRUD modules (`PlayersPage`, `TeamsPage` with Roster Management, `TournamentsPage` with Live Leaderboard, `BookingsPage` with Conflict Check & Arena Pass, `GearPage`)

---

## Setup & Running Locally

### 1. Database (SQL Server Express / SSMS)
Connection string in `src/EsportsArena.Web/appsettings.json`:
```json
"DefaultConnection": "Server=localhost,1433;Database=EsportsArenaDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
```
- On first launch, `DbInitializer.Initialize()` creates `EsportsArenaDb` and seeds demo records automatically.
- Open **SQL Server Management Studio (SSMS)** and run `database/EsportsArena_SSMS.sql` to inspect all tables.

### 2. Run Web App (Project 1 — ASP.NET Core MVC)
- **Visual Studio (IIS Express):** Open `EsportsArena.slnx`, set `EsportsArena.Web` as startup, select **`IIS Express`** (`http://localhost:50210`), and press **F5**.
- **CLI (`http` profile for Mobile / Android Emulator):**
  ```powershell
  dotnet run --project src/EsportsArena.Web/EsportsArena.Web.csproj --launch-profile http
  ```
- **Local IIS:** `src/EsportsArena.Web/web.config` is pre-configured for `AspNetCoreModuleV2` in-process hosting.

### 3. Run Mobile App (Project 2 — .NET MAUI)
Ensure `EsportsArena.Web` is running first, then:
- **Windows:**
  ```powershell
  dotnet build src/EsportsArena.Mobile/EsportsArena.Mobile.csproj -t:Run -f net10.0-windows10.0.19041.0
  ```
  *(Use `http://localhost:50210` in the API URL field if running Web on IIS Express, or `http://localhost:5021` for the `http` profile.)*
- **Android Emulator:** Target `net10.0-android` in Visual Studio (`http://10.0.2.2:5021` is configured automatically).

### Keeping local builds small

- For web work, run the web project above. Building the entire solution also generates MAUI runtimes, Android packages and intermediate files for multiple CPU architectures.
- On Windows, MAUI builds Android and Windows by default. Select a single platform with `-f`, for example `dotnet build src/EsportsArena.Mobile -f net10.0-android`. Apple targets are enabled on macOS. To include them on Windows with the appropriate workloads, pass `-p:IncludeAppleTargets=true`.
- Windows web Debug builds copy native dependencies for the local SDK architecture. Release stays portable by default. Let `dotnet build` restore packages when switching configurations.
- To reclaim space, close Visual Studio and stop the app, then remove the `bin` and `obj` directories inside each of the three projects under `src`. Save any APKs or other build outputs you need first. The next build recreates the directories. Git already ignores them.
