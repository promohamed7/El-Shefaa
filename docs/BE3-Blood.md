# BE3-06: Blood donation

People who need blood post a request at a hospital; registered donors with a **compatible** blood type **inside the radius** are alerted at once. Donors answer, and only then is their phone shared with the requester.

## Model (migration `AddBloodDonation`)
- `BloodDonor` (one per user): blood type, governorate, location (for matching only, never shown), available flag, last donation date.
- `BloodRequest`: requester, patient blood type, units (1–20), hospital, governorate, hospital location, radius (1–200 km, default 25), urgency (`Normal`, `Urgent`, `Critical`, reusing BE2's `NeedUrgency`), note, status (`Open`, `Fulfilled`, `Cancelled`), number of donors alerted.
- `BloodResponse`: one per donor and request (unique index).
- Check constraints on blood types, units, radius and coordinates.

## Compatibility table (`Core/Constants/BloodGroups`)
| Donor | Can give to |
|---|---|
| O- | everyone |
| O+ | O+, A+, B+, AB+ |
| A- | A-, A+, AB-, AB+ |
| A+ | A+, AB+ |
| B- | B-, B+, AB-, AB+ |
| B+ | B+, AB+ |
| AB- | AB-, AB+ |
| AB+ | AB+ |

`BloodGroups.All` is now the one list of blood types: BE1's `BloodTypes.All` validator list reads it.

## Matching (when a request is posted)
A donor is alerted when all of these hold:
1. available, and not the requester;
2. blood type can give to the patient's type;
3. last donation at least **90 days** ago (or never) — `BloodOptions.DaysBetweenDonations`, our assumption;
4. inside the radius: a bounding box filters in SQL, then the exact distance (BE2's `GeoMath`), the same approach as BE2's listing search.

Alerts are in-app notifications (`BloodRequestNearby`); **critical** requests are marked urgent and also go out by SMS (BE3-07).

## Endpoints
| Method | Route | Purpose |
|---|---|---|
| PUT | `/api/blood/donor` | Register or update as a donor |
| GET | `/api/blood/donor` | My registration and `canDonateFrom` |
| POST | `/api/blood/requests` | Post a request (alerts donors) |
| GET | `/api/blood/requests/mine` | My requests with alerted and response counts |
| GET | `/api/blood/requests/nearby` | Open requests I can answer, most urgent then nearest (no requester identity) |
| POST | `/api/blood/requests/{id}/responses` | Answer a request (requester is notified) |
| GET | `/api/blood/requests/{id}/responses` | Requester: who answered, nearest first, with phone numbers |
| PUT | `/api/blood/requests/{id}/close` | `{ "fulfilled": true }` or false to cancel |

## Limits (assumptions, `BloodOptions`)
- At most 3 open requests per user.
- A donor's phone is shown to the requester only after the donor responds.
