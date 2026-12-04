# Wasla web app

The frontend for every feature of the Shefaa API: donations, needs and pharmacy handovers, triage, questions and booked
sessions, blood donation, chat, notifications, account and verification, the doctor's clinic, the partner pharmacy
desk and the admin pages. Arabic and English, light and dark. Design rules are in `DESIGN.md`, product context in
`PRODUCT.md`.

## Run

Start the API first (see the repository README), then:

```bash
cp .env.example .env.local   # set API_PROXY_TARGET to the API's address
npm install
npm run dev
```

The dev server proxies `/api` and `/hubs` to `API_PROXY_TARGET`, so the app and the API share an origin. For a
production build served from another origin, set `VITE_API_URL` before `npm run build`.

## Checks

```bash
npm run build          # type-check and bundle
npm run lint
npm run format:check
```

## Layout

- `src/api`: one typed client per API area, the response types (`types.ts`) and the query keys.
- `src/features/<area>`: the pages of each area; each area loads as its own chunk.
- `src/ui`: shared controls, feedback, layout, dialogs, the route track and pickers.
- `src/i18n`: the Arabic and English dictionaries (the compiler keeps their keys in step).
- `src/realtime`: the SignalR hubs for notifications and chat.
