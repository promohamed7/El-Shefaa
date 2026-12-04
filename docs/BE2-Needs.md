# BE2-13: Medicine Needed

A seeker who cannot find a medicine posts a request with an urgency; donors browse the active requests (ERD v1.2: ENT-013, FR-022, FR-052).

## Endpoints (all need a bearer token)
| Method | Route | Purpose |
|---|---|---|
| POST | `/api/needs` | Post a request: `medicineId`, `urgency` (Normal, Urgent, Critical), `governorate`, optional `lat` and `lng`, optional `radiusKm` |
| GET | `/api/needs/mine?status=` | The caller's requests, newest first |
| PUT | `/api/needs/{id}/fulfill` | The owner closes a request (409 if already closed, 404 if not theirs) |
| GET | `/api/needs?medicineId=&governorate=&urgency=&page=&pageSize=` | Donors' board: active requests, most urgent first, then newest |

## Rules
- `lat` and `lng` go together; a radius needs them and defaults to 25 km (1 to 500).
- One active request per seeker and medicine (filtered unique index plus a 409 check); at most 5 active requests per seeker. These limits (`NeedOptions`) are our assumption; confirm with the team.
- The board never shows who asked or where exactly: only the medicine, urgency, governorate and time.
- Statuses: Active and Fulfilled. Only the owner closes a request.

## For BE3 (alerts)
`INeedService.FindMatchesForListingAsync(listingId)` returns the active needs that a listing answers (same medicine; inside the need's radius when the need has a location), most urgent first. It has no endpoint and sends nothing: BE3 should call it when a listing is created and notify those seekers. The ERD leaves the alert radius and location source as TBD.

## Not done yet
- Closing a need automatically when the seeker's request for that medicine is completed.
- The shortage heatmap (FR-052) reads the governorate and urgency of active needs; the endpoint is not built.