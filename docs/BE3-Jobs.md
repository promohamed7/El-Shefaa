# BE3-08: Background jobs (Hangfire)

The jobs live in `Shefaa.Services/Jobs/MaintenanceJobs.cs` as plain services with **no Hangfire dependency** (testable with a fake clock). The API schedules them with Hangfire (`Shefaa.API/Jobs/HangfireSetup.cs`). Hangfire stores its queue in the same PostgreSQL database, in the `hangfire` schema, and creates its tables on first start.

| Job | When (Cairo time) | What it does |
|---|---|---|
| `listing-expiry-reminders` | daily 09:00 | Donors whose listed medicine expires in exactly **14** or **3** days get a reminder (in-app + email). |
| `archive-expired` | daily 00:30 | Listings past their expiry date (Available, Requested or Paused) move to **Expired** through BE2's `ListingStateMachine`; their pending requests are declined and the seekers told. Answered questions with no new answer for **14 days** are closed. |
| `release-stale-reservations` | every 15 min | Listings **Reserved** for more than **48 hours** without a handover go back to **Available** (BE2's state machine clears the handover code). The accepted request is declined, which closes its chat, and both sides are told. |
| Medicine Needed matching | on every new listing | `ListingsController.Create` enqueues `NotifyMatchingNeedsAsync(listingId)`, which calls BE2's `INeedService.FindMatchesForListingAsync` and tells each waiting seeker. Critical needs are urgent (SMS too). |

Timings are in `JobOptions` and are our assumption; confirm with the team.

## Notes
- Every job is safe to run twice: each one only picks rows still in the state it changes.
- Listing changes go through BE2's state machine, never by setting `Status` directly, as BE2's docs ask.
- The dashboard is at `/hangfire` in **Development** only, for local requests only.
- Recurring jobs are registered with fixed ids on every start (`AddOrUpdate`), so restarts do not duplicate them.
