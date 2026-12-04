import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from "react";
import { ar, type Dict } from "./ar";
import { en } from "./en";
import { SPECIALTIES, findGovernorate } from "@/data/places";
import { pickLanguage } from "./bilingual";

export type Lang = "ar" | "en";
const DICTS: Record<Lang, Dict> = { ar, en };
const KEY = "wasla.lang";

// Arabic text with Western digits (the identity's rule), and the same for English.
const LOCALES: Record<Lang, string> = { ar: "ar-EG-u-nu-latn", en: "en-GB" };

interface I18n {
  lang: Lang;
  t: Dict;
  setLang: (lang: Lang) => void;
  /** 25/11 */
  date: (iso: string | null | undefined) => string;
  /** 25/11, 14:30 in the user's time zone */
  dateTime: (iso: string | null | undefined) => string;
  /** 14:30 (or 2:30 PM) in the user's time zone */
  time: (iso: string) => string;
  /** "3 hours ago" */
  ago: (iso: string) => string;
  specialty: (name: string | null | undefined) => string;
  governorate: (value: string | null | undefined) => string;
  /** The half of an English-then-Arabic API text that matches the interface language. */
  server: (text: string) => string;
}

const Ctx = createContext<I18n | null>(null);

function initialLang(): Lang {
  return localStorage.getItem(KEY) === "en" ? "en" : "ar";
}

export function I18nProvider({ children }: { children: ReactNode }) {
  const [lang, setLangState] = useState<Lang>(initialLang);

  useEffect(() => {
    const root = document.documentElement;
    root.lang = lang;
    root.dir = DICTS[lang].meta.dir;
    document.title = DICTS[lang].meta.name;
  }, [lang]);

  const setLang = useCallback((next: Lang) => {
    localStorage.setItem(KEY, next);
    setLangState(next);
  }, []);

  const value = useMemo<I18n>(() => {
    const locale = LOCALES[lang];
    const dateFmt = new Intl.DateTimeFormat(locale, { day: "numeric", month: "numeric", year: "numeric" });
    const timeFmt = new Intl.DateTimeFormat(locale, { hour: "numeric", minute: "2-digit" });
    const dateTimeFmt = new Intl.DateTimeFormat(locale, {
      day: "numeric",
      month: "short",
      hour: "numeric",
      minute: "2-digit",
    });
    const rtf = new Intl.RelativeTimeFormat(locale, { numeric: "auto" });
    // DateOnly values ("2027-03-01") are calendar dates: read them at local midnight, not as UTC.
    const parse = (iso: string) => (/^\d{4}-\d{2}-\d{2}$/.test(iso) ? new Date(`${iso}T00:00:00`) : new Date(iso));
    return {
      lang,
      t: DICTS[lang],
      setLang,
      date: (iso) => (iso ? dateFmt.format(parse(iso)) : ""),
      dateTime: (iso) => (iso ? dateTimeFmt.format(parse(iso)) : ""),
      time: (iso) => timeFmt.format(parse(iso)),
      ago: (iso) => {
        const seconds = (parse(iso).getTime() - Date.now()) / 1000;
        const abs = Math.abs(seconds);
        if (abs < 60) return DICTS[lang].time.justNow;
        if (abs < 3600) return rtf.format(Math.round(seconds / 60), "minute");
        if (abs < 86400) return rtf.format(Math.round(seconds / 3600), "hour");
        if (abs < 86400 * 30) return rtf.format(Math.round(seconds / 86400), "day");
        return dateFmt.format(parse(iso));
      },
      specialty: (name) => (name ? (SPECIALTIES[name]?.[lang] ?? name) : ""),
      governorate: (value) => {
        const g = findGovernorate(value);
        return g ? g[lang] : (value ?? "");
      },
      server: (text) => pickLanguage(text, lang),
    };
  }, [lang, setLang]);

  return <Ctx.Provider value={value}>{children}</Ctx.Provider>;
}

export function useI18n(): I18n {
  const value = useContext(Ctx);
  if (!value) throw new Error("useI18n must be used inside I18nProvider");
  return value;
}
