# Wasla API reference

Generated from the Swagger document by `scripts/gen-api-docs.py`. Do not edit by hand.

**113 endpoints** in 25 groups. Base URL: `https://wasla.inbyte.dev` (or `http://localhost:8080` locally).

- **Auth:** send `Authorization: Bearer <accessToken>` from `POST /api/auth/login`, `POST /api/auth/register` + confirm, or `POST /api/auth/google`. Refresh with `POST /api/auth/refresh`.
- **Errors:** every error is a [ProblemDetails](https://www.rfc-editor.org/rfc/rfc9457) JSON body; validation errors list the fields under `errors`.
- **Real time:** SignalR hubs at `/hubs/chat` and `/hubs/notifications` (token in the `access_token` query string).
- **Interactive:** run the API in Development and open `/swagger`. The raw OpenAPI file is [swagger.json](swagger.json).

Access: **Public** = no token, **Signed in** = any account, otherwise the role(s) allowed (DonorSeeker, Doctor, Partner, Admin).

## Contents

- [Admin](#admin) (8)
- [AdminCatalog](#admincatalog) (8)
- [Auth](#auth) (8)
- [Blood](#blood) (8)
- [Catalog](#catalog) (5)
- [Chat](#chat) (3)
- [Consultations](#consultations) (10)
- [Dependents](#dependents) (4)
- [Doctors](#doctors) (7)
- [Files](#files) (1)
- [Handovers](#handovers) (3)
- [Impact](#impact) (1)
- [Listings](#listings) (12)
- [Needs](#needs) (4)
- [Notifications](#notifications) (4)
- [Ocr](#ocr) (1)
- [Otp](#otp) (2)
- [Profile](#profile) (4)
- [Reports](#reports) (1)
- [Requests](#requests) (8)
- [Reviews](#reviews) (1)
- [Sessions](#sessions) (7)
- [Shortages](#shortages) (1)
- [Triage](#triage) (1)
- [Verification](#verification) (1)

## Admin

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `GET` | `/api/admin/audit-logs` | Admin | Returns the most recent audit entries. |  | 200 AuditLog[] |
| `GET` | `/api/admin/reports/open` | Admin | Lists open reports. |  | 200 Report[] |
| `POST` | `/api/admin/reports/{id}/decision` | Admin | Upholds or dismisses a report. | ReportDecisionRequest | 200 |
| `GET` | `/api/admin/users` | Admin | Searches users by email or name (first 100 results). |  | 200 UserSummary[] |
| `GET` | `/api/admin/users/{userId}` | Admin | One user's name, email and standing, so admin pages can show who is behind an id. |  | 200 UserSummary |
| `PUT` | `/api/admin/users/{userId}/status` | Admin | Sets a user's account standing (Active, Warned, Suspended or Blocked). | AccountStatusRequest | 200 |
| `GET` | `/api/admin/verifications/pending` | Admin | Lists verification requests waiting for review. |  | 200 VerificationDocument[] |
| `POST` | `/api/admin/verifications/{id}/decision` | Admin | Approves or rejects a verification request. A rejection needs a reason. | VerificationDecisionRequest | 200 |

## AdminCatalog

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `POST` | `/api/admin/catalog/categories` | Admin | Adds a medicine category. Returns 409 when the name exists. | SaveCategoryRequest | 200 CategoryDto |
| `PUT` | `/api/admin/catalog/categories/{id}` | Admin | Renames a category or changes whether it is prescription-only. | SaveCategoryRequest | 200 CategoryDto |
| `GET` | `/api/admin/catalog/ingredients` | Admin | Lists active ingredients (first 200 by name), each with whether it is banned and how many medicines contain it. |  | 200 IngredientDto[] |
| `POST` | `/api/admin/catalog/ingredients` | Admin | Adds an active ingredient. Returns 409 when the name exists. | AddIngredientRequest | 200 IngredientDto |
| `DELETE` | `/api/admin/catalog/ingredients/{id}/ban` | Admin | Lifts a ban. Listings cancelled by the ban stay cancelled. 404 when it is not banned. |  | 200 |
| `POST` | `/api/admin/catalog/ingredients/{id}/ban` | Admin | Bans an ingredient. New listings of any medicine that contains it are refused, and open listings of such medicines are cancelled now. Returns how many were cancelled. 409 when it is already banned. |  | 200 BanResultDto |
| `POST` | `/api/admin/catalog/medicines` | Admin | Adds a medicine with its ingredients and strengths. Returns 409 when the brand name exists. | SaveMedicineRequest | 200 MedicineDto |
| `PUT` | `/api/admin/catalog/medicines/{id}` | Admin | Edits a medicine: name, category, cold chain and the full ingredient list. | SaveMedicineRequest | 200 MedicineDto |

## Auth

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `POST` | `/api/auth/confirm-email` | Public | Confirms an email address using the token from the confirmation link. | ConfirmEmailRequest | 200 |
| `POST` | `/api/auth/forgot-password` | Public | Starts password recovery. Always returns 202, so it does not reveal which emails exist. | ForgotPasswordRequest | 200 |
| `POST` | `/api/auth/google` | Public | Signs in with the ID token from Google's button, creating the account the first time. | GoogleLoginRequest | 200 AuthResult |
| `POST` | `/api/auth/login` | Public | Signs in and returns an access token and a refresh token. Limited to 5 attempts per IP per 15 minutes. | LoginRequest | 200 AuthResult |
| `GET` | `/api/auth/providers` | Public | How people can sign in here: the Google client id (null when Google is off) and whether email sign-up is open. |  | 200 AuthProvidersDto |
| `POST` | `/api/auth/refresh` | Public | Exchanges a valid refresh token for a new token pair (the old refresh token is replaced). | RefreshRequest | 200 AuthResult |
| `POST` | `/api/auth/register` | Public | Creates a DonorSeeker account and sends a confirmation email. | RegisterRequest | 200 |
| `POST` | `/api/auth/reset-password` | Public | Sets a new password using the reset token and ends existing sessions. | ResetPasswordRequest | 200 |

## Blood

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `GET` | `/api/blood/donor` | Signed in | The caller's donor registration and when they can donate again. 404 when not registered. |  | 200 BloodDonorDto |
| `PUT` | `/api/blood/donor` | Signed in | Registers the caller as a blood donor, or updates the registration (type, area, availability, last donation). | RegisterDonorRequest | 200 BloodDonorDto |
| `POST` | `/api/blood/requests` | Signed in | Posts a blood request at a hospital. Every available donor with a compatible blood type inside the radius (default 25 km) who is past the 90-day waiting period is alerted; critical requests also by SMS. | CreateBloodRequest | 200 BloodRequestDto |
| `GET` | `/api/blood/requests/mine` | Signed in | The caller's blood requests, newest first, with how many donors were alerted and responded. |  | 200 BloodRequestDto[] |
| `GET` | `/api/blood/requests/nearby` | Signed in | Open requests the calling donor can answer, most urgent then nearest first. No requester identity is shown. |  | 200 NearbyBloodRequestDto[] |
| `PUT` | `/api/blood/requests/{id}/close` | Signed in | Closes one of the caller's open requests as fulfilled or cancelled. | CloseBloodRequest | 200 |
| `GET` | `/api/blood/requests/{id}/responses` | Signed in | The donors who answered one of the caller's requests, nearest first, with their phone numbers. |  | 200 BloodResponderDto[] |
| `POST` | `/api/blood/requests/{id}/responses` | Signed in | The calling donor answers an open request (once). Their name and phone become visible to the requester. | RespondToBloodRequest | 200 |

## Catalog

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `GET` | `/api/catalog/categories` | Public | Lists medicine categories and whether each one is prescription-only. |  | 200 CategoryDto[] |
| `GET` | `/api/catalog/equipment-types` | Public | Lists equipment types such as wheelchair or crutches. |  | 200 EquipmentTypeDto[] |
| `GET` | `/api/catalog/medicines` | Public | Searches medicines by brand name or active ingredient, optionally within one category. Results are paged (page starts at 1, page size is capped at 50). |  | 200 MedicineDto[] |
| `GET` | `/api/catalog/medicines/{id}` | Public | Gets one medicine with its ingredients and strengths. Returns 404 when it does not exist. |  | 200 MedicineDto |
| `GET` | `/api/catalog/medicines/{id}/alternatives` | Public | Medicines with exactly the same active ingredients and strengths (FR-019), each with the number of matching listings available now. Returns 404 when the medicine does not exist. |  | 200 AlternativeMedicineDto[] |

## Chat

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `GET` | `/api/chat/threads` | Signed in | The caller's chats (one per accepted request), newest first. |  | 200 ChatThreadDto[] |
| `GET` | `/api/chat/threads/{threadId}/messages` | Signed in | Messages of a chat, oldest first. Returns 404 when the caller is not part of it. |  | 200 ChatMessageDto[] |
| `POST` | `/api/chat/threads/{threadId}/messages` | Signed in | Sends a message (up to 2000 characters). It is also pushed to everyone connected to the chat through the hub. Returns 404 when the caller is not part of the chat. | SendMessageInput | 200 ChatMessageDto |

## Consultations

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `POST` | `/api/consultations` | Signed in | Asks a question. `acceptDisclaimer` must be true. When the text contains emergency warning signs, the question is still saved, but the response has `isEmergency = true` and a message to call the ambulance (123) that the app must show first. | CreateConsultationRequest | 200 CreateConsultationResult |
| `GET` | `/api/consultations/disclaimer` | Public | The medical disclaimer the patient must accept, and the ambulance number. |  | 200 DisclaimerDto |
| `GET` | `/api/consultations/mine` | Signed in | The caller's questions and sessions, newest first. |  | 200 ConsultationDto[] |
| `GET` | `/api/consultations/mine/{id}` | Signed in | One of the caller's consultations. Returns 404 for anyone else's. |  | 200 ConsultationDto |
| `GET` | `/api/consultations/specialties` | Public | The specialties a question can be sent to. |  | 200 string[] |
| `POST` | `/api/consultations/{id}/attachments` | Signed in | Adds a private file (JPEG, PNG, WebP or PDF, up to 10 MB, at most 5) to one of the caller's open consultations. Files are never public: they are downloaded through the attachment endpoint with the access token. | file (multipart) | 200 AttachmentDto |
| `GET` | `/api/consultations/{id}/attachments/{attachmentId}` | Signed in | Downloads an attachment. Only the patient and the doctors who may see the consultation get it; anyone else gets 404. |  | 200 |
| `PUT` | `/api/consultations/{id}/close` | Signed in | Closes one of the caller's questions. Returns 409 when it is already closed. |  | 200 |
| `PUT` | `/api/consultations/{id}/health-profile-sharing` | Signed in | Lets the doctor in charge read the caller's health profile for this consultation only, or stops it. Sharing is off by default. | ShareHealthProfileRequest | 200 |
| `POST` | `/api/consultations/{id}/rating` | Signed in | Rates the doctor who answered or held one of the caller's consultations (1–5, once per consultation). The doctor's trust score and profile rating are updated. | RateDoctorRequest | 200 |

## Dependents

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `GET` | `/api/dependents` | Signed in | Lists the caller's dependents. |  | 200 Dependent[] |
| `POST` | `/api/dependents` | Signed in | Adds a dependent. | DependentRequest | 200 Dependent |
| `DELETE` | `/api/dependents/{id}` | Signed in | Removes a dependent the caller owns. |  | 200 |
| `PUT` | `/api/dependents/{id}` | Signed in | Renames a dependent the caller owns. | DependentRequest | 200 |

## Doctors

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `GET` | `/api/doctor/consultations` | Signed in | Consultations the calling doctor is in charge of, newest first. |  | 200 DoctorConsultationDto[] |
| `GET` | `/api/doctor/consultations/{id}` | Signed in | A consultation in the doctor's queue or charge, with files and answers. 404 otherwise. |  | 200 DoctorConsultationDto |
| `POST` | `/api/doctor/consultations/{id}/answers` | Signed in | Answers a question (up to 4000 characters). The first answer puts the doctor in charge; follow-ups come from the same doctor only (409 for others). The patient is notified. | AnswerRequest | 200 AnswerDto |
| `GET` | `/api/doctor/consultations/{id}/health-profile` | Signed in | The patient's health profile, when they shared it on this consultation and the caller is the doctor in charge. 404 otherwise. |  | 200 SharedHealthProfileDto |
| `GET` | `/api/doctor/queue` | Signed in | The calling doctor's queue: open questions of their specialty that nobody took yet, emergencies first, then oldest first. Returns 403 for users without a verified doctor profile. |  | 200 DoctorQueueItemDto[] |
| `GET` | `/api/doctors` | Public | Verified doctors, optionally of one specialty, best rated first. |  | 200 DoctorProfileDto[] |
| `GET` | `/api/doctors/{userId}` | Public | A doctor's public profile: specialty, experience, average rating and answered consultations. |  | 200 DoctorProfileDto |

## Files

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `GET` | `/api/files/{name}` | Public | Gets a stored photo by file name. Returns 404 when it does not exist. |  | 200 |

## Handovers

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `GET` | `/api/partner/handovers` | Signed in | Reserved listings that go through the caller's partner pharmacy. Returns 403 for anyone who is not a verified pharmacy. |  | 200 PartnerHandoverDto[] |
| `PUT` | `/api/partner/handovers/{listingId}/received` | Signed in | The pharmacy received the medicine and checked it. The listing becomes AwaitingVerification and gets the Pharmacy Verified badge. Returns 409 unless the listing is Reserved. |  | 200 |
| `POST` | `/api/requests/{id}/confirm-handover` | Signed in | Completes the donation with the code the seeker shows. The donor enters it for in-person and pickup handovers; the partner pharmacy enters it for partner handovers, after it has received the medicine. Returns 400 for a wrong code, and 409 once five wrong codes have locked the handover. | ConfirmHandoverInput | 200 |

## Impact

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `GET` | `/api/impact` | Public | Returns the number of donors, verified doctors and verified partners. |  | 200 ImpactStats |

## Listings

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `GET` | `/api/listings` | Signed in | Searches available listings. Matches the medicine name, any active ingredient or the equipment type. Medicine listings with fewer than two photos are hidden (FR-009). |  | 200 PublicListingDto[] |
| `POST` | `/api/listings` | Signed in | Creates a donation listing (medicine or equipment). The new listing starts as Available. | CreateListingRequest | 200 ListingDto |
| `GET` | `/api/listings/mine` | Signed in | Lists the caller's listings, newest first. Optionally filter by status. |  | 200 ListingDto[] |
| `GET` | `/api/listings/mine/impact` | Signed in | The caller's impact counter: completed, active and total donations. |  | 200 DonorImpactDto |
| `GET` | `/api/listings/mine/{id}` | Signed in | Gets one of the caller's listings. Returns 404 for a listing that is missing or owned by someone else. |  | 200 ListingDto |
| `DELETE` | `/api/listings/{id}` | Signed in | Cancels an Available or Paused listing the caller owns. The listing stays in the history as Cancelled. |  | 200 |
| `GET` | `/api/listings/{id}` | Signed in | Gets a listing as other users see it: the district, never the exact address (FR-014). Pass lat and lng to get the distance in km. Returns 404 for listings that are not available. |  | 200 PublicListingDto |
| `PUT` | `/api/listings/{id}` | Signed in | Edits an Available or Paused listing the caller owns. Returns 409 for any other state. | UpdateListingRequest | 200 ListingDto |
| `POST` | `/api/listings/{id}/images` | Signed in | Uploads a photo for the caller's listing (JPEG, PNG or WebP, up to 5 MB, at most 5 photos). Medicine listings need at least two photos (FR-009). | file (multipart) | 200 ListingDto |
| `DELETE` | `/api/listings/{id}/images/{imageId}` | Signed in | Removes a photo from the caller's listing. |  | 200 |
| `PUT` | `/api/listings/{id}/pause` | Signed in | Pauses an Available listing so it stops appearing in search. Returns 409 for any other state. |  | 200 ListingDto |
| `PUT` | `/api/listings/{id}/resume` | Signed in | Resumes a Paused listing. The safety rules are checked again (for example the expiry date). Returns 409 for any other state. |  | 200 ListingDto |

## Needs

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `GET` | `/api/needs` | Signed in | The board donors browse: active requests, most urgent first then newest. It shows the medicine, urgency and governorate only, never who asked or where exactly. |  | 200 PublicNeedDto[] |
| `POST` | `/api/needs` | Signed in | Posts a "Medicine Needed" request. Lat and lng go together; the radius (default 25 km) needs them. Limits: one active request per medicine and at most 5 active requests per user. | CreateNeedRequest | 200 NeedDto |
| `GET` | `/api/needs/mine` | Signed in | The caller's own requests, newest first. |  | 200 NeedDto[] |
| `PUT` | `/api/needs/{id}/fulfill` | Signed in | Closes one of the caller's requests because the medicine was found. Returns 409 when it is already closed. |  | 200 |

## Notifications

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `GET` | `/api/notifications` | Signed in | The caller's notifications, newest first. |  | 200 NotificationDto[] |
| `PUT` | `/api/notifications/read-all` | Signed in | Marks all of the caller's notifications as read. |  | 200 UnreadCountDto |
| `GET` | `/api/notifications/unread-count` | Signed in | How many notifications the caller has not read, for the bell badge. |  | 200 UnreadCountDto |
| `PUT` | `/api/notifications/{id}/read` | Signed in | Marks one notification as read. Returns 404 for anyone else's. |  | 200 |

## Ocr

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `POST` | `/api/ocr/pack` | Signed in | Reads a photo of a medicine pack and suggests the medicine, strength and expiry date. Photo: JPEG, PNG or WebP, up to 5 MB, never stored. Every value is a suggestion for the donor to confirm. `medicineId` is set only when one medicine matched clearly; otherwise pick from `candidates`. | file (multipart) | 200 PackScanDto |

## Otp

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `POST` | `/api/otp/send` | Signed in | Sends a 6-digit verification code by SMS to the given phone number. Limited by the auth rate limit. | OtpSendRequest | 200 |
| `POST` | `/api/otp/verify` | Signed in | Confirms the phone number with the code. Limited by the auth rate limit. | OtpVerifyRequest | 200 |

## Profile

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `POST` | `/api/profile/doctor` | Signed in | Creates the caller's doctor profile. It stays unverified until an admin approves a document. | DoctorProfileRequest | 200 DoctorProfile |
| `GET` | `/api/profile/health` | Signed in | Returns the caller's private health profile, creating an empty one on first use. |  | 200 HealthProfile |
| `PUT` | `/api/profile/health` | Signed in | Updates the caller's health profile. | UpdateHealthProfileRequest | 200 HealthProfile |
| `POST` | `/api/profile/partner` | Signed in | Creates the caller's partner profile. It stays unverified until an admin approves a document. | PartnerProfileRequest | 200 PartnerProfile |

## Reports

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `POST` | `/api/reports` | Signed in | Files a report. Admins review it through the admin panel. | ReportRequest | 200 Report |

## Requests

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `GET` | `/api/listings/{listingId}/requests` | Signed in | The requests on one of the caller's own listings. Returns 404 for a listing that is not theirs. |  | 200 IncomingRequestDto[] |
| `POST` | `/api/listings/{listingId}/requests` | Signed in | Requests a listing (multipart form). The listing must be Available or Requested and not the caller's own. Limits: at most 3 pending requests per user, and a few minutes between requests (returns 400). A prescription photo (JPEG, PNG or WebP, up to 5 MB) is required for prescription-only medicines. | file (multipart) | 200 RequestDto |
| `GET` | `/api/requests/mine` | Signed in | The caller's own requests, newest first. Optionally filter by status. |  | 200 RequestDto[] |
| `PUT` | `/api/requests/{id}/accept` | Signed in | The donor accepts a pending request on their own listing. The listing is reserved, the other pending requests are declined and a chat opens, all in one transaction. Returns 409 when it cannot be accepted. |  | 200 AcceptedRequestDto |
| `PUT` | `/api/requests/{id}/decline` | Signed in | The donor declines a pending request on their own listing. Returns 409 when it is not pending. |  | 200 |
| `GET` | `/api/requests/{id}/handover` | Signed in | Handover details of an accepted request: the chat thread and the location the handover method reveals (Pickup: the donor's address; PartnerPharmacy: the pharmacy; InPerson: none, agree in chat). Only the seeker and the donor can read it. |  | 200 HandoverInfoDto |
| `GET` | `/api/requests/{id}/prescription` | Signed in | The prescription photo of a request. Only the seeker who sent it and the donor of the listing can open it; anyone else gets 404. |  | 200 |
| `PUT` | `/api/requests/{id}/withdraw` | Signed in | Withdraws a pending request. Returns 409 for any other state. |  | 200 |

## Reviews

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `POST` | `/api/reviews` | Signed in | Rates another user from 1 to 5. Updates the reviewee's trust score. | ReviewRequest | 200 Review |

## Sessions

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `PUT` | `/api/doctor/consultations/{consultationId}/complete` | Signed in | The doctor completes a booked session with a summary for the patient (up to 4000 characters). The session chat becomes read-only and the patient is notified. | CompleteSessionRequest | 200 |
| `GET` | `/api/doctor/slots` | Signed in | The calling doctor's slots from from (default: now), earliest first, with the booked session id. |  | 200 SlotDto[] |
| `POST` | `/api/doctor/slots` | Signed in | A verified doctor offers a slot (15 to 120 minutes, in the future, up to 60 days ahead, not overlapping). | CreateSlotRequest | 200 SlotDto |
| `DELETE` | `/api/doctor/slots/{id}` | Signed in | Removes one of the calling doctor's free slots. Returns 409 when it is booked. |  | 200 |
| `PUT` | `/api/sessions/{consultationId}/cancel` | Signed in | The patient or the doctor cancels a booked session before it starts. The slot is freed and the other side is notified. |  | 200 |
| `GET` | `/api/slots` | Public | Free future slots of verified doctors, earliest first (at most 200). |  | 200 AvailableSlotDto[] |
| `POST` | `/api/slots/{id}/book` | Signed in | Books a free slot as a session with that doctor (`acceptDisclaimer` must be true). The doctor is notified. Returns 409 when the slot was just taken. | BookSessionRequest | 200 BookSessionResult |

## Shortages

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `GET` | `/api/shortages/heatmap` | Public | Demand (active medicine needs by urgency, open blood requests) and supply (available listings) per governorate, worst first. `intensity` (0–1) is the colour for the map. Pass `medicineId` to see one medicine. Clients may cache the response for 5 minutes. |  | 200 ShortageHeatmapDto |

## Triage

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `POST` | `/api/triage` | Signed in | Runs one triage step. Send the symptoms and every follow-up answer so far (the endpoint keeps no state). The reply is either `followUpQuestion` (ask it, then call again with the answer appended) or a recommendation (`specialty`, `urgency`, `advice`). `isEmergency = true` means: show the ambulance message and stop. `source` is `ai` or `rules` (fallback). Limited to 30 calls per user every 10 minutes. | TriageRequest | 200 TriageResult |

## Verification

| Method | Path | Access | Description | Body | Returns |
|---|---|---|---|---|---|
| `POST` | `/api/verification` | Signed in | Submits a license or pharmacy document for admin review. | SubmitVerificationRequest | 200 VerificationDocument |

## Models

Request and response shapes. Field names are camelCase in JSON; enums are sent as strings.

- **AcceptedRequestDto**: `requestId`: integer, `listingId`: integer, `chatThreadId`: integer, `declinedOthers`: integer
- **AccountStatus** (enum): `Active`, `Warned`, `Suspended`, `Blocked`
- **AccountStatusRequest**: `status`: AccountStatus
- **AddIngredientRequest**: `name`: string
- **AlternativeMedicineDto**: `medicine`: MedicineDto, `availableListings`: integer
- **AnswerDto**: `id`: integer, `doctorId`: string, `doctorName`: string, `content`: string, `createdAt`: string
- **AnswerRequest**: `content`: string
- **AttachmentDto**: `id`: integer, `contentType`: string, `url`: string, `uploadedAt`: string
- **AuditLog**: `id`: integer, `userId`: string, `action`: string, `entityType`: string, `entityId`: string, `timestamp`: string
- **AuthProvidersDto**: `googleClientId`: string, `emailSignUp`: boolean
- **AuthResult**: `accessToken`: string, `accessTokenExpiresAt`: string, `refreshToken`: string
- **AvailableSlotDto**: `id`: integer, `doctorId`: string, `doctorName`: string, `specialty`: string, `startsAt`: string, `endsAt`: string
- **BanResultDto**: `activeIngredientId`: integer, `cancelledListings`: integer
- **BloodDonorDto**: `bloodType`: string, `governorate`: string, `lat`: number, `lng`: number, `isAvailable`: boolean, `lastDonationDate`: string, `canDonateFrom`: string
- **BloodRequestDto**: `id`: integer, `bloodType`: string, `units`: integer, `hospitalName`: string, `governorate`: string, `radiusKm`: integer, `urgency`: NeedUrgency, `note`: string, `status`: BloodRequestStatus, `alertedDonors`: integer, `responsesCount`: integer, `createdAt`: string
- **BloodRequestStatus** (enum): `Open`, `Fulfilled`, `Cancelled`
- **BloodResponderDto**: `responseId`: integer, `donorName`: string, `phoneNumber`: string, `bloodType`: string, `distanceKm`: number, `message`: string, `createdAt`: string
- **BookSessionRequest**: `title`: string, `symptoms`: string, `dependentId`: integer, `acceptDisclaimer`: boolean
- **BookSessionResult**: `consultationId`: integer, `slotId`: integer, `startsAt`: string, `endsAt`: string, `isEmergency`: boolean, `emergencyMessage`: string
- **CategoryDto**: `id`: integer, `name`: string, `requiresPrescription`: boolean
- **ChatMessageDto**: `id`: integer, `threadId`: integer, `senderId`: string, `senderName`: string, `content`: string, `sentAt`: string
- **ChatThreadDto**: `threadId`: integer, `requestId`: integer, `listingId`: integer, `itemName`: string, `otherPartyName`: string, `createdAt`: string
- **CloseBloodRequest**: `fulfilled`: boolean
- **CompleteSessionRequest**: `summary`: string
- **ConfirmEmailRequest**: `userId`: string, `token`: string
- **ConfirmHandoverInput**: `code`: string
- **ConsultationDto**: `id`: integer, `kind`: ConsultationKind, `specialty`: string, `title`: string, `symptoms`: string, `isAnonymous`: boolean, `isEmergency`: boolean, `dependentId`: integer, `status`: ConsultationStatus, `createdAt`: string, `scheduledAt`: string, `doctorId`: string, `doctorName`: string, `shareHealthProfile`: boolean, `summary`: string, `threadId`: integer, `attachments`: AttachmentDto[], `answers`: AnswerDto[]
- **ConsultationKind** (enum): `Question`, `Session`
- **ConsultationStatus** (enum): `Open`, `Answered`, `Closed`, `Booked`, `Completed`, `Cancelled`
- **CreateBloodRequest**: `bloodType`: string, `units`: integer, `hospitalName`: string, `governorate`: string, `lat`: number, `lng`: number, `radiusKm`: integer, `urgency`: NeedUrgency, `note`: string
- **CreateConsultationRequest**: `specialty`: string, `title`: string, `symptoms`: string, `isAnonymous`: boolean, `dependentId`: integer, `acceptDisclaimer`: boolean
- **CreateConsultationResult**: `consultation`: ConsultationDto, `isEmergency`: boolean, `emergencyMessage`: string, `warningSigns`: string[]
- **CreateListingRequest**: `listingType`: ListingType, `medicineId`: integer, `equipmentTypeId`: integer, `quantity`: integer, `expiryDate`: string, `condition`: string, `location`: string, `locationLat`: number, `locationLng`: number, `district`: string, `governorate`: string, `handoverMethod`: HandoverMethod, `partnerId`: integer
- **CreateNeedRequest**: `medicineId`: integer, `urgency`: NeedUrgency, `governorate`: string, `lat`: number, `lng`: number, `radiusKm`: integer
- **CreateSlotRequest**: `startsAt`: string, `durationMinutes`: integer
- **Dependent**: `id`: integer, `userId`: string, `name`: string
- **DependentRequest**: `name`: string
- **DisclaimerDto**: `text`: string, `emergencyNumber`: string
- **DoctorConsultationDto**: `id`: integer, `kind`: ConsultationKind, `specialty`: string, `title`: string, `symptoms`: string, `patientName`: string, `isEmergency`: boolean, `status`: ConsultationStatus, `createdAt`: string, `scheduledAt`: string, `healthProfileShared`: boolean, `summary`: string, `threadId`: integer, `attachments`: AttachmentDto[], `answers`: AnswerDto[]
- **DoctorProfile**: `id`: integer, `userId`: string, `specialty`: string, `experienceYears`: integer, `isVerified`: boolean
- **DoctorProfileDto**: `userId`: string, `name`: string, `specialty`: string, `experienceYears`: integer, `isVerified`: boolean, `averageRating`: number, `ratingsCount`: integer, `answeredCount`: integer
- **DoctorProfileRequest**: `specialty`: string, `experienceYears`: integer
- **DoctorQueueItemDto**: `id`: integer, `specialty`: string, `title`: string, `symptoms`: string, `patientName`: string, `isEmergency`: boolean, `attachmentCount`: integer, `createdAt`: string
- **DonorImpactDto**: `completed`: integer, `active`: integer, `total`: integer
- **EquipmentTypeDto**: `id`: integer, `name`: string
- **ForgotPasswordRequest**: `email`: string
- **GoogleLoginRequest**: `idToken`: string
- **GovernorateShortageDto**: `governorate`: string, `normalNeeds`: integer, `urgentNeeds`: integer, `criticalNeeds`: integer, `openBloodRequests`: integer, `availableListings`: integer, `demand`: integer, `intensity`: number, `topMedicines`: string[]
- **HandoverInfoDto**: `requestId`: integer, `listingId`: integer, `chatThreadId`: integer, `method`: HandoverMethod, `location`: RevealedLocationDto, `code`: string
- **HandoverMethod** (enum): `InPerson`, `Pickup`, `PartnerPharmacy`
- **HealthProfile**: `id`: integer, `userId`: string, `bloodType`: string, `chronicConditions`: string, `currentMedications`: string, `isPrivate`: boolean
- **ImpactStats**: `donorSeekers`: integer, `verifiedDoctors`: integer, `verifiedPartners`: integer
- **IncomingRequestDto**: `id`: integer, `seekerName`: string, `seekerTrustScore`: number, `quantity`: integer, `message`: string, `dependentName`: string, `hasPrescription`: boolean, `status`: RequestStatus, `createdAt`: string
- **IngredientDto**: `id`: integer, `name`: string, `isBanned`: boolean, `medicineCount`: integer
- **ListingDto**: `id`: integer, `listingType`: ListingType, `medicineId`: integer, `equipmentTypeId`: integer, `itemName`: string, `quantity`: integer, `expiryDate`: string, `condition`: string, `location`: string, `locationLat`: number, `locationLng`: number, `district`: string, `governorate`: string, `handoverMethod`: HandoverMethod, `partnerId`: integer, `status`: ListingStatus, `isPharmacyVerified`: boolean, `createdAt`: string, `imageUrls`: string[]
- **ListingImageType** (enum): `Pack`, `ExpiryLabel`
- **ListingSort** (enum): `Newest`, `Nearest`, `ExpirySoonest`
- **ListingStatus** (enum): `Available`, `Requested`, `Reserved`, `AwaitingVerification`, `Completed`, `Cancelled`, `Expired`, `Paused`
- **ListingType** (enum): `Medicine`, `Equipment`
- **LoginRequest**: `email`: string, `password`: string
- **MedicineCandidateDto**: `id`: integer, `brandName`: string
- **MedicineDto**: `id`: integer, `brandName`: string, `categoryId`: integer, `categoryName`: string, `requiresPrescription`: boolean, `isColdChain`: boolean, `ingredients`: MedicineIngredientDto[]
- **MedicineIngredientDto**: `activeIngredientId`: integer, `name`: string, `strength`: string
- **NearbyBloodRequestDto**: `id`: integer, `bloodType`: string, `units`: integer, `hospitalName`: string, `governorate`: string, `urgency`: NeedUrgency, `note`: string, `distanceKm`: number, `alreadyResponded`: boolean, `createdAt`: string
- **NeedDto**: `id`: integer, `medicineId`: integer, `medicineName`: string, `urgency`: NeedUrgency, `governorate`: string, `lat`: number, `lng`: number, `radiusKm`: integer, `status`: NeedStatus, `createdAt`: string
- **NeedStatus** (enum): `Active`, `Fulfilled`
- **NeedUrgency** (enum): `Normal`, `Urgent`, `Critical`
- **NotificationDto**: `id`: integer, `type`: NotificationType, `title`: string, `body`: string, `link`: string, `isRead`: boolean, `createdAt`: string
- **NotificationType** (enum): `General`, `RequestReceived`, `RequestAccepted`, `RequestDeclined`, `ConsultationAnswered`, `SessionBooked`, `SessionCancelled`, `SessionCompleted`, `BloodRequestNearby`, `BloodResponseReceived`, `MedicineAvailable`, `ListingExpiring`, `ListingExpired`, `ReservationReleased`
- **OtpSendRequest**: `phoneNumber`: string
- **OtpVerifyRequest**: `phoneNumber`: string, `code`: string
- **PackScanDto**: `medicineId`: integer, `medicineName`: string, `matchedBy`: string, `strengths`: string[], `expiryDate`: string, `candidates`: MedicineCandidateDto[], `confidence`: number, `rawText`: string
- **PartnerHandoverDto**: `listingId`: integer, `requestId`: integer, `itemName`: string, `quantity`: integer, `expiryDate`: string, `status`: ListingStatus, `seekerName`: string
- **PartnerProfile**: `id`: integer, `userId`: string, `partnerType`: PartnerType, `name`: string, `locationLat`: number, `locationLng`: number, `isVerified`: boolean
- **PartnerProfileRequest**: `partnerType`: PartnerType, `name`: string, `locationLat`: number, `locationLng`: number
- **PartnerType** (enum): `Pharmacy`, `Charity`, `Clinic`
- **PublicListingDto**: `id`: integer, `listingType`: ListingType, `medicineId`: integer, `equipmentTypeId`: integer, `itemName`: string, `quantity`: integer, `expiryDate`: string, `condition`: string, `district`: string, `governorate`: string, `handoverMethod`: HandoverMethod, `isPharmacyVerified`: boolean, `createdAt`: string, `distanceKm`: number, `imageUrls`: string[], `areaLat`: number, `areaLng`: number
- **PublicNeedDto**: `id`: integer, `medicineId`: integer, `medicineName`: string, `urgency`: NeedUrgency, `governorate`: string, `createdAt`: string
- **RateDoctorRequest**: `rating`: integer
- **RefreshRequest**: `userId`: string, `refreshToken`: string
- **RegisterDonorRequest**: `bloodType`: string, `governorate`: string, `lat`: number, `lng`: number, `isAvailable`: boolean, `lastDonationDate`: string
- **RegisterRequest**: `email`: string, `password`: string, `fullName`: string
- **Report**: `id`: integer, `reporterId`: string, `targetType`: ReportTargetType, `targetId`: string, `reason`: string, `status`: ReportStatus, `createdAt`: string
- **ReportDecisionRequest**: `uphold`: boolean
- **ReportRequest**: `targetType`: ReportTargetType, `targetId`: string, `reason`: string
- **ReportStatus** (enum): `Open`, `Upheld`, `Dismissed`
- **ReportTargetType** (enum): `User`, `Listing`, `Question`, `Message`
- **RequestDto**: `id`: integer, `listingId`: integer, `itemName`: string, `quantity`: integer, `message`: string, `dependentId`: integer, `hasPrescription`: boolean, `status`: RequestStatus, `createdAt`: string
- **RequestStatus** (enum): `Pending`, `Accepted`, `Declined`, `Withdrawn`
- **ResetPasswordRequest**: `email`: string, `token`: string, `newPassword`: string
- **RespondToBloodRequest**: `message`: string
- **RevealedLocationDto**: `description`: string, `lat`: number, `lng`: number
- **Review**: `id`: integer, `reviewerId`: string, `revieweeId`: string, `rating`: integer, `createdAt`: string, `consultationId`: integer
- **ReviewRequest**: `revieweeId`: string, `rating`: integer
- **SaveCategoryRequest**: `name`: string, `requiresPrescription`: boolean
- **SaveMedicineIngredient**: `activeIngredientId`: integer, `strength`: string
- **SaveMedicineRequest**: `brandName`: string, `categoryId`: integer, `isColdChain`: boolean, `ingredients`: SaveMedicineIngredient[]
- **SendMessageInput**: `content`: string
- **ShareHealthProfileRequest**: `share`: boolean
- **SharedHealthProfileDto**: `bloodType`: string, `chronicConditions`: string, `currentMedications`: string
- **ShortageHeatmapDto**: `generatedAt`: string, `medicineId`: integer, `governorates`: GovernorateShortageDto[]
- **SlotDto**: `id`: integer, `startsAt`: string, `endsAt`: string, `isBooked`: boolean, `consultationId`: integer
- **SubmitVerificationRequest**: `fileUrl`: string
- **TriageRequest**: `symptoms`: string, `age`: integer, `answers`: TriageTurn[]
- **TriageResult**: `isEmergency`: boolean, `warningSigns`: string[], `followUpQuestion`: string, `specialty`: string, `urgency`: TriageUrgency, `advice`: string, `source`: string, `disclaimer`: string
- **TriageTurn**: `question`: string, `answer`: string
- **TriageUrgency** (enum): `Low`, `Medium`, `High`, `Emergency`
- **UnreadCountDto**: `count`: integer
- **UpdateHealthProfileRequest**: `bloodType`: string, `chronicConditions`: string, `currentMedications`: string, `isPrivate`: boolean
- **UpdateListingRequest**: `quantity`: integer, `expiryDate`: string, `condition`: string, `location`: string, `locationLat`: number, `locationLng`: number, `district`: string, `governorate`: string, `handoverMethod`: HandoverMethod, `partnerId`: integer
- **UserSummary**: `id`: string, `email`: string, `fullName`: string, `status`: AccountStatus, `trustScore`: number
- **VerificationDecisionRequest**: `approve`: boolean, `rejectionReason`: string
- **VerificationDocument**: `id`: integer, `userId`: string, `fileUrl`: string, `status`: VerificationStatus, `rejectionReason`: string, `reviewedAt`: string, `createdAt`: string
- **VerificationStatus** (enum): `Pending`, `Approved`, `Rejected`

`*` = required.
