# KOSISWA E-Sport Room Booking System — Group 7 (BIE33103 .NET Programming)

Campus E-Sport Room Booking, Tournament & Operations Management System built on **.NET 10** with **ASP.NET Core MVC**, **SQL Server Express (SSMS)**, and **.NET MAUI** — developed for **BIE33103 .NET Programming (Sem 1 2026/2027), FSKTM, UTHM** in alignment with **SDG 9 (Industry, Innovation & Infrastructure)** and **KOSISWA UTHM**.

---

## System Architecture

```text
EsportsArena.sln
├── src/
│   ├── EsportsArena.Shared/   # Shared DTOs, Auth Contracts & Enums (net10.0)
│   ├── EsportsArena.Web/      # ASP.NET Core MVC (.NET 10) + EF Core SQL Server + REST API (/api/*)
│   └── EsportsArena.Mobile/   # .NET MAUI (net10.0-android & net10.0-windows10.0.19041.0)
├── database/
│   └── EsportsArena_SSMS.sql  # SSMS verification & query script (12 tables)
└── docs/
    ├── Group7_Report.docx     # Aligned Group 7 Project Report (Sections 1-7 + Appendix A)
    ├── diagrams/              # Architecture, Use Case, and 12-Table ERD PNGs
    └── screenshots/           # Live application screenshots
```

---

## Modules & Role-Based Access Control (4 Roles)

### 4 System Roles (Quick Demo Login Password: `123456`)
| Role | Demo Account | Responsibilities & Permissions |
|---|---|---|
| **KOSISWA Admin / Organizer** | `meiling@uthm.edu.my` | Full CRUD across Bookings (incl. Check-In), PS4/PC Stations, Games, Maintenance, Shift Approval, Announcements, Players, Teams, Tournaments, Matches & Gear Returns |
| **KOSISWA Worker** | `worker@uthm.edu.my` (`KOSISWA_Worker1`) | Dedicated Worker Portal, submit shift availability, view confirmed booking slots, report & resolve station maintenance |
| **Team Captain** | `aiman@uthm.edu.my` (`VGD_Kuro`) | Dedicated Captain Portal, manage **own team** info & roster (recruit Free Agents, edit roles, remove members), book & manage own scrim slots + QR Pass, borrow gear |
| **Player** | `hafiz@uthm.edu.my` (`VGD_ShroudMY`) | Dedicated Player Portal, edit own profile, book & manage own PS4/PC slots + QR Pass, view Games/Announcements/Standings, borrow gear |

### Core Modules (Aligned with Section 5.0 Report)
1. **5.1 Booking Management** (`BookingsController` / `BookingsPage`): Create, View, Update, Cancel/Delete bookings, **Overlap & Maintenance Validation**, **QR Check-In Pass** (`QRCoder`), and CSV export.
2. **5.2 Stations & Games Management** (`StationsController`, `GamesController`, `MaintenanceController` / `RoomOpsPage`): PS4 (`PS4-01`, `PS4-02`), PS5 & PC Station CRUD; Supported Games CRUD (*EA FC 26, Tekken 8, eFootball, Valorant, MLBB*); Maintenance ticket logging & auto-status toggling.
3. **5.3 Workers & Availability Management** (`WorkersController` / `RoomOpsPage`): Worker roster, Availability Shift Submission (`Pending`), Organizer Schedule Approval (`Approved`/`Rejected`), and Confirmed Booking Slots supervision list.
4. **5.4 Players & Announcements Management** (`PlayersController`, `AnnouncementsController`, `AccountController` / `PlayersPage`, `AnnouncementsPage`): Player CRUD, KOSISWA Notice Board (*Esports Open Day — Ruang Cerita, Kolej Kediaman Perwira, 8:00pm - 11:45pm*), and 4-Role Authentication & RBAC.
5. **5.5 Teams, Tournaments & Gear (Value-Added Modules)** (`TeamsController`, `TournamentsController`, `MatchesController`, `GearController`, `LoansController`): **Team Registration & Admin Approval**, **Tournament Entry Approval & Auto-Arrange Matches**, Captain Roster Management, Auto-Calculated Standings Leaderboard, and Gear Inventory/Loan stock tracking.

---

## Screenshots Preview
### Web Application (ASP.NET Core MVC .NET 10)
![Login and Quick Role Demo](docs/screenshots/01-web-login-roles.png)
![Organizer Command Center](docs/screenshots/02-organizer-dashboard.png)
![Tournament Registration, Approval and Auto-Arrange](docs/screenshots/03-tournament-standings.png)
![Booking QR Pass](docs/screenshots/04-booking-qr-pass.png)
![Workers and Availability Approval](docs/screenshots/05-workers-shifts.png)
![Captain Roster Management](docs/screenshots/12-captain-roster-management.png)

### Mobile Application (.NET MAUI)
| Login & Roles | Command Center | Station Bookings | Teams & Rosters | Room Ops (Games/Maint/Shifts) | Announcements |
|---|---|---|---|---|---|
| ![Mobile Login](docs/screenshots/14-mobile-login.png) | ![Mobile Dashboard](docs/screenshots/15-mobile-dashboard.png) | ![Mobile Bookings](docs/screenshots/16-mobile-bookings.png) | ![Mobile Teams](docs/screenshots/17-mobile-teams.png) | ![Mobile Room Ops](docs/screenshots/19-mobile-room-ops.png) | ![Mobile Announcements](docs/screenshots/20-mobile-announcements.png) |

---

## Setup & Running Locally

### 1. Database (SQL Server Express / SSMS)
Connection string in `src/EsportsArena.Web/appsettings.json`:
```json
"DefaultConnection": "Server=localhost,1433;Database=EsportsArenaDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
```
- `DbInitializer.Initialize()` creates/upgrades all 12 tables in `EsportsArenaDb` automatically on startup.
- Run `database/EsportsArena_SSMS.sql` in **SSMS** to inspect all records.

### 2. Run Web App (Project 1 — ASP.NET Core MVC)
- **Visual Studio (`IIS Express`):** Open `EsportsArena.sln`, set `EsportsArena.Web` as startup, select `IIS Express` (`http://localhost:50210`), and press **F5**.
- **CLI (`http` profile for Mobile / Android Emulator):**
  ```powershell
  dotnet run --project src/EsportsArena.Web/EsportsArena.Web.csproj --launch-profile http
  ```

### 3. Run Mobile App (Project 2 — .NET MAUI)
Ensure `EsportsArena.Web` is running first, then:
- **Windows:**
  ```powershell
  dotnet build src/EsportsArena.Mobile/EsportsArena.Mobile.csproj -t:Run -f net10.0-windows10.0.19041.0
  ```
- **Android Emulator:** Select `EsportsArena.Mobile` → Framework `net10.0-android` → `Pixel 7 - API 36.0` in Visual Studio (`http://10.0.2.2:5021` is pre-configured).
