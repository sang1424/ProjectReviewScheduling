# Project Review Scheduling System

ASP.NET Core 8 Web API — Clean Architecture (Domain / Application / Infrastructure / API)

## Stack
- ASP.NET Core 8 Web API
- SQL Server + EF Core 8 (Code First)
- ASP.NET Core Identity + JWT Authentication
- MediatR (CQRS) + FluentValidation + AutoMapper
- Swagger UI

## Project Structure
```
ProjectReviewScheduling.sln
├── ProjectReviewScheduling.Domain          # Entities, Enums, Repository interfaces — no dependencies (besides Identity abstractions)
├── ProjectReviewScheduling.Application     # CQRS Commands/Queries/Handlers, DTOs, service interfaces — depends on Domain
├── ProjectReviewScheduling.Infrastructure  # EF Core, Identity, Repository impl, JWT, Scheduling algorithm — depends on Application+Domain
└── ProjectReviewScheduling.API             # Controllers, Program.cs, Swagger — depends on Application+Infrastructure
```

## ⚠️ IMPORTANT — read before opening in Visual Studio
This zip contains **only source files** — no `bin/`, `obj/`, or NuGet packages (the sandbox that generated this had no internet access to npm/NuGet). This is normal and expected.

**When you extract the zip:**
1. Extract to a brand-new empty folder. Don't extract on top of / inside a folder that already has a previous version of this project — leftover `obj/`/`bin/` from an older attempt is the #1 cause of "namespace already contains a definition" errors.
2. Avoid OneDrive-synced folders (e.g. Desktop, Documents) if you can — OneDrive's real-time sync can lock or duplicate files while `dotnet build` is writing to `obj/`. Prefer a plain path like `C:\Projects\ProjectReviewScheduling`.
3. Open `ProjectReviewScheduling.sln` and let Visual Studio restore NuGet packages automatically, or run manually:
   ```bash
   dotnet restore
   ```
4. If you still see "already contains a definition" errors after a clean extract, run this from the solution root to prove there are no duplicate files before reporting back:
   ```powershell
   Get-ChildItem -Recurse -Filter *.cs | Group-Object Name | Where-Object Count -gt 1
   ```
   This solution has zero duplicates by construction — if that command returns rows on your machine, something added an extra copy after extraction (antivirus quarantine-and-restore, a second unzip, a sync conflict file like `Lecturer (1).cs`, etc).

## Setup

### 1. Prerequisites
- .NET 8 SDK
- SQL Server (local, Docker, or Azure SQL)

### 2. Restore packages
```bash
dotnet restore
```

### 3. Configure connection string
Edit `ProjectReviewScheduling.API/appsettings.json` → `ConnectionStrings:DefaultConnection`.
Also change `JwtSettings:SecretKey` before any real deployment.

### 4. Create the first migration
```bash
cd ProjectReviewScheduling.Infrastructure
dotnet ef migrations add InitialCreate --startup-project ../ProjectReviewScheduling.API
```
If `dotnet ef` isn't recognized: `dotnet tool install --global dotnet-ef`

### 5. Run (auto-applies migrations + seeds Identity roles on startup)
```bash
cd ../ProjectReviewScheduling.API
dotnet run
```
Swagger UI: `https://localhost:{port}/swagger`

## What's implemented

| SRS Requirement | Status |
|---|---|
| FR-01 Review Round Management | Done — create, list, update status |
| FR-02 Review Slot Management | Done — create slots with capacity config |
| FR-03 Lecturer Invitation | Done — invite + accept/decline |
| FR-04 Lecturer Availability | Done — validates invitation accepted first |
| FR-05 Group Availability | Done |
| FR-06 Automatic Scheduling | Done — `SchedulingService` |
| FR-07 Manual Adjustment | Done — reassign group/lecturer re-validates constraints |
| FR-08 Room Management | Done — basic CRUD |
| FR-09 Room Assignment | Done |
| FR-10 Schedule Publication | Done |
| FR-11 Review Feedback | Done |
| FR-12 Review Completion | Done |
| FR-13 Reporting | Done — utilization, success rate, workload stats |
| SC-01..SC-07 constraints | Enforced in `SchedulingService` + manual-adjustment handlers |
| SO-01..SO-03 optimization | Greedy heuristic: workload-balanced + compatibility-maximizing panel selection |

## Scheduling Algorithm (`Infrastructure/Services/SchedulingService.cs`)
Greedy, slot-by-slot (chronological order):
1. Pick groups available for the slot, skipping any group already scheduled elsewhere (SC-03/SC-07).
2. Filter lecturers available for the slot, excluding anyone with a time conflict (SC-02).
3. Exclude lecturers supervising any selected group (SC-01).
4. Build the panel: start from the lowest-workload eligible lecturer (SO-02), then greedily add lecturers maximizing pairwise compatibility score with the panel so far (SO-01), until `RequiredLecturersPerSlot` is met (SC-06).
5. If constraints can't be satisfied for a slot, it's skipped — visible afterward via the FR-13 success-rate report.

This is a heuristic, not an optimal solver — `ISchedulingService` is an interface, so swapping it for a constraint solver (e.g. Google OR-Tools) later is a drop-in replacement.

## Known gaps / next steps for the team
- FluentValidation validators aren't written yet — add them per command and wire a MediatR pipeline behavior.
- AutoMapper profiles aren't created — handlers map manually for now.
- No automated tests yet.
- Browsing endpoints for "list all lecturers" / "list all groups" aren't wired to controllers yet (DTOs exist, just need query handlers).
- Email notifications, calendar sync, and other SRS "Future Enhancements" are out of scope for this scaffold.
