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

Olive ink on paper, stone for sunken wells, clay only for alerts, lime as the signal.

- **Lime appears once per view.** It marks the single thing that matters on the page: the primary action, the handover
  code, or the end of a route. Status chips are never lime; the word carries the status, and only `alert` (clay) and
  `quiet` tones exist besides the default.
- Clay always comes with words (an error, an emergency, a declined request), never as colour alone.
- Both themes come from the tokens. The dark theme puts the top bar on `--bg` because the on-dark logo files carry
  their own olive-950 background. Switching theme suspends transitions for one frame so colours change together.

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

## Components

All shared UI lives in `src/ui`:

| File | What it holds |
| --- | --- |
| `controls.tsx` | Button, LinkButton, Field, Input, Select, Textarea, Choice (pill radios), Check, Stars |
| `feedback.tsx` | Chip, Notice, EmergencyNotice, ErrorNotice, Empty, Skeleton, QueryState, toasts |
| `layout.tsx` | PageHeader, Section, SubNav, Facts, Pager |
| `Dialog.tsx` | Dialog and ConfirmButton (native `<dialog>`) |
| `RouteTrack.tsx` | The route of a donation, request or consultation |
| `pickers.tsx` | Medicine, governorate, blood type and file pickers, LocateButton |
| `brand.tsx` | Logo and brand symbols, switching with the theme |
| `usePrivateFile.ts` | Opens a token-protected file (prescription, attachment) in a new tab |
