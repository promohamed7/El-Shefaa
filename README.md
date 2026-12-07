<p align="center">
  <img src="brand/wasla/logos/wasla-logo-latin.svg" alt="Wasla" height="72">
</p>

# Wasla (وصلة)

**A free Egyptian platform that connects people who have medicine, medical equipment, blood or medical knowledge with the people who need them.**

Live: **https://wasla.inbyte.dev** · Final project, DEPI .NET Full Stack track.

| | |
|---|---|
| Documentation (PDF) | [docs/project/Wasla-Project-Documentation.pdf](docs/project/Wasla-Project-Documentation.pdf) |
| Presentation (PPT) | [presentation/Wasla-Final-Presentation.pptx](presentation/Wasla-Final-Presentation.pptx) |
| API reference | [docs/api/API.md](docs/api/API.md) (+ [swagger.json](docs/api/swagger.json)) |
| Database: ERD, SQL script, migrations | [database/](database/) |
| Analysis and design diagrams (UML, DFD, architecture) | [docs/diagrams/](docs/diagrams/) ([index](docs/README.md)) |

## The problem

In Egypt, many homes hold unused medicine that expires in a drawer while other people cannot find or afford the same medicine. Shortages come and go by governorate. Blood requests reach donors through scattered social-media posts, and many people have nobody to ask a quick medical question. Giving medicine away is also risky: it can be expired, banned, or need a prescription.

## The solution

Wasla puts three kinds of help in one place, and builds the safety rules into how it works:

- **Donations:** donors list spare medicine and equipment, and seekers find it on a map and request it. Every listing is checked for expiry and banned substances. Prescription medicines go through a verified partner pharmacy. The handover is confirmed with a 4-digit code, and the exact address is shown only after the donor accepts.
- **Care:** verified volunteer doctors answer written questions and run booked sessions. A triage assistant (Claude, with a rules fallback) points to the right specialty and shows the emergency number first when symptoms are urgent.
- **Blood:** hospitals' urgent blood requests reach compatible donors nearby, who answer in one tap.

## Features

| Area | What users can do |
|---|---|
| Accounts | Sign up with email or **Google**, confirm by email, phone OTP, roles (donor/seeker, doctor, partner, admin), family members (dependents), private health profile |
| Donations | Create listings with photos, read the pack with OCR, search by medicine, category and distance on a map, request, accept or decline, chat in real time, handover code, ratings |
| Shortages | Post a needed medicine, get notified when it is donated nearby, public shortage heatmap per governorate |
| Consultations | Ask a doctor (optionally anonymous), answers and attachments, doctor availability and booked sessions with a summary, AI triage |
| Blood | Register as a donor, post an urgent request at a hospital, matching by blood type and distance, responses |
| Trust and safety | Verification of doctors and partner pharmacies, reports, trust score, account standing (warn, suspend, block), banned substances, audit log |
| Admin | Overview, verification queue, reports, users, medicine catalog and banned list, audit log |
| Notifications | In-app and live (SignalR), email, SMS; background jobs expire old listings and send reminders |
| Interface | Arabic (RTL) and English, light and dark themes, works on phones |

## Technologies

| Layer | Stack |
|---|---|
| Backend | **ASP.NET Core Web API (.NET 10)**, C#, Entity Framework Core 10, ASP.NET Identity + JWT (access and refresh tokens), Google sign-in, FluentValidation, SignalR, Hangfire, Serilog, Swagger |
| Database | **PostgreSQL 17** (Npgsql), EF Core migrations |
| Frontend | **React 19**, TypeScript, Vite, TanStack Query, React Router, Leaflet (maps), SignalR client |
| Services | Anthropic Claude (triage), Tesseract (OCR), SendGrid (email), Twilio (SMS). Each one is optional and falls back to a local behaviour. |
| Testing | xUnit (222 tests: unit and integration on SQLite), ESLint, TypeScript checks |
| DevOps | Docker, docker compose, nginx, GitHub Actions CI, Coolify on a VPS (Traefik + HTTPS) |

## Architecture

