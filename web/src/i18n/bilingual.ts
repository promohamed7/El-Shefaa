// Some API texts (the disclaimer, the emergency message, triage follow-up questions) carry English then Arabic in
// one string. This keeps the half that matches the interface language and returns other texts unchanged.
const ARABIC = /[؀-ۿ]/;
const LATIN = /[A-Za-z]/;

export function pickLanguage(text: string, lang: "ar" | "en"): string {
  const split = text.search(ARABIC);
  if (split <= 0) return text; // all Arabic, or no Arabic at all
  const english = text
    .slice(0, split)
    .replace(/[\s/|]+$/, "")
    .trim();
  const arabic = text.slice(split).trim();
  if (!LATIN.test(english) || LATIN.test(arabic)) return text; // not the "English then Arabic" shape
  return lang === "ar" ? arabic : english;
}

// A name in the other script inside a sentence (an Arabic hospital name in an English notification) takes the
// numbers and commas next to it into its own direction, so "at <name>, 0 km" comes out scrambled. Wrapping each run
// of the other script in first-strong isolate marks keeps it in place.
const ARABIC_RUN = /[؀-ۿ](?:[؀-ۿ\s]*[؀-ۿ])?/g;
const LATIN_RUN = /[A-Za-z](?:[A-Za-z0-9\s.'()-]*[A-Za-z0-9)])?/g;

export function isolateOtherScript(text: string, lang: "ar" | "en"): string {
  return text.replace(lang === "en" ? ARABIC_RUN : LATIN_RUN, (run) => `\u2068${run}\u2069`);
}
