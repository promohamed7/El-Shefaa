# Motion

Wasla moves like a map being read: a route draws itself, stations land one after another, and the lime dot arrives last. Everything else stays still or answers a touch.

## Tokens

| Token | Value | Use |
| --- | --- | --- |
| `ease-out` | `cubic-bezier(0.23, 1, 0.32, 1)` | Default for entering, leaving and pressing |
| `ease-in-out` | `cubic-bezier(0.77, 0, 0.175, 1)` | Moving or morphing on screen, the route reveal |
| `ease-drawer` | `cubic-bezier(0.32, 0.72, 0, 1)` | Sheets and drawers |
| `duration-press` | 120ms | Press feedback |
| `duration-hover` | 160ms | Hover and colour changes |
| `duration-pop` | 200ms | Tooltips, menus, popovers |
| `duration-panel` | 300ms | Panels and modals |
| `duration-sheet` | 450ms | Sheets and drawers |
| `duration-route` | 700ms | The route reveal |
| `duration-stagger` | 50ms | Delay between siblings |

## Rules

- **Ask how often first.** Used all day (keyboard shortcuts, search toggles, list hover): no animation. A few times a day (menus, toasts): standard. Rare (first run, a finished roadmap): may delight.
- **Never animate keyboard-driven actions.**
- **Every move has a purpose:** feedback (a press), state change, or showing where something came from. If the only reason is "it looks nice" and people will see it often, drop it.
- **Never use `ease-in`** for UI; it is slow at the moment people watch most closely. Never start from `scale(0)`: start at `scale(0.95)` with `opacity: 0`.
- **Press:** pressable things scale to 0.97 on `:active` over `duration-press`.
- **Origin:** popovers grow from their trigger; modals from the centre.
- **Hover:** wrap hover motion in `@media (hover: hover) and (pointer: fine)`.
- **Use transitions, not keyframes,** for anything that can be triggered again mid-motion; keyframes restart from zero.
- **Animate `transform`, `opacity` and `clip-path`.** Not width, height, margin or padding.
- **Stagger** siblings by `duration-stagger` (30 to 80ms) and never block interaction while they enter.
- **One authored moment per view,** not an entrance on everything. In Wasla it is the route reveal.
- **Reduced motion:** under `prefers-reduced-motion: reduce`, drop travel, scale and clip reveals; keep short opacity changes (150ms) that explain a change.

## The route reveal

Reveal a route with `clip-path` and a transition, from the reading-direction start. Stations scale in from 0.9 as the line passes them; the lime dot lands last.

```css
.route { clip-path: inset(-4px 100% -4px -4px); transition: clip-path var(--duration-route) var(--ease-in-out); }
.route.on { clip-path: inset(-4px -4px -4px -4px); }
.station { opacity: 0; transform: scale(0.9); transition: opacity var(--duration-pop) var(--ease-out) var(--d), transform var(--duration-pop) var(--ease-out) var(--d); }
.on .station { opacity: 1; transform: none; }
[dir="rtl"] .route-art { transform: scaleX(-1); } /* the line follows reading direction; logos and symbols never flip */
@media (prefers-reduced-motion: reduce) { .route { clip-path: none; transition: none; } .station { transform: none; transition: opacity 150ms linear; } }
```

## Review table

Check any new motion against this before shipping.

| Smell | Fix |
| --- | --- |
| `transition: all` | Name the properties |
| `ease-in` or a bare `ease` on UI | `ease-out` token |
| `scale(0)` entrance | `scale(0.95)` plus `opacity: 0` |
| Same speed in and out | Exit at about 60% of the entrance |
| Animation on a keyboard action | Remove it |
| Hover motion without the media query | Gate it |
| Everything enters at once | Stagger by `duration-stagger` |
