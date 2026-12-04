Wasla (وصلة, "a connection") is a student community that connects computer science students to opportunities, gives newcomers a roadmap per track, and builds partnerships with companies, communities and universities. The identity is a map you can interlock: routes and stations for the roadmaps, jigsaw seams for the connections.

## Idea

- Build every layout from two things: a **route** (a dotted line with stations) and **tiles** that interlock (a rounded piece with a knob that fits a notch). The route says "where to go next"; the seam says "connected".
- Mark the one place the reader should look with `signal` (lime): the logo pin, the current stop, the primary action. Never use it for decoration, and never more than once per view or post.
- Keep everything else quiet: `bg`, `surface`, `ink`, `ink-muted`, with `stone-400` and `sand-200` for relief.

## Content fundamentals

- Write social posts and channel messages in Egyptian Arabic, direct and friendly, as the founders talk. Write material for deans, companies and other universities in formal Arabic or English. Do not mix both registers in one piece.
- One post = one opportunity, with its link tested before it is sent. Quality over count.
- Fixed rhythm: one opportunity every two days at a fixed time, one track per day of the week, one short tip a day, one weekly digest.
- Put the deadline on every opportunity, in Western digits (`25/11`). Show it with the Deadline symbol; turn it `alert` only when 3 days or fewer remain, and always keep the word next to the colour.
- Do not use emoji as decoration or as category markers in designed assets: use the Symbols. Emoji stay for chat replies, sparingly.
- Name opportunity types exactly as in the symbol set: Internship, Job, Hackathon, Competition, Research, Freelance, Training, Roadmap, Partnership, Weekly digest, Community.

| Item | Cadence | Example title |
| --- | --- | --- |
| Opportunity post | every 2 days | فرصة تدريب في الـ Backend |
| Track tip | daily | معلومة سريعة عن الـ Data |
| Weekly digest | weekly | ملخص الأسبوع |

## Colour

- Set the page in `bg` and cards in `surface`; set text in `ink` and metadata in `ink-muted`. Do not put `ink-muted` on `surface-sunken` in the light theme.
- Fill primary buttons with `signal` and set their label in `on-signal`. Never set text in `signal` on a light ground (1.4:1); on dark grounds it is fine.
- Set links in `link`. Set `alert` text only on `bg`, `surface` or `alert-tint` (`on-alert-tint`).
- Draw control borders in `line-control`; use `line-subtle` only inside tables and form groups. Separate sections with space or a step in tone (`bg` to `surface`), never with rules. Draw the focus ring in `focus`, 2px, offset 2px.
- Theme the browser surfaces: `::selection` in `signal-tint` with `on-signal-tint` (dark: `signal` with `on-signal`), `caret-color: ink`, `accent-color: signal`. Under `prefers-contrast: more`, use `line-control` for every line and `ink` for `ink-muted`.
- Ship both themes. Dark is `bg` = `olive-950` with `ink` = `paper-50`; it is the default for posts, covers and avatars, light is the default for reading lists.

## Typography

- Use IBM Plex Sans Arabic for both scripts (it carries the Latin letters too). Set display lines in `display-xl`, `display-lg`, `title` and `heading`; running text in `body-lg`, `body`, `body-sm`; chips and buttons in `label`; footnotes in `caption`. Never go below 13px. Size in `rem`, as the tokens do, so the reader's text-size setting scales every style.
- Never add `letter-spacing` to Arabic text: it breaks the letter joins. Letter-spacing is allowed in the Latin wordmark only; set labels in sentence case, never in tracked capitals.
- Keep Arabic line-height at 1.6 or more for running text and 1.3 or more for display lines (Arabic stacks marks above and below the line); the styles already do. Use at most five styles on one screen.

## Layout and direction

