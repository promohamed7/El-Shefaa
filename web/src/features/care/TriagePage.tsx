// /care: symptom triage (BE3-09). The patient describes symptoms, answers up to a few follow-up questions, and gets the
// specialty, how urgent it is, and one recommended way to continue (a written question, a session, or a doctor today),
// with what they told triage carried into the next form. An emergency answer replaces everything else on the screen.
// A returning patient sees their current consultations first.
import { useState } from "react";
import { Link } from "react-router";
import { useMutation, useQuery } from "@tanstack/react-query";
import { consultationsApi, slotsApi, triageApi } from "@/api/care";
import { keys } from "@/api/keys";
import type { TriageResult, TriageTurn } from "@/api/types";
import { useAuth } from "@/auth/useSession";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Field, Input, LinkButton, Textarea } from "@/ui/controls";
import { Chip, EmergencyNotice, ErrorNotice, fieldError } from "@/ui/feedback";
import { PageHeader, Section } from "@/ui/layout";
import { NextStep } from "@/ui/NextStep";
import { ConsultationRow } from "./ConsultationPages";
import { draftFromTriage, saveDraft } from "./draft";
import { groupForPatient, recommendRoute, type CareRoute } from "./journey";
import { CareNav } from "./shared";

const MAX_TURNS = 10;

export function TriagePage() {
  const { t, specialty, server } = useI18n();
  const { session } = useAuth();
  const [symptoms, setSymptoms] = useState("");
  const [age, setAge] = useState("");
  const [turns, setTurns] = useState<TriageTurn[]>([]);
  const [answer, setAnswer] = useState("");
  const [result, setResult] = useState<TriageResult | null>(null);

  const assess = useMutation({
    mutationFn: (answers: TriageTurn[]) =>
      triageApi.assess({ symptoms: symptoms.trim(), age: age ? Number(age) : null, answers }),
    onSuccess: (r, answers) => {
      setTurns(answers);
      setResult(r);
      setAnswer("");
      if (!r.isEmergency) {
        const asked = answers.map((turn) => ({ question: server(turn.question), answer: turn.answer }));
        saveDraft(draftFromTriage(symptoms, age ? `${t.triage.age}: ${age}` : null, asked, r.specialty));
      }
    },
  });

  const restart = () => {
    setTurns([]);
    setResult(null);
    setAnswer("");
    assess.reset();
  };

  const asking = result?.followUpQuestion && !result.isEmergency && turns.length < MAX_TURNS;
  const done = result && !asking;

  return (
    <div className="page page--form">
      <CareNav />
      <PageHeader title={t.care.title} lead={t.care.lead} />

      {result?.isEmergency && <EmergencyNotice signs={result.warningSigns.map(server)} />}

      {!result && session && <CareNow />}

      {!result && (
        <form
          className="form"
          noValidate
          onSubmit={(e) => {
            e.preventDefault();
            assess.mutate([]);
          }}
        >
          <h2>{t.triage.title}</h2>
          <Field label={t.triage.symptoms} error={fieldError(assess.error, "symptoms")}>
            <Textarea
              rows={4}
              maxLength={2000}
              placeholder={t.triage.symptomsPlaceholder}
              value={symptoms}
              onChange={(e) => setSymptoms(e.target.value)}
            />
          </Field>
          <Field label={t.triage.age} optional={t.common.optional} error={fieldError(assess.error, "age")}>
            <Input
              className="input--short"
              inputMode="numeric"
              dir="ltr"
              maxLength={3}
              value={age}
              onChange={(e) => setAge(e.target.value.replace(/\D/g, ""))}
            />
          </Field>
          <ErrorNotice error={assess.error} />
          <div className="form__actions">
            <Button type="submit" variant="primary" busy={assess.isPending} disabled={!symptoms.trim()}>
              {assess.isPending ? t.triage.thinking : t.triage.start}
            </Button>
            {session && (
              <LinkButton to="/care/ask" variant="quiet">
                {t.triage.skip}
              </LinkButton>
            )}
          </div>
        </form>
      )}

      {result && (
        <section className="stack" aria-live="polite">
          {turns.length > 0 && (
            <ol className="turns">
              {turns.map((turn, i) => (
                <li key={i}>
                  <p className="meta">{server(turn.question)}</p>
                  <p dir="auto">{turn.answer}</p>
                </li>
              ))}
            </ol>
          )}

          {asking && (
            <form
              className="form"
              onSubmit={(e) => {
                e.preventDefault();
                assess.mutate([...turns, { question: result.followUpQuestion!, answer: answer.trim() }]);
              }}
            >
              <Field label={server(result.followUpQuestion!)}>
                <Textarea rows={2} maxLength={1000} value={answer} onChange={(e) => setAnswer(e.target.value)} />
              </Field>
              <ErrorNotice error={assess.error} />
              <div className="form__actions">
                <Button type="submit" variant="primary" busy={assess.isPending} disabled={!answer.trim()}>
                  {assess.isPending ? t.triage.thinking : t.triage.next}
                </Button>
                <Button variant="quiet" onClick={restart}>
                  {t.triage.restart}
                </Button>
              </div>
            </form>
          )}

          {done && (
            <div className="panel stack">
              <h2>{t.triage.resultTitle}</h2>
              {result.specialty && <p className="result__specialty">{specialty(result.specialty)}</p>}
              {result.urgency && (
                <p>
                  <Chip tone={result.urgency === "Emergency" || result.urgency === "High" ? "alert" : "default"}>
                    {t.enums.triageUrgency[result.urgency]}
                  </Chip>
                </p>
              )}
              {/* With a decision below, the advice is said there in the person's language; the API's own line would
                  repeat it (and is English only). It stays for the cases that get no decision. */}
              {(result.isEmergency || !result.specialty) && <p dir="auto">{server(result.advice)}</p>}
              <p className="meta">
                {t.triage.source[result.source]}
                {t.common.sep}
                {server(result.disclaimer)}
              </p>
            </div>
          )}
          {done && !result.isEmergency && result.specialty && (
            <CareDecision result={result} specialtyName={result.specialty} signedIn={Boolean(session)} />
          )}
          {done && (
            <div className="form__actions">
              <Button variant="quiet" onClick={restart}>
                {t.triage.restart}
              </Button>
            </div>
          )}
        </section>
      )}
    </div>
  );
}

