# Database

Wasla stores everything in one **PostgreSQL 17** database. Its 35 tables are created by **Entity Framework Core migrations**, in the `public` schema. Hangfire keeps its background-job tables in a separate `hangfire` schema of the same database.

| File | What it is |
|---|---|
| [`wasla-schema.sql`](wasla-schema.sql) | The full schema as one SQL script, generated from the migrations. It can run more than once (`--idempotent`). |
| [`ERD-overview.png`](ERD-overview.png) | The tables and their relations, grouped by area. |
| [`ERD-full.png`](ERD-full.png) / [`ERD-full.svg`](ERD-full.svg) | Every table with its columns, types, primary keys (**bold**) and foreign keys (*italic*). |
| [`../src/Shefaa.Data/Migrations`](../src/Shefaa.Data/Migrations) | The EF Core migrations. They are the source of truth. |
| [`../src/Shefaa.Data/ShefaaDbContext.cs`](../src/Shefaa.Data/ShefaaDbContext.cs) | The model: keys, indexes, check constraints and delete rules. |
| [`../src/Shefaa.Data/Seed`](../src/Shefaa.Data/Seed) | Start-up data: roles and the admin account, the medicine catalog, and optional demo data. |

![ERD overview](ERD-overview.png)

## Create the database

The API applies the migrations itself when it starts, so `docker compose up -d --build` is enough. To build an empty database by hand instead:

```bash
psql "host=localhost dbname=wasla user=wasla" -f database/wasla-schema.sql
```

or, from the code:

```bash
dotnet ef database update --project src/Shefaa.Data --startup-project src/Shefaa.API
```

## Tables

**Accounts and trust**

| Table | Holds |
|---|---|
| `AspNetUsers` | Every account (ASP.NET Identity): name, email, phone, location, account status (Active, Warned, Suspended, Blocked) and trust score. `AspNetRoles` / `AspNetUserRoles` give the roles DonorSeeker, Doctor, Partner and Admin, and `AspNetUserLogins` links Google sign-in. |
| `DoctorProfiles` | A doctor's specialty, years of experience, bio and whether an admin verified them. |
| `PartnerProfiles` | A partner pharmacy or organisation: name, type, address and verification. |
| `HealthProfiles` | A user's blood type, chronic conditions and allergies, shared with a doctor only when the user chooses. |
| `Dependents` | Family members a user manages, such as a child or a parent. |
| `VerificationDocuments` | Licences uploaded for verification, with the admin's decision. |
| `Reviews` | 1–5 star ratings after a completed donation or consultation. |
| `Reports` | Users' reports about a listing, a user or a question, and the admin's decision. |
| `AuditLogs` | What each admin did and when. |
| `Notifications` | In-app notifications, also pushed live over SignalR. |

**Catalog**

| Table | Holds |
|---|---|
| `Categories` | Medicine categories, and whether they need a prescription. |
| `Medicines` | Brand names with their category. |
| `ActiveIngredients`, `MedicineIngredients` | Each medicine's active ingredients (many to many). |
| `BannedSubstances` | Ingredients that may not be donated. A listing that contains one is refused. |
| `EquipmentTypes` | Medical equipment that can be donated (wheelchair, blood-pressure monitor, …). |

**Donations**

| Table | Holds |
|---|---|
| `DonationListings` | A donated medicine or piece of equipment: quantity, expiry, condition, location, status (Available → Requested → Reserved → Completed, with AwaitingVerification for pharmacy checks, and Paused, Cancelled or Expired), handover method and code. Prescription medicines go through a partner pharmacy (`PartnerId`). |
| `ListingImages` | Photos of a listing and of its box or expiry date. |
| `DonationRequests` | A seeker's request for a listing, and the donor's answer. |
| `ChatThreads`, `ChatMessages` | The chat between donor and seeker once a request is accepted, or between doctor and patient. |
| `MedicineNeeds` | A medicine someone needs and cannot find. The shortage map is built from these. |

**Care**

| Table | Holds |
|---|---|
| `Consultations` | A medical question or a booked session: specialty, symptoms, status, doctor and summary. |
| `ConsultationAnswers`, `ConsultationAttachments` | Doctors' answers and the patient's attachments. |
| `AvailabilitySlots` | The times a doctor offers for sessions. |
| `BloodDonors` | People registered to donate blood, with their blood type and location. |
| `BloodRequests`, `BloodResponses` | Urgent blood requests at a hospital, and the donors who answered. |

## Integrity rules

These are enforced in the database itself, not only in the code:

- Check constraints, for example: quantity > 0, rating between 1 and 5, trust score between 0 and 100, a valid blood type, coordinates inside their ranges, a handover code of exactly 4 digits, and a doctor's slot that ends after it starts.
- Unique indexes, for example: one review per consultation, one pending request per seeker per listing, one active need per seeker per medicine, one answer per donor per blood request, and one booking per slot.
- Foreign keys with explicit delete rules (`Restrict` for history such as reviews and audit logs, `Cascade` for child rows such as images and messages).
- Every date is stored in UTC (`timestamp with time zone`).

## Demo data

With `Seed:Demo=true` (`DEMO_DATA=true` in Docker), a clean database is filled once with sample data:

- about 60 accounts, including verified and pending doctors and partner pharmacies
- about 80 listings in every state
- requests, chats, shortages and blood requests
- consultations, reviews, reports and notifications

Every demo account uses the password in `Seed:DemoPassword`. See [`DemoSeeder.cs`](../src/Shefaa.Data/Seed/DemoSeeder.cs).

## Regenerate these files

```bash
dotnet ef migrations script --idempotent --project src/Shefaa.Data --startup-project src/Shefaa.API -o database/wasla-schema.sql
python3 scripts/gen-erd.py overview > /tmp/erd.dot && dot -Tpng -Gdpi=150 /tmp/erd.dot -o database/ERD-overview.png
python3 scripts/gen-erd.py full > /tmp/erd.dot && dot -Tpng -Gdpi=110 /tmp/erd.dot -o database/ERD-full.png && dot -Tsvg /tmp/erd.dot -o database/ERD-full.svg
```
