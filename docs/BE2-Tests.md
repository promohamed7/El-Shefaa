# BE2-15: Tests

`dotnet test tests/Shefaa.Tests` (148 tests, all passing). Close the running API first, or the build cannot copy the DLLs.

## Unit tests (`tests/Shefaa.Tests/Unit`, no database)
- `ListingStateMachineTests`: every allowed and forbidden status change, edit and search visibility per state, `ReservedAt` and handover-code handling.
- `PackTextParserTests`: brand and ingredient matching, strengths, expiry date formats, candidates.
- `GeoMathTests`, `ImageRulesTests`, `HandoverStrategyTests`.
- `SafetyRulesTests`: the expiry rule with a fixed clock (60 days), and the safety service collecting every problem into one 400.

## Integration tests (`tests/Shefaa.Tests/Integration`, SQLite in memory)
The real services and the real EF model, with the services' own `CatalogSeeder` data. `TestDb` builds the database and the services for each test class.
- Catalog: search, alternatives (same ingredients and strengths), banned list, seeding twice.
- Requests: limits and cooldown, prescription privacy, accept (one transaction: reserve, decline the others, open the chat), decline, withdraw.
- Handover: right and wrong code, lock after 5 wrong codes, partner pharmacy flow, who may confirm.
- Chat: who may enter, history and paging, empty and long messages, HTML stripped.
- Needs: board order and filters, limits, matching a listing by medicine and radius.
- Listings: safety rules on create, edit and resume, owner-only access, public view hides the address, search filters, sort, paging.

## Known differences from production
- SQLite compares text case-sensitively; SQL Server (default collation) does not. Search tests use the exact case of the seeded names.
- SQLite's `LIKE` has no `[0-9]` classes, so `TestDbContext` drops the `CK_DonationListings_HandoverCode` check. It stays in the real migration.

## Not covered yet
- The SignalR hub over a real connection (only the service behind it is tested).
- Photo upload to storage and the Tesseract reader itself (the parser is tested with plain text).
- The API controllers and validators (the test project does not reference `Shefaa.API`).
- The allergy warning (waits for BE1's `Allergies`).