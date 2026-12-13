# HabitTracker

Personal habit & goal tracker built with ASP.NET Core MVC (.NET 8), EF Core (Code-First) and SQL Server.

## Solution structure
- `HabitTracker.Data` – entities, DbContext (Identity), migrations
- `HabitTracker.Services` – business logic (IHabitService, ICategoryService, IUserHabitService, ICheckInService, StreakCalculator), DTOs
- `HabitTracker.Web` – ASP.NET Core MVC UI + JSON API (`/api/auth/*`, `/api/me/*`)
- `HabitTracker.Tests` – xUnit tests (streak logic, services over SQLite in-memory)

## Run
```bash
dotnet tool install --global dotnet-ef        # once
dotnet ef migrations add Stage2_IdentityCheckIns -p HabitTracker.Data -s HabitTracker.Web
dotnet run --project HabitTracker.Web
dotnet test
```
Default connection string uses SQL Server LocalDB (see `appsettings.json`).
If you already created `InitialCreate` earlier, the command above adds only the new tables (Identity, UserHabits, CheckIns).

## API (stage 2)
Sign up / sign in with the built-in Identity endpoints, then send the `accessToken` as `Authorization: Bearer ...`.
Ready-made requests are in `HabitTracker.Web/HabitTracker.http`.

| Method | Route | Description |
|---|---|---|
| POST | `/api/auth/register`, `/api/auth/login` | Identity API endpoints (add `?useCookies=true` for cookie auth) |
| GET | `/api/me/summary` | Active habits, done this period, check-ins today, best current streak |
| GET | `/api/me/habits` | My habits with current/longest streak |
| POST | `/api/me/habits` | Track a catalog habit `{ "habitId": 1 }` |
| GET | `/api/me/habits/{id}` | Details: streaks, completion rate, last 14 check-ins |
| DELETE | `/api/me/habits/{id}` | Stop tracking (history is kept) |
| POST | `/api/me/habits/{id}/checkins` | Check in `{ "date": "2026-12-12", "note": "..." }` (date optional = today) |
| DELETE | `/api/me/habits/{id}/checkins?date=` | Undo the last check-in of the day (default today) |

Streak rules: a period is a day (Daily) or a Monday–Sunday week (Weekly) and is done when check-ins >= `TargetPerPeriod`.
The current, not yet finished period does not break a streak. Daily habits accept up to `TargetPerPeriod` check-ins per day; weekly ones one per day.
"Today" is the server's local date.

## Roadmap
1. MVP catalog (done) 2. Identity + check-ins + streaks (done, API only) 3. Admin panel 4. Email reminders / integrations 5. WPF desktop module