- Design Arabic surfaces right-to-left: set `dir="rtl"` on the container and use logical properties (`margin-inline-start`, `padding-inline`, `inset-inline-end`). Mirror layouts, not the logo or the symbols.
- Wrap every run of the other script inside a line in `<bdi>` (or `unicode-bidi: isolate`) so numbers, URLs and English terms do not scramble the sentence.
- Space with the `space-*` steps. Buttons and chips are pills (`radius-pill`), inputs `radius-sm`, tiles and cards `radius-md` (14px), panels `radius-lg`. Decide this once and keep it.
- Give depth with a step in tone. Do not put a shadow on anything at rest and do not use hard offset shadows; `shadow-float` is for menus, popovers and dialogs only.
- Make every tappable thing at least `size-target` (44px) in both directions; extend the hit area with padding or a pseudo-element when the visible shape is smaller.
- Order routes, roadmaps and tile rows in reading direction: the first stop sits at the inline start, so a roadmap runs right to left in Arabic. The route line and tile layout follow `dir`; logos and symbols never flip (a symbol that carries a direction needs its own mirrored file).

## Logo

- Use `wasla-logo-arabic` on Arabic surfaces (the hand-drawn route و beside صلة) and `wasla-logo-latin` on English ones (the hand-drawn route W beside ASLA). Use the `wasla-mark-waw` / `wasla-mark-w` marks alone for avatars, favicons and stamps. The marks are the approved sketches, traced: never redraw or re-space them.
- Use the `-on-dark` file on `bg` in the dark theme and on `ink`; never recolour a logo and never put one on `signal`.
- Never show a lockup below `size-logo-min` (32px tall) or a mark below `size-mark-min` (24px); smaller than that the stations turn to specks, so use a plain `ink` disc or the pin dot instead.
- The Latin lockup is the founders' own adjustment of the traced W: the ASLA letters sit close to the mark and are set taller than their natural shape. It is approved as it is; use the file, never retype the name.
- Keep clear space of one station dot (the largest grey dot) on every side. Do not show the Arabic and Latin logos together; pair the Arabic mark with Arabic copy and the W with English copy.
- Lime appears once in each mark: the dot inside the pin of the W, the end of the route in the و. Do not stretch, outline or add shadows.

## Symbols and iconography

- Use only the Symbols group for opportunity types and sections. Place them at 24, 32 or 48px, in the file's own colours; use the `-on-dark` files on dark grounds.
- Build any new symbol on the same rules, so the set stays one family: a 48px grid with a 4px safe margin; a 3px `ink` outline with round caps and joins; one silhouette split into two pieces by a thin (1.3px) straight vertical seam through the centre, so the symbol stays symmetric (no tab or knob; left half in `ink`, right half in `stone-400`); detail lines 3px; no lime inside symbols (lime stays reserved for the logo and one signal per view).
- Put the seam on the vertical centre line of the silhouette and keep detail lines off it where you can (the clock hand in Deadline is the one exception). Where the object is not symmetric (the lens in Research), put the seam through the centre of its main shape.
- Use the Pin symbol for places and events, and for Partnership: two halves joined into one place.

## Map language

- Draw routes as an even-weight, slightly hand-drawn `ink` line with round caps and joins, as in the logo, or as a dotted line (round dots, 12-unit pitch) for planned or optional paths.
- Mark stations as filled `stone-400` discs sitting on the line, as in the logo. Milestones in a track roadmap are stations; the current or next stop is the one lime dot or pin.
- When a roadmap crosses a puzzle tile background, keep route and stations at full contrast and tint the tiles in `sand-200` or `stone-400`.
- Use `stone-400` contour lines at low weight for relief inside tiles; do not add more than one contour set per tile.

## Motion

Motion tokens, rules and the route reveal are in the Motion section and its card. In short: animate only what the reader sees a few times a day or less; never animate keyboard-driven actions; use `ease-out`, keep UI under 300ms; one authored moment per view, the route drawing itself with the lime dot landing last.

## Do and don't

- Do give each track a place on the map (an icon and a position), not its own colour.
- Do pair every colour-coded status with a word or a symbol.
- Don't use hard offset shadows, resting shadows, thin divider rules, tracked capitals or eyebrow labels above headings.
- Don't use gradients, glass, emoji decoration, or generic location pins on their own. A lone jigsaw piece is not part of this system.
