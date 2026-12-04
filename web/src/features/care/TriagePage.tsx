// /care: symptom triage (BE3-09). The user describes symptoms, answers up to a few follow-up questions, and gets the
// specialty and how urgent it is. An emergency answer replaces everything else on the screen.
import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { triageApi } from "@/api/care";
import type { TriageResult, TriageTurn } from "@/api/types";
import { useAuth } from "@/auth/useSession";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Field, Input, LinkButton, Textarea } from "@/ui/controls";
import { Chip, EmergencyNotice, ErrorNotice, fieldError } from "@/ui/feedback";
import { PageHeader } from "@/ui/layout";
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
  const query = result?.specialty ? `?specialty=${encodeURIComponent(result.specialty)}` : "";

  return (
    <div className="page page--form">
      <CareNav />
      <PageHeader title={t.care.title} lead={t.care.lead} />

      {result?.isEmergency && <EmergencyNotice signs={result.warningSigns.map(server)} />}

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
              <p dir="auto">{server(result.advice)}</p>
              <p className="meta">
                {t.triage.source[result.source]}
                {t.common.sep}
                {server(result.disclaimer)}
              </p>
              {!result.isEmergency && (
                <div className="form__actions">
                  <LinkButton
                    to={session ? `/care/ask${query}` : `/login?next=${encodeURIComponent(`/care/ask${query}`)}`}
                    variant="primary"
                  >
                    {t.triage.ask}
                  </LinkButton>
                  <LinkButton to={`/slots${query}`}>{t.triage.book}</LinkButton>
                  <Button variant="quiet" onClick={restart}>
                    {t.triage.restart}
                  </Button>
                </div>
              )}
              {result.isEmergency && (
                <Button variant="quiet" onClick={restart}>
                  {t.triage.restart}
                </Button>
              )}
            </div>
          )}
        </section>
      )}
    </div>
  );
}
