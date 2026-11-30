# BE2-10: Chat (SignalR hub)

Real-time chat for accepted donation requests (ERD v1.2: ENT-016 ChatThread, ENT-017 ChatMessage). The thread is created when the donor accepts (BE2-09).

## Who can enter
Only the seeker and the donor of an **Accepted** request. Anyone else gets 404 (REST) or a "Chat not found" hub error. Consultation chats (BE3) will add their own rule to `ChatService.CanAccessAsync`; `ChatThread` already supports `ConsultationId`.

## REST
| Method | Route | Purpose |
|---|---|---|
| GET | `/api/chat/threads` | The caller's chats, newest first |
| GET | `/api/chat/threads/{id}/messages?beforeId=&take=` | History, oldest first (take 1 to 100, default 50) |
| POST | `/api/chat/threads/{id}/messages` | Send a message (also pushed to the hub group) |

## Hub: `/hubs/chat`
1. Connect with the JWT. Browsers cannot set the Authorization header on a WebSocket, so the hub reads `?access_token=<jwt>` (only for paths under `/hubs`).
2. Call `JoinThread(threadId)` to start receiving that thread.
3. Call `SendMessage(threadId, content)`; everyone who joined receives `ReceiveMessage` with `{ id, threadId, senderId, senderName, content, sentAt }`.
4. `LeaveThread(threadId)` stops receiving.

Messages are trimmed, stripped of HTML and limited to 2000 characters (400 for empty or too long). They are saved before they are pushed, so history always matches what was delivered.

## Changes to BE1's `Program.cs` (additive; tell BE1)
- `AddSignalR()` and `MapHub<ChatHub>("/hubs/chat")`.
- JWT bearer `OnMessageReceived` reads `access_token` for `/hubs` paths.
- CORS policy `Frontend` now calls `AllowCredentials()` (needed by the SignalR browser client; it works only with an explicit origin list, never `*`).

## Not done yet
- Typing indicators, read receipts, message delivery to offline users (notifications are BE3).
- The chat stays open after the handover is completed; close it if the team wants that.

- The hub itself (WebSocket) has not been tested end to end yet. The REST endpoints were. First real test comes with the frontend (FE1-08). If the connection fails, check the `access_token` query handling in `Program.cs` and the CORS `AllowCredentials()` policy first.