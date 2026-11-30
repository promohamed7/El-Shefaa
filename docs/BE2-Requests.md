# BE2-08: Donation Requests

A seeker requests a listing; the donor sees who asked. Accepting and declining is BE2-09 (ERD v1.2: ENT-012).

## Endpoints (all need a bearer token)
| Method | Route | Purpose |
|---|---|---|
| POST | `/api/listings/{id}/requests` | Request a listing (multipart form: `quantity`, `message`, `dependentId`, `prescription` file) |
| GET | `/api/requests/mine?status=` | The caller's requests, newest first |
| PUT | `/api/requests/{id}/withdraw` | Withdraw a pending request |
| GET | `/api/listings/{id}/requests` | Requests on the caller's own listing (404 if not theirs) |
| GET | `/api/requests/{id}/prescription` | Prescription photo: only its seeker and the listing's donor; anyone else gets 404 |

## Rules
- The listing must be Available or Requested. Anything else is 404.
- A donor cannot request their own listing (403). Quantity cannot exceed the listing's quantity.
- A prescription photo (JPEG, PNG or WebP, up to 5 MB) is required when the medicine's category is prescription-only (FR-020).
- One pending request per seeker per listing (filtered unique index, plus a 409 check).
- Limits (FR-023): at most 3 pending requests per seeker, and 5 minutes between requests. Values live in `RequestOptions`; the numbers are our assumption, confirm with the team.
- The first request moves the listing Available to Requested (through `ListingStateMachine`), saved in the same transaction. Withdrawing the last pending request returns it to Available.
- `RequestStatus` has `Withdrawn` in addition to the ERD's Pending, Accepted and Declined, because the seeker can take a request back.

## Prescription privacy
Prescriptions go through `IFileStorage.SavePrivateAsync` into a private folder (`%LOCALAPPDATA%\Shefaa\private`) that `/api/files` never serves. `PrescriptionUrl` stores the storage key, not a URL. Move to a private Azure Blob container when BE1-17 is ready.