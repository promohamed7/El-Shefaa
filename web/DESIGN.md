# Design

How the Wasla web app looks and moves, and why. The tokens, fonts, logos and symbols come from the brand kit in
`brand/wasla` and are not redefined here; this file records how the app uses them. Product context is in `PRODUCT.md`.

## The idea: a route

Wasla means "a connection". Every flow in the product is a short route between two people: a pack is photographed,
someone asks for it, the donor accepts, the seeker collects it with a code. The interface draws that route literally.

- The landing hero is a hand-drawn route whose stations name the donation steps; the end station is the one lime point.
- Every donation, request and consultation shows its own route (`RouteTrack`): stations that are done, the one you are
  at, and the ones still ahead. A declined or cancelled item ends its route early in clay.
- The route is the one orchestrated motion: it reveals with a `clip-path` wipe (700ms, ease-in-out, stations staggered,
  lime last). It plays once per page and not at all under `prefers-reduced-motion`.

## Colour

Olive, beige and lime share every page, in both themes, and each one has a job. (The brand kit keeps lime to one
place per view; the app uses it wherever something waits on the person, which can be more than one place.)

- **Olive frames.** It is the app talking: where you are (the band that holds the sub-nav and the page title) and what
  to do next (the next-step panel). In the light theme these are olive on a beige page; in the dark theme they flip
  to beige on an olive page. A `.ground` (and the band) swaps the theme's tokens for everything inside it, so buttons,
  chips and links inside keep working without overrides.
- **Beige holds content.** Your listings, questions, answers and forms sit on `--surface` in the page's own colour.
- **Lime is your move.** The active tab, the primary action, and anything waiting on the person looking at it: a row
  that needs you (`.rows__item--turn`), an answer you have not read, a question at the head of a doctor's queue
  (chip tone `signal`). Lime never marks something that is waiting on someone else.
- Status chips take their tone from the viewer: an answered question is lime for the patient (they should read it)
  and plain for the doctor (they are done); an open question is the reverse.
- Clay always comes with words (an error, an emergency, a declined request), never as colour alone.
- The dark top bar sits on `--bg` because the on-dark logo files carry their own olive-950 background. Switching theme
  suspends transitions for one frame so colours change together.

## Type

IBM Plex Sans Arabic for both scripts, from the brand kit's type scale (`--text-*`).

- No letter-spacing on Arabic. Nothing below 13px.
- Mixed-script values (an English medicine name in an Arabic sentence, an Arabic hospital name in an English
  notification) are wrapped in `<bdi>` or Unicode isolates (`isolateOtherScript`), so numbers and commas stay put.
- Lists are joined with the language's own separator (`t.common.sep`: "، " or ", "), never with middle dots.

## Shape and space

- Pills for every button, chip and choice; `--radius-md` for cards and panels; `--radius-sm` for inputs.
- No resting shadows. Raised things sit on `--surface`; sunken things on `--surface-sunken`.
- No divider rules or side stripes, except row lines inside data tables. Groups are separated by space.
- Every target is at least 44px (`--size-target`).
- Logical properties only (`inline`/`block`, `start`/`end`), so the layout mirrors for Arabic without overrides.

## Layout

- Operate mode throughout the app: one column of content, an aside for the actions on that thing (`.split`), a sub-nav
  per area (donations, care, blood, doctor, admin). Forms are grouped into surfaces (`.form__group`) by topic.
- The home page lists the four things people come to do as a two-column list with a one-line description each.
- Lists use `.rows`; cards are kept for things with a photo (donations).

## Motion

Only what answers a person's action, plus the route reveal.

- Press: `scale(0.97)` on buttons and `scale(0.98)` on larger rows, ease-out.
- Dialogs (opacity and `scale(0.96)`) and toasts (opacity and a short translate) enter with `@starting-style`;
  dialogs close at once, so a confirmed action never waits on an animation.
- Hover colour changes only on devices with a fine pointer.
- `prefers-reduced-motion`: no transforms, no reveal; opacity fades only.

## Copy

