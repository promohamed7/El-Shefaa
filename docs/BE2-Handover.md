# BE2-12: Handover code and Pharmacy Verified

Closes the donation: the seeker shows a 4-digit code and the donation becomes Completed (FR-027, FR-029).

## Flow
1. When the donor accepts a request (BE2-09), a random 4-digit code is generated. Only the **seeker** sees it (`GET /api/requests/{id}/handover`, field `code`).
2. **In person / pickup:** the donor enters the code (`POST /api/requests/{id}/confirm-handover`) while the listing is Reserved. It becomes Completed.
3. **Partner pharmacy:** the pharmacy first marks the medicine as received (`PUT /api/partner/handovers/{listingId}/received`): Reserved to AwaitingVerification, and the listing gets the **Pharmacy Verified** badge. The pharmacy then enters the code when the seeker collects it: Completed.

## Endpoints
| Method | Route | Who |
|---|---|---|
| POST | `/api/requests/{id}/confirm-handover` | Donor (in person, pickup) or the listing's partner pharmacy. Body `{ "code": "1234" }` |
| GET | `/api/partner/handovers` | A verified pharmacy: its reserved or awaiting listings (403 for anyone else) |
| PUT | `/api/partner/handovers/{listingId}/received` | The listing's partner pharmacy |

A "verified pharmacy" is a user with a verified `PartnerProfile` of type Pharmacy (BE1 admin verification).

## Safety
- The code is compared in constant time.
- After **5 wrong codes** the handover is locked (409). There is no unlock path yet; an admin action or re-reservation would be needed (not built).
- Returning a listing to Available (for example, reservation timeout) clears the code and the counter.
- Anyone who is not allowed to confirm gets 404, so the request id does not leak.

## State machine change
`Reserved` may now move to `Completed` directly (in-person and pickup need no pharmacy step).

## Reservation timeout (FR-028)
`ReservedAt` is set when a listing is reserved. The background job that releases expired reservations is BE3's; it should call `ListingStateMachine.Transition(listing, ListingStatus.Available)`, which also clears the code.