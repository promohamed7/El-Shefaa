// Domain inputs shared by several forms: governorate and location, medicine search, dependents, specialty, blood type, files.
import { useEffect, useId, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { CheckCircle, Crosshair, Paperclip } from "@phosphor-icons/react";
import { dependentsApi } from "@/api/account";
import { catalogApi } from "@/api/donations";
import { keys } from "@/api/keys";
import type { MedicineDto } from "@/api/types";
import { BLOOD_TYPES, GOVERNORATES, SPECIALTIES, findGovernorate, nearestGovernorate } from "@/data/places";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Input, Select } from "./controls";

// ---- Location ----
export interface Coords {
  lat: number;
  lng: number;
}

/** Asks the browser for the user's position once per call. */
export type GeoState = "idle" | "locating" | "done" | "blocked" | "unavailable" | "timeout" | "unsupported";

export function useGeolocation() {
  const [state, setState] = useState<GeoState>("idle");
  const locate = () =>
    new Promise<Coords | null>((resolve) => {
      if (!("geolocation" in navigator) || !window.isSecureContext) {
        setState("unsupported");
        resolve(null);
        return;
      }
      setState("locating");
      navigator.geolocation.getCurrentPosition(
        (p) => {
          setState("done");
          resolve({ lat: +p.coords.latitude.toFixed(5), lng: +p.coords.longitude.toFixed(5) });
        },
        (err) => {
          setState(err.code === 1 ? "blocked" : err.code === 3 ? "timeout" : "unavailable");
          resolve(null);
        },
        { enableHighAccuracy: false, timeout: 15_000, maximumAge: 300_000 },
      );
    });
  return { state, locate };
}

export function GovernorateSelect({
  value,
  onChange,
  allowAll,
  ...rest
}: {
  value: string;
  onChange: (value: string) => void;
  allowAll?: boolean;
  id?: string;
  "aria-describedby"?: string;
  "aria-invalid"?: boolean;
  required?: boolean;
}) {
  const { t, lang } = useI18n();
  const sorted = [...GOVERNORATES].sort((a, b) => a[lang].localeCompare(b[lang], lang));
  return (
    <Select value={value} onChange={(e) => onChange(e.target.value)} {...rest}>
      <option value="">{allowAll ? t.common.all : t.forms.pickOne}</option>
      {sorted.map((g) => (
        <option key={g.value} value={g.value}>
          {g[lang]}
        </option>
      ))}
    </Select>
  );
}

/** Governorate plus coordinates: the user's position when shared, otherwise the governorate's centre. */
export function useLocationValue(initial?: { governorate?: string; lat?: number | null; lng?: number | null }) {
  const [governorate, setGovernorate] = useState(initial?.governorate ?? "");
  const [coords, setCoords] = useState<Coords | null>(
    initial?.lat != null && initial?.lng != null ? { lat: initial.lat, lng: initial.lng } : null,
  );
  // A located point also fills the governorate when none is chosen yet, so the form is complete in one tap.
  const locateTo = (c: Coords | null) => {
    setCoords(c);
    if (c) setGovernorate((g) => g || nearestGovernorate(c.lat, c.lng).value);
  };
  const fallback = findGovernorate(governorate);
  const resolved: Coords | null = coords ?? (fallback ? { lat: fallback.lat, lng: fallback.lng } : null);
  return { governorate, setGovernorate, coords, setCoords: locateTo, resolved, precise: coords !== null };
}

export function LocateButton({ onLocated, label }: { onLocated: (c: Coords) => void; label: string }) {
  const { t } = useI18n();
  const geo = useGeolocation();
  const error = geo.state === "idle" || geo.state === "locating" || geo.state === "done" ? null : geo.state;
  return (
    <div className="locate">
      <Button
        variant="quiet"
        icon={<Crosshair size={20} aria-hidden="true" />}
        busy={geo.state === "locating"}
        onClick={async () => {
          const c = await geo.locate();
          if (c) onLocated(c);
        }}
      >
        {geo.state === "locating" ? t.listings.locating : geo.state === "done" ? t.listings.relocate : label}
      </Button>
      <span role="status" aria-live="polite" className={error ? "hint hint--warn" : "hint hint--ok"}>
        {geo.state === "done" && (
          <>
            <CheckCircle size={16} weight="fill" aria-hidden="true" /> {t.listings.located}
          </>
        )}
        {error && t.listings.geoError[error]}
      </span>
    </div>
  );
}

// ---- Medicine search ----
function useDebounced<T>(value: T, ms = 300): T {
  const [debounced, setDebounced] = useState(value);
  useEffect(() => {
    const id = window.setTimeout(() => setDebounced(value), ms);
    return () => window.clearTimeout(id);
  }, [value, ms]);
  return debounced;
}

