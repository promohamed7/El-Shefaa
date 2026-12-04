# BE3-02: Notifications (in-app, real time)

Every module tells users about events through one service, `INotificationService`. A notification is **saved first** (so it is never lost and shows in the notifications center), then **delivered** in real time through SignalR. BE3-07 adds email and SMS behind the same service.

## Model
`Notification`: user, type, title, body, optional client link, read flag, created and read time. Migration: `AddNotifications`. Deleting a user deletes their notifications.

`NotificationType`: `RequestReceived`, `RequestAccepted`, `RequestDeclined`, `ConsultationAnswered`, `SessionBooked`, `SessionCancelled`, `SessionCompleted`, `BloodRequestNearby`, `BloodResponseReceived`, `MedicineAvailable`, `ListingExpiring`, `ListingExpired`, `ReservationReleased`, `General`.

## REST
| Method | Route | Purpose |
|---|---|---|
| GET | `/api/notifications?unreadOnly=&page=&pageSize=` | The caller's notifications, newest first |
| GET | `/api/notifications/unread-count` | `{ count }` for the bell badge |
| PUT | `/api/notifications/{id}/read` | Mark one as read (404 for someone else's) |
| PUT | `/api/notifications/read-all` | Mark all as read |

## Hub: `/hubs/notifications`
1. Connect with `?access_token=<jwt>` (same as the chat hub; `Program.cs` already reads it for `/hubs` paths).
2. Listen for `ReceiveNotification`: `{ id, type, title, body, link, isRead, createdAt }`.
3. The client sends nothing. The server uses `Clients.User(userId)`, so every open tab of the user gets it.

```ts
const connection = new HubConnectionBuilder()
  .withUrl(`${API}/hubs/notifications`, { accessTokenFactory: () => token })
  .withAutomaticReconnect()
  .build();
connection.on("ReceiveNotification", n => { toast(n.title); bumpBadge(); });
await connection.start();
```

## Who calls it
| Event | Recipient | Where |
|---|---|---|
| New donation request | donor | `RequestsController.Create` → `IDonationNotifications.RequestCreatedAsync` |
| Request accepted | seeker | `RequestsController.Accept` |
| Request declined because another was accepted | the other seekers | `RequestsController.Accept` (pending list read before accepting) |
| Request declined by the donor | seeker | `RequestsController.Decline` |
| Question answered, sessions, blood, jobs | see BE3-03 to BE3-08 | |

BE2's services were not changed: the API calls `IDonationNotifications` after BE2's service returns.

## Design notes
- **Delivery never breaks the action.** If a push fails, it is logged and the notification stays in the list.
- `INotificationPusher` is an interface in the services layer; the API implements it with `IHubContext<NotificationHub>` (`SignalRNotificationPusher`). Services stay free of ASP.NET, and tests use `NullNotificationPusher`.
- Title and body are stripped of HTML and truncated to the column sizes.

---

# BE3-07: Email and SMS channels (Strategy pattern)

`NotificationService` still saves every notification first. Delivery then goes through `NotificationDispatcher`, which asks each `INotificationChannel` whether the message is for it:

| Channel | When | Where to |
|---|---|---|
| `InAppChannel` | always | SignalR `/hubs/notifications` |
| `EmailChannel` | urgent messages, and `RequestAccepted`, `ConsultationAnswered`, `SessionBooked`, `SessionCancelled`, `SessionCompleted`, `BloodResponseReceived`, `ListingExpiring`, `ReservationReleased` | the user's **confirmed** email, with the full link (`App:BaseUrl` + link) |
| `SmsChannel` | urgent messages only (critical blood requests and their responses) | the user's **confirmed** phone (BE1-14 OTP) |

- A failing channel is logged and does not stop the others or the action that caused the notification.
- Adding a channel (for example web push) means one new class and one DI line; the services that send notifications do not change.
- `NotificationMessage.Urgent` marks time-critical messages.

## Providers
- **Email:** `SendGridEmailSender` calls the SendGrid v3 REST API with `HttpClient`, like BE1's Twilio sender (no extra package). It is registered when `SendGrid:ApiKey` is set and replaces BE1's `LoggingEmailSender`, so account confirmation and password reset emails use it too. Without a key, emails are written to the log (development).
- **SMS:** BE1's `ISmsSender` (Twilio when `Twilio:AccountSid` is set, otherwise the log).

## Configuration (user-secrets or App Service settings, never in appsettings.json)
```
SendGrid:ApiKey      = SG.xxxxx
SendGrid:FromEmail   = a sender verified in SendGrid
SendGrid:FromName    = Shefaa
Twilio:AccountSid / Twilio:AuthToken / Twilio:FromNumber   (BE1)
App:BaseUrl          = https://<frontend>
```