/** A returning patient's open consultations, before the triage form: the things waiting on them first. */
function CareNow() {
  const { t } = useI18n();
  const list = useQuery({ queryKey: keys.myConsultations, queryFn: () => consultationsApi.mine() });
  if (!list.data) return null;
  const { yourMove, waiting } = groupForPatient(list.data);
  const current = [...yourMove.map((c) => ({ c, turn: true })), ...waiting.map((c) => ({ c, turn: false }))];
  if (current.length === 0) return null;
  return (
    <Section
      title={t.journey.nowTitle}
      actions={<Link to="/consultations">{t.journey.allConsultations(list.data.length)}</Link>}
    >
      <ul className="rows">
        {current.slice(0, 3).map(({ c, turn }) => (
          <ConsultationRow key={c.id} c={c} turn={turn} />
        ))}
      </ul>
    </Section>
  );
}

/** One recommended way forward (see recommendRoute), with the reason, and the other ways underneath. */
function CareDecision({
  result,
  specialtyName,
  signedIn,
}: {
  result: TriageResult;
  specialtyName: string;
  signedIn: boolean;
}) {
  const { t, specialty, dateTime, ago } = useI18n();
  const [now] = useState(Date.now);
  const slots = useQuery({
    queryKey: keys.slots({ specialty: specialtyName }),
    queryFn: () => slotsApi.available({ specialty: specialtyName }),
  });
  if (slots.isPending) return null;
  const earliest = [...(slots.data ?? [])].sort((a, b) => a.startsAt.localeCompare(b.startsAt))[0] ?? null;
  const route = recommendRoute(result.urgency, earliest?.startsAt ?? null, now);
  const q = `?specialty=${encodeURIComponent(specialtyName)}`;
  const guard = (to: string) => (signedIn ? to : `/login?next=${encodeURIComponent(to)}`);

  const options: Record<
    Exclude<CareRoute, "inPerson">,
    { title: string; body: string; to: string | null; action: string }
  > = {
    question: {
      title: t.journey.routes.question.title,
      body: t.journey.routes.question.body(specialty(specialtyName)),
      to: guard(`/care/ask${q}`),
      action: t.journey.routes.question.action,
    },
    session: {
      title: t.journey.routes.session.title,
      body: earliest
        ? t.journey.routes.session.body(
            t.journey.when(dateTime(earliest.startsAt), ago(earliest.startsAt)),
            earliest.doctorName,
          )
        : t.journey.routes.session.none,
      to: earliest ? `/slots${q}` : null,
      action: t.journey.routes.session.action,
    },
  };
  const others = (Object.keys(options) as (keyof typeof options)[]).filter((k) => k !== route);

  return (
    <section className="stack" aria-label={t.journey.decisionTitle}>
      <h2>{t.journey.decisionTitle}</h2>
      <NextStep
        title={route === "inPerson" ? t.journey.routes.inPerson.title : options[route].title}
        actions={
          route !== "inPerson" &&
          options[route].to && (
            <LinkButton to={options[route].to} variant="primary">
              {options[route].action}
            </LinkButton>
          )
        }
      >
        <p>
          <Chip tone="signal">{t.journey.recommended}</Chip> {t.journey.why[route]}
        </p>
        <p>{route === "inPerson" ? t.journey.routes.inPerson.body : options[route].body}</p>
      </NextStep>
      <ul className="options">
        {others.map((k) => (
          <li key={k} className="option">
            <h3>{options[k].title}</h3>
            <p className="meta">{options[k].body}</p>
            {options[k].to && <LinkButton to={options[k].to}>{options[k].action}</LinkButton>}
          </li>
        ))}
      </ul>
    </section>
  );
}
