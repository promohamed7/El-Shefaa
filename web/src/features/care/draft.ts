// What the patient told triage, kept for the next form (a question or a booking) so they never type it twice.
// sessionStorage: it lives as long as the tab, and is cleared once a question or a booking is created.
import type { TriageTurn } from "@/api/types";

const KEY = "wasla.care.draft";

export interface CareDraft {
  specialty: string | null;
  title: string;
  symptoms: string;
}

/** One text for the doctor: the description, then each follow-up question with its answer. */
export function draftFromTriage(
  symptoms: string,
  ageLine: string | null,
  turns: TriageTurn[],
  specialty: string | null,
): CareDraft {
  const lines = [symptoms.trim()];
  if (ageLine) lines.push(ageLine);
  for (const turn of turns) lines.push(`${turn.question}\n${turn.answer}`);
  const firstLine = symptoms.trim().split("\n")[0];
  return { specialty, title: firstLine.slice(0, 80), symptoms: lines.join("\n\n").slice(0, 4000) };
}

export function saveDraft(draft: CareDraft) {
  sessionStorage.setItem(KEY, JSON.stringify(draft));
}

export function readDraft(): CareDraft | null {
  try {
    const raw = sessionStorage.getItem(KEY);
    return raw ? (JSON.parse(raw) as CareDraft) : null;
  } catch {
    return null;
  }
}

export function clearDraft() {
  sessionStorage.removeItem(KEY);
}
