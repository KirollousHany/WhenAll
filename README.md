# whenAll — Group Hangout Scheduler

> **Find the hour everyone is free — without the 200-message group chat.**  
> A mobile-first, bilingual (**Arabic RTL / English LTR**) group scheduling web application for friends, study groups, teams, and casual hangouts.

---

## Why whenAll?
Groups waste days trading messages just to pick one time when everyone is free—and still end up confused about who can make it.

- **Zero-Friction for Friends:** No app download, no account, and no login required. Open one private share link (`/r/<token>`), either tap your name on **"Who are you?"** (**Named list** mode, where names disappear once submitted) or type your name (**By count only** mode, which auto-closes when full), tap your free **30-minute** time ranges, and save. Your browser keeps a hashed **personal edit key** in `localStorage` so you can edit your times until results are revealed.
- **Direct Host Control & Two Join Modes:** Hosts sign in from any device to manage `"My rooms"`, see derived status (`Collecting`, `Ready`, `Revealed`) and live progress (including unnamed open spots), enter/edit their own availability directly at `/rooms/:id/availability` (**permanently excluded from the public link**), reveal early with a warning modal if someone never replies, or delete rooms and accounts with full cascade cleanup.
- **Smart 30-Minute Matching & Step-Down Reveal:** Internally stores integer 30-minute blocks (`StartMinute` in minutes since midnight, `0..1410`, step `30`) and merges consecutive blocks with identical free sets. Shows exact **Full Match** windows first, and lets the host step down **one group size at a time** (e.g. `3 of 4` → `2 of 4`, down to half of the group) while explicitly naming who is not available on each slot.
- **Built for Privacy, Security & Bilingual UX:** Unguessable 256-bit (`43`-char) room tokens, PBKDF2 password hashing, SHA-256 constant-time edit-key verification via `X-Participant-Edit-Key` header, strict owner authorization, lazy `7`-day post-event auto-deletion (no background job), light `10s`/tab-focus polling (no SignalR needed), per-IP rate limiting (`auth: 10/min`, `room-create: 10/min`, `public-read: 60/min`, `participant-write: 15/min`), and instant **Arabic (RTL) & English (LTR)** switching including live-translated server errors.

---

## Tech Stack
- **Frontend:** Angular 22 (Standalone Components, Signals, Reactive Forms, `toSignal`, `withViewTransitions()`), Bootstrap 5.3 (custom Indigo/Emerald light palette), **Vitest** (`5` FSM tests)
- **Backend:** ASP.NET Core Web API (.NET 11), Clean Architecture (4 layers), EF Core 11 + **SQL Server**, JWT Bearer Authentication, SHA-256 constant-time edit-key hashing, IP Rate Limiting, RFC 7807 `ProblemDetails`, **xUnit** (`30` tests)

---

## Clean Architecture Overview

```text
whenAll/
├── backend/
│   ├── src/
│   │   ├── WhenAll.Domain/           # Entities (User, Room, RoomDay, Participant, AvailabilityBlock), ValueObjects, AvailabilityMatcher
│   │   ├── WhenAll.Application/      # Focused Services (Auth, HostRoom, PublicRoom, RoomCleanup), DTOs, Explicit Mappers
│   │   ├── WhenAll.Infrastructure/   # SQL Server DbContext, Migrations, Repositories, JWT, PasswordHasher & Sha256SecretHasher
│   │   └── WhenAll.Api/              # Thin Controllers (Auth, HostRooms, PublicRooms, Health), Rate Limiting, GlobalExceptionHandler
│   └── tests/
│       └── WhenAll.Tests/            # xUnit tests (Matching, Results Gate, Ownership, OpenCount, Host Exclusion, Edit Keys)
├── diagrams/                         # Editable Mermaid (.mmd) sources & exported PNG diagrams
└── frontend/                         # Angular 22 Standalone App + Bootstrap 5.3 (RTL/LTR) + Vitest
```

---

## Diagrams
- **Database Schema (ERD):** [1-database-schema-erd.png](diagrams/1-database-schema-erd.png) *(source: [erd.mmd](diagrams/erd.mmd))*
- **System Architecture:** [2-system-architecture.png](diagrams/2-system-architecture.png) *(source: [system-architecture.mmd](diagrams/system-architecture.mmd))*
- **Matching Algorithm:** [3-matching-algorithm.png](diagrams/3-matching-algorithm.png) *(source: [matching-algorithm.mmd](diagrams/matching-algorithm.mmd))*

---

## How to Run Locally

### Prerequisites
- [.NET SDK](https://dotnet.microsoft.com/) (11.0+)
- SQL Server Express (`.\SQLEXPRESS`)
- Node.js (20+) & Angular CLI

### 1. Backend API & Database
```powershell
cd backend
dotnet user-secrets set "Jwt:Key" "<your-random-32+-char-secret>" --project src/WhenAll.Api
dotnet ef database update --project src/WhenAll.Infrastructure --startup-project src/WhenAll.Api --configuration Release
dotnet run --project src/WhenAll.Api --launch-profile http
```
- API runs on `http://localhost:5122` (`http://localhost:5122/api/health`).
- In Visual Studio, select the **`http`** launch profile so `ASPNETCORE_ENVIRONMENT=Development` loads `user-secrets`.

### 2. Frontend (Angular)
```powershell
cd frontend
npm install
npx ng serve
```
- App runs on `http://localhost:4200`.

### 3. Tests
```powershell
# Backend (xUnit)
cd backend
dotnet test WhenAll.slnx

# Frontend (Vitest)
cd frontend
npx ng test --watch=false
```

---

## Honest Limits (v1)
- **Browser-bound edit keys:** Edit keys are stored only in `localStorage` of the browser used to submit. Clearing site data, using Incognito, or switching between an in-app chat browser and Chrome/Safari prevents editing that entry.
- **No email recovery yet:** Without SMTP/email sending in v1, there is no "Forgot password" flow for host accounts.
- **Lazy cleanup:** Expired rooms are deleted `7 days` after their last scheduled day on access rather than by a background scheduled job.
