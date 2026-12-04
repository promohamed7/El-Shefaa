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

---

# BE3-03: Doctor queue, answers, doctor profile and rating

## Model changes (migration `AddConsultationAnswers`)
- `Consultation.DoctorId`: the doctor in charge. Null while a question waits in the queue. It is a **concurrency token**: if two doctors take the same question at the same moment, the second save fails and gets 409.
- `ConsultationAnswer`: doctor, content, time. A question can have follow-up answers from the same doctor.
- `Review.ConsultationId` (BE1's `Review`, as its comment planned): a patient rates the doctor once per consultation (filtered unique index).

## Who is a doctor
A user with a **verified** `DoctorProfile` (BE1-09: an admin approves the documents, which sets `IsVerified` and adds the `Doctor` role). The service checks the profile instead of the role claim, so a newly approved doctor does not need to sign in again. Others get 403.

## Endpoints
| Method | Route | Who | Purpose |
|---|---|---|---|
| GET | `/api/doctor/queue?page=&pageSize=` | verified doctor | Open questions of the doctor's specialty nobody took yet: emergencies first, then oldest |
| GET | `/api/doctor/consultations?status=` | verified doctor | Consultations the doctor is in charge of |
| GET | `/api/doctor/consultations/{id}` | verified doctor | One consultation (queue or own) with files and answers |
| POST | `/api/doctor/consultations/{id}/answers` | verified doctor | Answer (first answer takes the question; patient is notified) |
| GET | `/api/doctors?specialty=` | anyone | Verified doctors, best rated first |
| GET | `/api/doctors/{userId}` | anyone | Doctor profile: specialty, experience, average rating, ratings count, answered count |
| POST | `/api/consultations/{id}/rating` | patient | Rate the doctor 1–5 after an answer or a completed session |

## Rules
- Anonymous questions show the patient as "Anonymous" to doctors, in the queue and in the detail view.
- A doctor never sees their own questions in the queue.
- Once a doctor answers, the question leaves the queue; only that doctor can add follow-ups. Other doctors get 404 for it.
- Doctors in the queue can open the question's attachments (`CanViewAsync` in `ConsultationService`).
- The rating also recalculates the doctor's trust score with BE1's `ITrustScoreService`. The doctor profile's average uses consultation ratings only.
- Consultation ratings are `Review` rows with `ConsultationId` set. BE1's `ReviewService` allows one general rating per reviewer and reviewee and ignores consultation ratings in that check, so the two kinds do not block each other. Both count in the trust score.

---

# BE3-04: Availability slots and booking

Doctors offer time slots; patients book one as a **session** (a `Consultation` with `Kind = Session`). All times are UTC; the frontend converts to local time.

## Model changes (migration `AddAvailabilitySlots`)
- `AvailabilitySlot`: doctor, start, end, `IsBooked`. Check constraint: end after start. `IsBooked` is a concurrency token.
- `Consultation.SlotId` (unique while set) and `Consultation.ScheduledAt` (kept after cancellation for the history).

## Endpoints
| Method | Route | Who | Purpose |
|---|---|---|---|
| POST | `/api/doctor/slots` | verified doctor | `{ startsAt, durationMinutes }` (15–120 min, future, ≤ 60 days ahead, no overlap) |
| GET | `/api/doctor/slots?from=` | doctor | Own slots with the booked consultation id |
| DELETE | `/api/doctor/slots/{id}` | doctor | Remove a free slot (409 when booked) |
| GET | `/api/slots?doctorId=&specialty=` | anyone | Free future slots of verified doctors |
| POST | `/api/slots/{id}/book` | user | Book: `{ title, symptoms, dependentId, acceptDisclaimer }` |
| PUT | `/api/sessions/{consultationId}/cancel` | patient or doctor | Cancel before the start; the slot is freed |

## Rules
- Booking runs the same checks as a question (`ConsultationRules.ValidateRequestAsync`: disclaimer, text, dependent ownership, emergency signs), so the two paths cannot drift apart.
- Booking holds the slot and creates the session in **one save**. If two patients book the same slot at once, the second gets 409 (concurrency token + unique `SlotId`).
- A doctor cannot book their own slot. Sessions are not anonymous: the doctor sees the patient.
- Booking notifies the doctor; cancelling notifies the other side.
- The patient sees sessions in `/api/consultations/mine`; the doctor in `/api/doctor/consultations`.

---

# BE3-05: Session chat, summary and health profile sharing

## Session chat (reuses BE2's chat hub)
- Booking a session opens a `ChatThread` with `ConsultationId` in the **same save** as the booking. The foreign key BE2 left open (`ChatThread.ConsultationId`) now points to `Consultations` (migration `AddSessionChatAndSharing`).
- The thread id is in `threadId` of `/api/consultations/mine/{id}` (patient) and `/api/doctor/consultations/{id}` (doctor).
- The frontend uses the **same** chat component and hub as donations (FE1-08): connect to `/hubs/chat`, `JoinThread(threadId)`, `SendMessage(threadId, text)`, listen for `ReceiveMessage`. REST history: `GET /api/chat/threads/{threadId}/messages`.
- Changes to BE2's `ChatService` (small and additive):
  - `CanAccessAsync` also lets in the patient and the doctor of a **Booked** or **Completed** session.
  - `SendAsync` refuses new messages once the session is no longer booked (completed sessions are read-only; cancelled ones are closed).
  - `ListMyThreadsAsync` still lists donation chats only, because its DTO is shaped around requests; session chats are reached from the consultation.

## Completing a session
`PUT /api/doctor/consultations/{id}/complete` with `{ "summary": "..." }` (doctor in charge, booked session). Status becomes `Completed`, the summary is shown to the patient, the chat becomes read-only, and the patient is notified and can rate the doctor.

## Health profile sharing (per consultation)
- Patient: `PUT /api/consultations/{id}/health-profile-sharing` with `{ "share": true }` (or false to stop). Off by default, and it applies to that consultation only.
- Doctor in charge: `GET /api/doctor/consultations/{id}/health-profile` returns blood type, chronic conditions and current medications from BE1's `HealthProfile`. 404 when not shared. The doctor DTO shows `healthProfileShared`.

## One mapper, one access rule
`ConsultationMapper` builds the patient and doctor DTOs and holds `VisibleToDoctor`, the only definition of which consultations a doctor may see. `ConsultationService` (attachments) and `DoctorService` (queue, answers) both use it.