/** Search the catalog and pick one medicine. Shows the prescription and cold-chain flags of the choice. */
export function MedicinePicker({
  value,
  onChange,
  label,
  error,
}: {
  value: MedicineDto | null;
  onChange: (m: MedicineDto | null) => void;
  label: string;
  error?: string | null;
}) {
  const { t } = useI18n();
  const [text, setText] = useState(value?.brandName ?? "");
  const [shown, setShown] = useState(value);
  if (value !== shown) {
    setShown(value);
    setText(value?.brandName ?? "");
  }
  const query = useDebounced(text.trim());
  const id = useId();
  const listId = `${id}-list`;
  const results = useQuery({
    queryKey: keys.medicines(query),
    queryFn: () => catalogApi.medicines(query, undefined, 1, 8),
    enabled: query.length >= 2 && query !== value?.brandName,
  });

  const open = query.length >= 2 && query !== value?.brandName && (results.data?.length ?? 0) > 0;
  return (
    <div className="field picker">
      <label htmlFor={id}>{label}</label>
      <Input
        id={id}
        value={text}
        autoComplete="off"
        placeholder={t.listings.medicineSearch}
        role="combobox"
        aria-expanded={open}
        aria-controls={listId}
        aria-invalid={error ? true : undefined}
        onChange={(e) => {
          setText(e.target.value);
          if (value) onChange(null);
        }}
      />
      {open && (
        <ul className="picker__list" id={listId} role="listbox">
          {results.data!.map((m) => (
            <li key={m.id} role="option" aria-selected={false}>
              <button type="button" onClick={() => onChange(m)}>
                <span className="picker__name">
                  <bdi>{m.brandName}</bdi>
                </span>
                <span className="meta">
                  <bdi>{m.ingredients.map((i) => `${i.name} ${i.strength}`).join(" + ")}</bdi>
                </span>
              </button>
            </li>
          ))}
        </ul>
      )}
      {value && (
        <span className="hint">
          <bdi>{value.categoryName}</bdi>
          {value.requiresPrescription && (
            <>
              {t.common.sep}
              {t.listings.prescriptionOnly}
            </>
          )}
          {value.isColdChain && (
            <>
              {t.common.sep}
              {t.listings.coldChain}
            </>
          )}
        </span>
      )}
      {error && (
        <span className="error" role="alert">
          {error}
        </span>
      )}
    </div>
  );
}

// ---- People and lists ----
export function DependentSelect({
  value,
  onChange,
  selfLabel,
  ...rest
}: {
  value: number | null;
  onChange: (id: number | null) => void;
  selfLabel: string;
  id?: string;
}) {
  const dependents = useQuery({ queryKey: keys.dependents, queryFn: dependentsApi.list });
  return (
    <Select value={value ?? ""} onChange={(e) => onChange(e.target.value ? Number(e.target.value) : null)} {...rest}>
      <option value="">{selfLabel}</option>
      {dependents.data?.map((d) => (
        <option key={d.id} value={d.id}>
          {d.name}
        </option>
      ))}
    </Select>
  );
}

export function SpecialtySelect({
  value,
  onChange,
  allowAll,
  ...rest
}: {
  value: string;
  onChange: (v: string) => void;
  allowAll?: boolean;
  id?: string;
  required?: boolean;
}) {
  const { t, specialty } = useI18n();
  return (
    <Select value={value} onChange={(e) => onChange(e.target.value)} {...rest}>
      <option value="">{allowAll ? t.common.all : t.forms.pickOne}</option>
      {Object.keys(SPECIALTIES).map((s) => (
        <option key={s} value={s}>
          {specialty(s)}
        </option>
      ))}
    </Select>
  );
}

export function BloodTypeSelect({
  value,
  onChange,
  allowEmpty,
  ...rest
}: {
  value: string;
  onChange: (v: string) => void;
  allowEmpty?: string;
  id?: string;
  required?: boolean;
}) {
  const { t } = useI18n();
  return (
    <Select value={value} onChange={(e) => onChange(e.target.value)} dir="ltr" {...rest}>
      <option value="">{allowEmpty ?? t.forms.pickOne}</option>
      {BLOOD_TYPES.map((b) => (
        <option key={b} value={b}>
          {b}
        </option>
      ))}
    </Select>
  );
}

/** A file input styled as a quiet button that shows the chosen file's name. */
export function FilePicker({
  label,
  accept,
  onFile,
  file,
  capture,
}: {
  label: string;
  accept: string;
  onFile: (f: File | null) => void;
  file?: File | null;
  capture?: "environment";
}) {
  const id = useId();
  const { t } = useI18n();
  return (
    <div className="file">
      <input
        id={id}
        type="file"
        accept={accept}
        capture={capture}
        className="visually-hidden"
        onChange={(e) => {
          onFile(e.target.files?.[0] ?? null);
          e.target.value = "";
        }}
      />
      <label htmlFor={id} className="btn btn--quiet">
        <Paperclip size={20} aria-hidden="true" />
        <span>{label}</span>
      </label>
      {file !== undefined && (
        <span className="meta">
          <bdi>{file?.name ?? t.forms.noFile}</bdi>
        </span>
      )}
    </div>
  );
}
