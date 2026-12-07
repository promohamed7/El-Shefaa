# Shefaa FE2 — Care & Admin
## To Run
Requires Node.js 20+.

```bash
npm install
npm run dev
```

## Build and test

```bash
npm run build
npx playwright install chromium
npm run test:e2e
```

## Team-dependent handoffs still required
1. Connect the FE1 shared design system, API client, authentication and reusable chat component.
2. Confirm and integrate BE1/BE3 API contracts; enforce authorization on the server.
3. Connect SignalR notifications and real session chat.
4. Validate clinical/emergency copy and privacy requirements with the team.
5. Configure and deploy to Azure Static Web Apps with BE1.

