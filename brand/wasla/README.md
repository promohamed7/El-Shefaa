# Wasla (وصلة) – brand kit for the frontend

The product is called **Wasla / وصلة** ("a connection": donors to seekers, patients to doctors). This folder is everything the React app needs to look like it. The backend keeps its internal `Shefaa.*` names; users never see them.

Open `preview.html` in a browser to see the identity applied to our screens (triage, consultations, blood, heatmap) in both themes.

## What is here
| Path | What |
|---|---|
| `tokens.css` | Colours (light and dark), spacing, radii, type styles, motion, sizes, and the `@font-face` rules. The single source of truth. |
| `tokens.json` | The same tokens as data (for charts or JS). |
| `wasla-base.css` | Page, type, buttons, chips, cards, forms, notices, tables and logo classes built only from tokens. |
| `fonts/` | IBM Plex Sans Arabic 400/500/600/700 (Arabic and Latin; SIL Open Font License). |
| `logos/` | Arabic and Latin lockups, the و and W marks, each with an `-on-dark` file. |
| `symbols/` | `pin` (places, handover points, partner pharmacies), `deadline` (expiry dates), `community` (donors, volunteers). |
| `IDENTITY.md` | The full identity rules from the designers. Read it once. |
| `motion.md` | Motion tokens and rules. |

## Set-up in React (Vite)
1. Copy this folder to `src/brand/wasla/` (keep `fonts/` next to `tokens.css`: the font URLs are relative).
2. In `main.jsx`:
   ```js
   import "./brand/wasla/tokens.css";
   import "./brand/wasla/wasla-base.css";
   ```
3. In `index.html`:
   ```html
   <html lang="ar" dir="rtl" data-theme="light">
   <link rel="icon" href="/src/brand/wasla/logos/wasla-mark-waw.svg">
   <title>وصلة</title>
   ```
4. Theme switch: set `document.documentElement.dataset.theme = "dark" | "light"`. Light is the default for the app.
5. Use logical CSS only (`margin-inline-start`, `padding-inline`, `inset-inline-end`, `text-align: start`). Never `left`/`right`, so RTL and an English version both work.

## Rules that matter most
- **One lime thing per screen.** `btn--primary` (lime) is the one main action of the view. Everything else is `btn` or `btn--quiet`.
- **Never put text in lime on a light ground.** Lime is a fill with dark text on it.
- **Status = word + style, never colour alone.** "حرج" in `chip--alert`, not just a red dot.
- **No shadows at rest, no divider lines between sections.** Depth comes from `bg` → `surface` → `surface-sunken`. Only menus and dialogs get `--shadow-float`.
- **Pills** for buttons and chips, `radius-sm` for inputs, `radius-md` for cards.
- **Tap targets ≥ 44px** (`--size-target`).
- **Arabic text:** no `letter-spacing`, line-height already set by the type tokens, at most five type styles per screen, never below 13px.
- **Mixed scripts:** wrap numbers, blood types, emails and English terms in `<bdi>` inside Arabic lines (`<bdi>A+</bdi>`, `<bdi>123</bdi>`).
- **Logo:** Arabic lockup on Arabic screens, Latin on English ones, never both together. `-on-dark` files on dark grounds. Never recolour, stretch or put it on lime. Minimum 32px tall (lockup), 24px (mark). Use the files; never retype the name.
- **Dates:** the API returns UTC (`…Z`); show local time with Western digits (`25/11`).

## Our screens in the identity
| Backend value | Show as |
|---|---|
| Need/blood urgency `Critical` | `chip chip--alert` "حرج" |
| Urgency `Urgent` | `chip` "عاجل" |
| Urgency `Normal` | `chip` "عادي" |
| Consultation `Open` / `Answered` / `Closed` | `chip` "مفتوح" / "اتجاوب" / "مقفول" |
| Session `Booked` / `Completed` / `Cancelled` | `chip` "محجوز" / "خلصت" / "اتلغت" |
| New notification | `chip chip--new` "جديد" |
| `isEmergency: true` (question, booking, triage) | `notice notice--alert` at the top, before anything else, with the 123 message |
| Listing expires in ≤ 3 days | `deadline` symbol + `--alert` text with the date |
| Heatmap `intensity` 0–1 | bar or map fill in `--ink` over `--surface-sunken` (strength = intensity); add the number as text. Use `--alert` only for the top governorate, with a word. |
| Triage `urgency` | Low → link to ask a question; Medium → `btn--primary` "احجز جلسة"; High → notice "روح لدكتور النهارده"; Emergency → alert notice |

## Notification titles in Arabic
The API sends English titles. Show these instead, keyed by `type`, and keep the API `body` as detail:

| `type` | Title |
|---|---|
| `RequestReceived` | طلب جديد على تبرعك |
| `RequestAccepted` | طلبك اتقبل |
| `RequestDeclined` | طلبك اترفض |
| `ConsultationAnswered` | دكتور رد على سؤالك |
| `SessionBooked` | فيه جلسة اتحجزت |
| `SessionCancelled` | الجلسة اتلغت |
| `SessionCompleted` | الجلسة خلصت |
| `BloodRequestNearby` | حد قريب منك محتاج دم |
| `BloodResponseReceived` | متبرع رد على طلب الدم |
| `MedicineAvailable` | الدوا اللي محتاجه بقى متاح |
| `ListingExpiring` | الدوا اللي اتبرعت بيه هيخلص قريب |
| `ListingExpired` | الدوا اللي اتبرعت بيه خلص |
| `ReservationReleased` | الحجز اتلغى |
| `General` | إشعار |

## Not covered yet
- **Medical symbols** (medicine, blood drop, doctor, consultation, emergency) are not in the identity. The set was made for a student community, so its other symbols (job, internship, hackathon, …) are left out. New ones must follow "Symbols and iconography" in `IDENTITY.md` (48px grid, 3px ink outline, one vertical seam, ink left half and stone right half, no lime). Until then, use text labels rather than generic icons.
- **Backend texts** still say "Shefaa" in email subjects (`Shefaa: …`), SMS and the medical disclaimer. Change them in the backend when the team renames the product there.
