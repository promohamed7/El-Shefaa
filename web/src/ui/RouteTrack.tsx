// The Wasla route: where something is on its way. Stations sit on an ink line; the passed part is solid, what is
// still ahead is dotted, and the current stop is marked. This is the one authored motion of a view: the line draws
// itself from the reading-direction start and the current stop lands last (brand/wasla/motion.md).
import { useEffect, useState } from "react";

interface RouteTrackProps {
  stops: string[];
  /** Index of the current stop. */
  current: number;
  /** The route ended early (cancelled, declined, expired): this word replaces the stops after `current`. */
  stoppedAt?: string;
  /** Use the lime signal for the current stop. Only when the view has no lime primary action. */
  signal?: boolean;
  label: string;
}

export function RouteTrack({ stops, current, stoppedAt, signal, label }: RouteTrackProps) {
  const [on, setOn] = useState(false);
  useEffect(() => {
    const frame = requestAnimationFrame(() => setOn(true));
    return () => cancelAnimationFrame(frame);
  }, []);

  const shown = stoppedAt ? [...stops.slice(0, current + 1), stoppedAt] : stops;
  const here = stoppedAt ? shown.length - 1 : current;

  return (
    <ol
      className={`route${on ? " is-on" : ""}${signal ? " route--signal" : ""}`}
      aria-label={label}
      style={{ gridTemplateColumns: `repeat(${shown.length}, minmax(0, 1fr))` }}
    >
      {shown.map((stop, i) => {
        const state = i < here ? "done" : i === here ? (stoppedAt ? "stopped" : "here") : "ahead";
        return (
          <li
            key={`${i}-${stop}`}
            className={`route__stop route__stop--${state}`}
            aria-current={i === here ? "step" : undefined}
            style={{ ["--d" as string]: `${i * 90 + 120}ms` }}
          >
            <span className="route__dot" aria-hidden="true" />
            <span className="route__label">{stop}</span>
          </li>
        );
      })}
    </ol>
  );
}
