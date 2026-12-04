# BE3-09: AI triage assistant

A symptom checker that helps the patient pick the right specialty and urgency **before** asking a question (BE3-01) or booking a session (BE3-04). It never diagnoses or prescribes.

## Endpoint
| Method | Route | Who | Purpose |
|---|---|---|---|
| POST | `/api/triage` | user | One triage step. Rate limited: 30 calls per user every 10 minutes |

The endpoint is **stateless**: the frontend keeps the conversation and sends all of it each time.

```json
POST /api/triage
{ "symptoms": "عندي حكة وطفح في ايدي من يومين", "age": 28, "answers": [] }
```

Reply (`TriageResult`):

| Field | Meaning |
|---|---|
| `isEmergency` | Show `advice` (the call-123 message) and stop |
| `warningSigns` | Emergency keywords found |
| `followUpQuestion` | Ask it, then call again with `{ question, answer }` appended to `answers` |
| `specialty` | Recommended specialty (one of `GET /api/consultations/specialties`), pre-fill the question form with it |
| `urgency` | `Low` (free question), `Medium` (book a session), `High` (see a doctor today), `Emergency` |
| `advice` | One or two sentences for the patient |
| `source` | `ai` (Claude) or `rules` (keyword fallback) |
| `disclaimer` | The same medical disclaimer as the consultation form |

## How a step is decided
1. **Emergency check first, without any model:** `EmergencyDetector` (the same one the consultation form uses) scans the symptoms and every answer. A hit returns `Emergency` at once.
2. **Model:** when `Triage:ApiKey` is set, `ClaudeTriageModel` asks Claude (official Anthropic .NET SDK, model `Triage:Model`, low effort) for a small JSON object: one follow-up question, or a specialty + urgency + advice. A specialty outside `Specialties.All` is rejected.
3. **Fallback:** no key, an API error, a refusal or an unreadable reply → `TriageRules`: English and Arabic keywords (normalised like the emergency detector) mapped to a specialty. With no match it asks one general question, then recommends General Practice. Infants, children and patients 70+ get `Medium`.
4. After `Triage:MaxFollowUps` answers (default 3) the assistant must recommend.

`ITriageModel` keeps the provider behind one interface (Strategy), so another model can be plugged in without touching the service or the controller. The team plan mentioned Semantic Kernel; one model call per step does not need an orchestration framework, so the SDK is used directly.

## Configuration
```json
"Triage": { "ApiKey": "", "Model": "claude-opus-5-5", "MaxFollowUps": 3 }
```
Keep the key out of source control: `dotnet user-secrets set "Triage:ApiKey" "<key>"` or the environment variable `Triage__ApiKey`. Without a key everything still works on the rules.
