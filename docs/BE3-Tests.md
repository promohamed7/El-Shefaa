# BE3-11: Tests for care and notifications

Run: `dotnet test` (no database server needed: integration tests use SQLite in memory with the real `ShefaaDbContext` model).

## Unit tests (business logic, no database)
| File | Covers |
|---|---|
| `Unit/CareRulesTests.cs` | Emergency keywords in English and Arabic (diacritics, hamza, spacing), specialty names, blood compatibility |
| `Unit/NotificationChannelTests.cs` | Which channel takes which message (in-app / email / SMS), confirmed email and phone only, a failing channel does not stop the others |
| `Unit/TriageTests.cs` | Emergency before the model, model suggestions checked, follow-up limit, fallback to the keyword rules, Claude reply parsing |

## Integration tests (services + repositories + database)
| File | Covers |
|---|---|
| `Integration/ConsultationIntegrationTests.cs` | Disclaimer, emergency flag, doctor queue (specialty, emergencies first, anonymous), unverified doctor 403, first answer takes the question, rating once, 404 for strangers, health profile only when shared |
| `Integration/SessionIntegrationTests.cs` | Slot rules (past, overlap), booking in one save with the chat thread, double booking 409, session chat access and read-only after completion, cancel frees the slot |
| `Integration/BloodIntegrationTests.cs` | Only compatible, available donors inside the radius are alerted; critical requests are urgent; responses notify the requester; one response per donor |
| `Integration/JobsAndHeatmapIntegrationTests.cs` | Notification read state and ownership; expiry reminders, archiving, releasing stale reservations, need-match alerts; heatmap weights, supply, spelling merge and medicine filter |

## Test helpers
`TestDb` gained BE3 factories (`Consultations()`, `Doctors()`, `Sessions()`, `Blood()`, `Jobs()`, `Shortages()`, `Notifications()`), `AddDoctorAsync`, and `Sent`: every notification the services send is captured there instead of being delivered. `UserManager.FindByIdAsync` and `UpdateAsync` now read and write the test database.

SQLite stores `decimal` as text, so `TestDbContext` drops the `CK_AspNetUsers_TrustScore` check (PostgreSQL enforces it).
