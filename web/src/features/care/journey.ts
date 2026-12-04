// The logic of the care journeys, kept apart from the pages: what each person should do next, how their lists are
// grouped, and which way triage points. Every rule here follows a rule in the API (Shefaa.Services/Consultations).
import type { ConsultationKind, ConsultationStatus, TriageUrgency } from "@/api/types";

const HOUR = 3_600_000;
const DAY = 24 * HOUR;

interface Consultation {
  kind: ConsultationKind;
  status: ConsultationStatus;
  scheduledAt: string | null;
  createdAt: string;
}

const time = (iso: string | null) => (iso ? new Date(iso).getTime() : 0);

// ---------- Patient ----------

/** Where a patient's consultation stands, from their side. */
export type PatientStep =
  | "waiting" // an open question: no doctor has answered yet
  | "answered" // a doctor answered: read it, rate, close, or book that doctor
  | "closed" // the patient closed the question
  | "upcoming" // a booked session that has not started (cancelling is still allowed)
  | "inSession" // a booked session past its start time and not completed yet (cancelling is no longer allowed)
  | "completed"
  | "cancelled";

export function patientStep(c: Consultation, now: number): PatientStep {
  switch (c.status) {
    case "Open":
      return "waiting";
    case "Answered":
      return "answered";
    case "Closed":
      return "closed";
    case "Booked":
      return time(c.scheduledAt) > now ? "upcoming" : "inSession";
    case "Completed":
      return "completed";
    case "Cancelled":
      return "cancelled";
  }
}

/** The patient's list in three groups, each in the order that matters for it:
 *  waiting on you (sessions soonest first, then answers to read), waiting on a doctor (oldest first), finished. */
export function groupForPatient<T extends Consultation>(items: T[]) {
  const yourMove = items
    .filter((c) => c.status === "Booked" || c.status === "Answered")
    .sort((a, b) => {
      if (a.status === "Booked" && b.status === "Booked") return time(a.scheduledAt) - time(b.scheduledAt);
      if (a.status === "Booked") return -1;
      if (b.status === "Booked") return 1;
      return time(b.createdAt) - time(a.createdAt);
    });
  const waiting = items.filter((c) => c.status === "Open").sort((a, b) => time(a.createdAt) - time(b.createdAt));
  const done = items
    .filter((c) => c.status === "Closed" || c.status === "Completed" || c.status === "Cancelled")
    .sort((a, b) => time(b.scheduledAt ?? b.createdAt) - time(a.scheduledAt ?? a.createdAt));
  return { yourMove, waiting, done };
}

// ---------- Doctor ----------

/** The doctor's own consultations: sessions to hold (soonest first), questions they answered that are still open
 *  (they can add a follow-up until the patient closes them), and finished ones. */
export function groupForDoctor<T extends Consultation>(items: T[]) {
  return {
    sessions: items.filter((c) => c.status === "Booked").sort((a, b) => time(a.scheduledAt) - time(b.scheduledAt)),
    followUps: items.filter((c) => c.status === "Answered").sort((a, b) => time(b.createdAt) - time(a.createdAt)),
    done: items
      .filter((c) => c.status === "Closed" || c.status === "Completed" || c.status === "Cancelled")
      .sort((a, b) => time(b.scheduledAt ?? b.createdAt) - time(a.scheduledAt ?? a.createdAt)),
  };
}

/** A session soon enough to come before the queue: started already, or starting within the next two hours. */
export const SESSION_LEAD = 2 * HOUR;

export type DoctorNext<S, Q> =
  | { kind: "session"; session: S }
  | { kind: "question"; question: Q }
  | { kind: "laterSession"; session: S }
  | { kind: "idle" };

/** What the doctor should do now. A session that is about to start (or running) wins; otherwise the head of the
 *  queue, which the API already orders emergencies first, then oldest; otherwise the next session, however far. */
export function doctorNext<S extends Consultation, Q>(sessions: S[], queue: Q[], now: number): DoctorNext<S, Q> {
  const soonest = sessions[0];
  if (soonest && time(soonest.scheduledAt) - now <= SESSION_LEAD) return { kind: "session", session: soonest };
  if (queue.length > 0) return { kind: "question", question: queue[0] };
  if (soonest) return { kind: "laterSession", session: soonest };
  return { kind: "idle" };
}

// ---------- Triage ----------

export type CareRoute = "question" | "session" | "inPerson";

/** Which way to point after triage, from the urgency and the earliest open slot in the specialty:
 *  - Low: a written question is enough.
 *  - Medium ("see a doctor in the coming days"): a session if one opens within a week, else a question.
 *  - High ("see a doctor today"): a session only if one starts within a day; otherwise go in person today.
 *  Emergencies never reach this: the page shows the 123 message instead. */
export function recommendRoute(urgency: TriageUrgency | null, earliestSlot: string | null, now: number): CareRoute {
  const wait = earliestSlot ? time(earliestSlot) - now : Infinity;
  if (urgency === "High") return wait <= DAY ? "session" : "inPerson";
  if (urgency === "Medium") return wait <= 7 * DAY ? "session" : "question";
  return "question";
}