- Egyptian Arabic first, plain English second, switchable at any time; both dictionaries must have the same keys
  (`en: Dict` enforces it).
- Buttons say what happens ("Accept the request", "Send the answer"), and the toast repeats the same verb.
- Errors say what went wrong and what to do; the API's validation messages are shown on the field they belong to.
- Emergency guidance (call 123) always comes before any other result.

## Care journeys

The rules live in `features/care/journey.ts`, apart from the pages, and each follows a rule in the API.

- **One next step per page.** A consultation page opens with a `NextStep` panel that names where it stands and the one
  thing to do now: wait (and attach files meanwhile), read the answer and close it or book the same doctor, join the
  session, rate the doctor. Cancelling is offered only before a session starts, as the API allows.
- **Lists are grouped by whose move it is**, not filtered by status. The patient sees "waiting on you" (sessions
  soonest first, then answers), "waiting on a doctor" (oldest first) and "finished". The doctor sees sessions,
  questions they can still follow up, and finished ones.
- **Triage ends in a decision.** The urgency and the earliest open slot in the specialty pick one route: a question
  for low urgency; a session within a week for medium (else a question); a session within a day for high (else go in
  person today). The recommended route says why; the others stay one tap away. Emergencies show the 123 message and no
  routes.
- **Nothing is typed twice.** Triage keeps the symptoms, age and follow-up answers as a draft in `sessionStorage`; the
  question form and the booking dialog start from it and clear it once sent.
- **The doctor's clinic shows one thing to do now**: a session that started or starts within two hours, else the
  head of the queue (the API orders it emergencies first, then oldest), else the next session, else adding slots.
  After an answer, the next question is one tap away.
- Slots are grouped by day with free and booked counts and can repeat weekly, so a doctor sets a month in one go.

## Donations on a map

- Listings carry only an **area** (their point rounded to about 1 km by the API), so the map shows one numbered pin
  per area and never a door. Pins use the same digits as the rest of the UI.
- A click on the map is the search point: the radius circle is drawn around it and results sort nearest first. "Search
  all of Egypt" clears it. Map and distance filter are one gesture, not two controls.
- A pin opens its area's listings in the side panel (below the map on a phone, which scrolls to it). The map moves
  only when the results or the search point change, never on a pin click.
- Tiles are OpenStreetMap with attribution; in dark mode the tiles are filtered, the pins are not.

## Administration

- **The overview shows one next step**: verifications first (people waiting on access), then reports, else "all
  clear". Waiting queues with items are marked as the admin's turn; the impact facts and the top shortage
  governorates sit below.
- **Banning an ingredient is a confirmed, destructive step.** The question names how many medicines contain it; the
  API cancels their open listings and the toast says how many. Unbanning is quiet and one tap.
- **Medicines are edited in one dialog**: brand, category (which decides the prescription rule), cold chain and
  ingredient lines. An ingredient already on the medicine cannot be picked twice; a banned one is marked and warned
  about before saving.

## Components

All shared UI lives in `src/ui`:

| File                | What it holds                                                                          |
| ------------------- | -------------------------------------------------------------------------------------- |
| `controls.tsx`      | Button, LinkButton, Field, Input, Select, Textarea, Choice (pill radios), Check, Stars |
| `feedback.tsx`      | Chip, Notice, EmergencyNotice, ErrorNotice, Empty, Skeleton, QueryState, toasts        |
| `layout.tsx`        | PageHeader, Section, SubNav, Facts, Pager                                              |
| `Dialog.tsx`        | Dialog and ConfirmButton (native `<dialog>`)                                           |
| `NextStep.tsx`      | The next-step panel on the opposite ground                                             |
| `RouteTrack.tsx`    | The route of a donation, request or consultation                                       |
| `pickers.tsx`       | Medicine, governorate, blood type and file pickers, LocateButton                       |
| `brand.tsx`         | Logo and brand symbols, switching with the theme                                       |
| `usePrivateFile.ts` | Opens a token-protected file (prescription, attachment) in a new tab                   |
