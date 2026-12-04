# BE3 for the frontend

What the React app needs to use the care and notification APIs. Full rules per feature: `docs/BE3-Consultations.md`, `BE3-Notifications.md`, `BE3-Blood.md`, `BE3-Jobs.md`, `BE3-Triage.md`, `BE3-Heatmap.md`. Swagger (`/swagger`) lists every endpoint with its XML comments.

## General
- **Auth:** `Authorization: Bearer <accessToken>` on REST calls. SignalR sends the token as `?access_token=` (use `accessTokenFactory`).
- **Dates:** all dates are UTC and end with `Z`. Send times with an offset (`2026-12-05T10:00:00+02:00`) or in UTC; show them in local time.
- **Errors:** ProblemDetails. 400 validation or rule broken (`detail` says why), 401 not signed in, 403 not allowed (for example, a doctor who is not verified yet), 404 not found or not yours, 409 conflict (slot just booked, already rated, …), 429 too many requests.
- **Enums** are strings (`"Open"`, `"Critical"`, …).

## Real-time
| Hub | Connect | Server → client | Client → server |
|---|---|---|---|
| Notifications | `/hubs/notifications` | `ReceiveNotification(notification)` | none |
| Chat (BE2, reused for sessions) | `/hubs/chat` | `ReceiveMessage(message)` | `JoinThread(threadId)`, `SendMessage(threadId, text)` |

```js
const hub = new HubConnectionBuilder()
  .withUrl(`${API}/hubs/notifications`, { accessTokenFactory: () => token })
  .withAutomaticReconnect().build();
hub.on("ReceiveNotification", n => { addToBell(n); bumpUnreadCount(); });
await hub.start();
```
On page load call `GET /api/notifications/unread-count` for the badge and `GET /api/notifications?unreadOnly=&page=&pageSize=` for the list. `PUT /api/notifications/{id}/read` and `PUT /api/notifications/read-all` mark them read.

Each notification has `type`, `title`, `body`, `link`, `isRead`, `createdAt`. `link` is a frontend route to open when the user taps it:

| Link | Page |
|---|---|
| `/consultations/{id}` | Patient: consultation or session details |
| `/doctor/consultations/{id}` | Doctor: consultation details |
| `/blood/requests/{id}` | Blood request (requester: responders; donor: request details) |
| `/listings/{id}`, `/listings/{id}/requests` | Listing, and the donor's incoming requests |
| `/requests/{id}` | Seeker's request |

## Flows
**Ask a doctor (FE: consultation form)**
1. Optional triage: `POST /api/triage` with `{ symptoms, age, answers: [] }`. If `followUpQuestion` is set, show it and call again with `{ question, answer }` appended. When `specialty` comes back, pre-fill the form. If `isEmergency`, show `advice` (call 123) first.
2. `GET /api/consultations/disclaimer` and `GET /api/consultations/specialties`.
3. `POST /api/consultations` (`acceptDisclaimer: true`). If the reply has `isEmergency`, show `emergencyMessage` first.
4. Files: `POST /api/consultations/{id}/attachments` (multipart `file`). Download through `GET /api/consultations/{id}/attachments/{attachmentId}` with the token (files are private; fetch as a blob).
5. The patient follows the question in `GET /api/consultations/mine` and rates the doctor with `POST /api/consultations/{id}/rating`.

**Doctor dashboard** (verified doctors only; others get 403 → show "verification pending"): `GET /api/doctor/queue`, `GET /api/doctor/consultations`, `POST /api/doctor/consultations/{id}/answers`, slots under `/api/doctor/slots`.

**Book a session:** `GET /api/slots?specialty=` → `POST /api/slots/{id}/book` → open the chat with `threadId` from `GET /api/consultations/mine/{id}` → the doctor ends it with `PUT /api/doctor/consultations/{id}/complete`. After completion the chat is read-only and `summary` is shown.

**Blood:** donors register with `PUT /api/blood/donor`. Requesters use `POST /api/blood/requests`, `GET /api/blood/requests/mine` and `GET /api/blood/requests/{id}/responses` (phone numbers). Donors use `GET /api/blood/requests/nearby` and `POST /api/blood/requests/{id}/responses`.

**Heatmap (public):** `GET /api/shortages/heatmap?medicineId=`. Colour each governorate by `intensity` (0–1). Use a fixed list of the 27 governorates in every form that asks for one, so names match.

## Rate limits
- `POST /api/triage`: 30 calls per user every 10 minutes.
- Login and password endpoints (BE1): 5 per IP every 15 minutes.
