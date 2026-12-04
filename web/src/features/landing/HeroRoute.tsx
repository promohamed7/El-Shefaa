// The landing page's one authored moment: a hand-drawn route through the four steps of a donation, drawing
// itself from the reading-direction start, stations landing as the line passes them.
import { useEffect, useState } from "react";
import { useI18n } from "@/i18n/I18nProvider";

const W = 560;
const H = 420;
// Stations for left-to-right reading; mirrored for Arabic so the first stop sits at the inline start.
const STOPS = [
  { x: 70, y: 330 },
  { x: 220, y: 230 },
  { x: 360, y: 300 },
  { x: 490, y: 110 },
];
// A slightly irregular line through the stations, like the route in the logo.
const PATH = "M70 330 C 120 300, 160 236, 220 230 S 300 318, 360 300 S 430 250, 452 190 S 474 128, 490 110";

export function HeroRoute() {
  const { t, lang } = useI18n();
  const [on, setOn] = useState(false);
  useEffect(() => {
    const id = requestAnimationFrame(() => setOn(true));
    return () => cancelAnimationFrame(id);
  }, []);
  const rtl = lang === "ar";
  const steps = t.landing.routes.donate.steps;

  return (
    <figure className={`hero-route${on ? " is-on" : ""}`} aria-label={t.landing.routes.donate.title}>
      <svg viewBox={`0 0 ${W} ${H}`} role="presentation" aria-hidden="true">
        <g transform={rtl ? `translate(${W} 0) scale(-1 1)` : undefined}>
          <path className="hero-route__line" d={PATH} pathLength={1} />
          {STOPS.map((s, i) => (
            <circle
              key={i}
              className={`hero-route__station${i === STOPS.length - 1 ? " hero-route__station--end" : ""}`}
              cx={s.x}
              cy={s.y}
              r={i === STOPS.length - 1 ? 13 : 10}
              style={{ ["--d" as string]: `${200 + i * 170}ms` }}
            />
          ))}
        </g>
      </svg>
      <ol className="hero-route__labels">
        {steps.map((step, i) => {
          const s = STOPS[i];
          const x = rtl ? W - s.x : s.x;
          return (
            <li
              key={step}
              style={{
                left: `${(x / W) * 100}%`,
                top: `${(s.y / H) * 100}%`,
                ["--d" as string]: `${260 + i * 170}ms`,
              }}
              data-side={i % 2 === 0 ? "below" : "above"}
            >
              {step}
            </li>
          );
        })}
      </ol>
    </figure>
  );
}
