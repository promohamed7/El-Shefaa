# BE2-02: Donation Listings

A donor creates, edits, cancels and reviews medicine or equipment donations (ERD v1.2: ENT-010, ENT-011).

## Status
- [x] Entities, migration `AddDonationListings`
- [x] Service, validation and endpoints
- [x] Photo upload (local storage; Azure Blob to follow BE1-17)
- [ ] Safety rules (expiry, banned, cold chain): BE2-03
- [ ] State machine and status changes: BE2-04

## Endpoints (all need a bearer token, donor's own listings only)
| Method | Route | Purpose |
|---|---|---|
| POST | `/api/listings` | Create a listing (starts as Available) |
| GET | `/api/listings/mine?status=` | History, newest first |
| GET | `/api/listings/mine/{id}` | One of my listings (404 if not mine) |
| GET | `/api/listings/mine/impact` | Completed, active and total counts |
| PUT | `/api/listings/{id}` | Edit while Available or Paused (409 otherwise) |
| DELETE | `/api/listings/{id}` | Cancel (the row is kept for history) |
| POST | `/api/listings/{id}/images` | Upload a photo (JPEG, PNG or WebP, 5 MB, max 5) |
| DELETE | `/api/listings/{id}/images/{imageId}` | Remove a photo |
| GET | `/api/files/{name}` | Serve a stored photo (anonymous) |

## Decisions
- Cancel instead of delete, so history and the impact counter stay correct.
- Coordinates are stored as `Lat`/`Lng` doubles, like BE1.
- Exact `Location` is private; only `District` is shown publicly (FR-014).
- Photos are saved through `IFileStorage`. `LocalFileStorage` writes to `%LOCALAPPDATA%\Shefaa\uploads`. Add an Azure Blob implementation and change one registration line in `Shefaa.Services/DependencyInjection.cs`.
- Medicine listings need two photos (FR-009). Enforced when listings become searchable (BE2-03/06).
- Photo upload is built but not yet tested end to end.

## Safety rules (BE2-03)
Every create and edit runs the rules in `Shefaa.Services/Listings/Safety`. Each rule is a class implementing `IListingSafetyRule` (Strategy pattern); `ListingSafetyService` runs all of them and rejects with HTTP 400 listing every problem found.

| Rule | Requirement |
|---|---|
| `ExpiryRule` | Medicine expiry must be later than today + 60 days (`SafetyOptions.MinExpiryDays`) (FR-011) |
| `BannedSubstanceRule` | No ingredient of the medicine may be in `BannedSubstances` (FR-012) |
| `ColdChainRule` | Cold-chain medicine needs partner pharmacy handover (FR-013) |
| `PartnerRule` | Partner handover needs a verified partner pharmacy |

To add a rule: create a class implementing `IListingSafetyRule` and register it in `Shefaa.Services/DependencyInjection.cs`.

The "medicine needs two photos" rule (FR-009) is enforced when listings become searchable (BE2-06), because photos are uploaded after the listing exists.