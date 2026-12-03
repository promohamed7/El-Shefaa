# BE3-01: Consultation questions

Patients ask free medical questions that volunteer doctors answer. A question goes to one specialty, can be anonymous, can be asked for a dependent and can carry private files. Before asking, the patient must accept the medical disclaimer. Emergency warning signs trigger an "call 123 now" message.

## Model
- `Consultation`: patient, optional dependent, kind (`Question` or `Session`), specialty, title, symptoms, anonymous flag, emergency flag, status, created and closed time.
- `ConsultationAttachment`: private file key and content type. Files are stored with `IFileStorage.SavePrivateAsync`, so they are never served from `/api/files`.
- Statuses: questions use `Open → Answered → Closed`; sessions (BE3-04) use `Booked → Completed` or `Cancelled`.
- Migration: `AddConsultations`.

## Endpoints
| Method | Route | Who | Purpose |
|---|---|---|---|
| GET | `/api/consultations/disclaimer` | anyone | Disclaimer text and the ambulance number |
| GET | `/api/consultations/specialties` | anyone | The specialties a question can go to |
| POST | `/api/consultations` | user | Ask a question (`acceptDisclaimer` must be true) |
| GET | `/api/consultations/mine?status=` | user | The caller's consultations, newest first |
| GET | `/api/consultations/mine/{id}` | user | One of the caller's consultations |
| PUT | `/api/consultations/{id}/close` | patient | Close an open or answered question |
| POST | `/api/consultations/{id}/attachments` | patient | Upload a file (multipart field `file`) |
| GET | `/api/consultations/{id}/attachments/{attachmentId}` | patient, doctor | Download a file |

## Rules
- **Disclaimer:** a question without `acceptDisclaimer: true` gets 400.
- **Specialty:** must be one of `Specialties.All` (case-insensitive). The doctor queue matches `DoctorProfile.Specialty` against the same names.
- **Dependent:** must belong to the caller, otherwise 404.
- **Emergency keywords:** `EmergencyDetector` checks the title and symptoms in English and Arabic. Arabic text is normalised first (no diacritics, one form of alef, taa marbuta and alef maqsura), so spelling variants still match. The question is still saved, but `isEmergency` is true and the response carries the message to call 123. The list is broad on purpose: a false alarm costs a banner, a missed emergency can cost a life.
- **Attachments:** JPEG, PNG, WebP or PDF, up to 10 MB, at most 5 per consultation, not on closed consultations. If the database save fails, the stored file is deleted.
- **Privacy:** anyone who is not allowed to see a consultation gets 404, not 403, so ids cannot be probed.
- **XSS:** title and symptoms are stripped of HTML (`InputSanitizer`).

## Example
```json
POST /api/consultations
{
  "specialty": "Cardiology",
  "title": "Pain when climbing stairs",
  "symptoms": "I feel chest pain and shortness of breath since this morning",
  "isAnonymous": true,
  "dependentId": null,
  "acceptDisclaimer": true
}
```
The response has `isEmergency: true`, `warningSigns: ["chest pain", "shortness of breath"]` and the emergency message.
