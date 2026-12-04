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


## State machine (BE2-04)
`ListingStateMachine` (`Shefaa.Services/Listings/State`) is the only place that decides how a listing changes state. Other tasks call `ListingStateMachine.Transition(listing, newStatus)` instead of setting `Status`; a forbidden change throws a conflict (HTTP 409).

| From | May move to |
|---|---|
| Available | Requested, Paused, Cancelled, Expired |
| Requested | Reserved, Available, Cancelled, Expired |
| Reserved | AwaitingVerification, Available, Cancelled |
| AwaitingVerification | Completed, Reserved, Cancelled |
| Paused | Available, Cancelled, Expired |
| Completed, Cancelled, Expired | none (final) |

- Details can be edited only in Available and Paused (`CanEdit`).
- Only Available listings appear in public search (`IsVisibleInSearch`).
- `ReservedAt` is set when a listing becomes Reserved and cleared when it returns to Available.
- Resuming a paused listing runs the safety rules again.
- The meaning of AwaitingVerification (between reservation and handover confirmation) is our assumption; confirm with the team.

Extra endpoints: `PUT /api/listings/{id}/pause` and `PUT /api/listings/{id}/resume`. `DELETE /api/listings/{id}` now cancels from any non-final state.

## Location and handover (BE2-05)
- Coordinates stay as `LocationLat`/`LocationLng` (doubles), like BE1. `GeoMath` (`Shefaa.Services/Listings/Geo`) gives the Haversine distance and a bounding box that search (BE2-06) uses to narrow the SQL query first.
- Other users see `PublicListingDto`: district, governorate and an area rounded to about 1 km, never the exact address, exact point or donor id (FR-014). Pass `lat` and `lng` to get `distanceKm`. Only listings visible in search are returned; the rest are 404.
- Endpoint: `GET /api/listings/{id}?lat=&lng=`. The donor's own full view stays `GET /api/listings/mine/{id}`.

Handover strategies (`Shefaa.Services/Listings/Handover`, Strategy pattern) say what the seeker may see after the donor accepts (used by BE2-09). The mapping below is our assumption; confirm with the team.

| Method | Revealed after acceptance |
|---|---|
| InPerson | Nothing; the two agree on a place in chat |
| Pickup | The donor's exact address |
| PartnerPharmacy | The partner pharmacy's name and location (not the donor's address) |

Use `HandoverStrategyFactory.For(method).LocationForSeeker(listing, partner)`.


## Search (BE2-06)
`GET /api/listings` searches available listings (signed-in users).

| Parameter | Meaning |
|---|---|
| `query` | Part of the medicine name, any active ingredient or the equipment type |
| `categoryId`, `listingType` | Filters |
| `lat`, `lng` | Caller's position; adds `distanceKm` to every result |
| `radiusKm` | Only results within this distance (needs `lat` and `lng`, up to 500) |
| `sort` | `Newest` (default), `Nearest` (needs `lat` and `lng`), `ExpirySoonest` |
| `page`, `pageSize` | Paging (page size up to 50) |

- Only listings whose state is visible in search (`IsVisibleInSearch`, now Available) are returned.
- A medicine listing needs at least two photos to appear (FR-009). Equipment listings have no such rule.
- With a position, SQL first narrows by a bounding box and the real distance is measured in memory (`GeoMath`). Index `(Status, LocationLat, LocationLng)` (migration `AddListingSearchIndex`) supports this. Distance search looks at the 1000 newest candidates; move to SQL Server `geography` if the data grows much larger.
- A donor also sees their own listings in search; blocking requests on one's own listing comes in BE2-08.

## Equipment listings (BE2-11)
Equipment listings use the same endpoints as medicine (`listingType: "Equipment"`, `equipmentTypeId`, no expiry date, no medicine rules). Search matches the equipment name, and `listingType=Equipment` and `equipmentTypeId=` narrow it down. Equipment listings do not need two photos (that rule is for medicine only). Types come from `GET /api/catalog/equipment-types`.
## Area on the map (BE2-17)
Public listings (`GET /api/listings` and `GET /api/listings/{id}`) carry `areaLat` and `areaLng`: the listing's point rounded to two decimals, a cell of about 1 km. The web app places listings on a map with it (US-005). The exact point and address are still shown only to the seeker whose request the donor accepted (FR-014, US-004).