```
React SPA (web/) ──HTTP /api, WebSocket /hubs──▶ nginx ──▶ ASP.NET Core API (src/)
                                                          │
                     Shefaa.API  (controllers, validation, SignalR hubs, Hangfire jobs)
                         │
                     Shefaa.Services  (business rules: listings, requests, consultations, blood, trust …)
                         │
                     Shefaa.Data  (EF Core DbContext, repositories, unit of work, seeding) ──▶ PostgreSQL
                         │
                     Shefaa.Core  (entities, enums, interfaces — no dependencies)
```

Layers depend downward only. More detail: [system architecture](docs/diagrams/06-System-Architecture/ARCH-001-system-architecture.png), [component and deployment diagrams](docs/diagrams/03-UML/06-Component-and-Deployment/).

## Repository layout

| Folder | Contents |
|---|---|
| [`src/`](src/) | Backend source: `Shefaa.Core`, `Shefaa.Data`, `Shefaa.Services`, `Shefaa.API` |
| [`web/`](web/) | Frontend source (React + TypeScript) |
| [`tests/`](tests/) | Backend tests (xUnit) |
| [`database/`](database/) | ERD, SQL schema script and database notes |
| [`docs/`](docs/) | Project documentation (PDF), API reference, analysis and design diagrams, feature notes, run guide |
| [`presentation/`](presentation/) | The final presentation |
| [`brand/`](brand/) | Logo, fonts, colours and identity rules |
| [`docker/`](docker/), `docker-compose*.yml` | Container images and the local and server setups |
| [`scripts/`](scripts/) | Helper scripts (setup, API and ERD generators) |

## Run it

### Option 1: Docker (recommended)

Requirements: [Docker Desktop](https://www.docker.com/products/docker-desktop/).

```bash
git clone https://github.com/promohamed7/El-Shefaa.git
cd El-Shefaa
docker compose up -d --build
```

Open **http://localhost:8080**. The first start takes a few minutes. It creates the database, the medicine catalog and the demo data.

| Account | Email | Password |
|---|---|---|
| Admin | `admin@wasla.local` | `Admin#12345` |
| Donor | `donor@demo.wasla.inbyte.dev` | `Demo#12345` |
| Seeker | `seeker@demo.wasla.inbyte.dev` | `Demo#12345` |
| Doctor | `doctor@demo.wasla.inbyte.dev` | `Demo#12345` |
| Partner pharmacy | `pharmacy@demo.wasla.inbyte.dev` | `Demo#12345` |

These defaults are for your own machine only. Change them in a `.env` file copied from [`.env.example`](.env.example). Stop with `docker compose down`, and add `-v` to wipe the data.

### Option 2: without Docker for the app

Requirements: .NET 10 SDK, Node.js 22, and PostgreSQL (or only `docker compose up -d db`).

```bash
docker compose up -d db
```

```bash
cd src/Shefaa.API
dotnet user-secrets set "Jwt:Key" "<at least 32 random characters>"
dotnet run --urls http://localhost:5000
```

```bash
cd web
npm install
npm run dev
```

Open http://localhost:5173. Swagger is at http://localhost:5000/swagger. The full guide, in Arabic, is [docs/RUN-LOCAL.md](docs/RUN-LOCAL.md). Configuration for email, SMS, AI triage and Google sign-in is in [docs/BACKEND.md](docs/BACKEND.md).

### Tests

```bash
dotnet test Shefaa.slnx
```

```bash
cd web && npm run lint && npm run build
```

## Team

| Member | Main work |
|---|---|
| Nour Tarek | BE1: platform, accounts, authentication, verification, admin, OTP, impact |
| Shahd Mohamed Ali | BE2: catalog, donation listings, requests, chat, handover, needs, OCR, tests |
| Nada Mostafa | BE3: consultations, sessions, blood, notifications, jobs, triage, heatmap, tests |
| Mohamed Alaa Mohamed | Frontend, design system, PostgreSQL migration, Docker and deployment, Google sign-in |
| Renad Mohamed | Team member |
| Ehab Elsayed | Team member |
