// The patient's consultations (BE3-01, 03, 04, 05): ask a question, follow it, attach files, share the health
// profile, close and rate; and for booked sessions the time, the chat, cancellation and the doctor's summary.
import { useState } from "react";
import { Link, useNavigate, useParams, useSearchParams } from "react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { consultationsApi } from "@/api/care";
import { keys } from "@/api/keys";
import type { ConsultationDto, CreateConsultationResult } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Check, Field, Input, LinkButton, Stars, Textarea } from "@/ui/controls";
import { ConfirmButton } from "@/ui/Dialog";
import {
  EmergencyNotice,
  Empty,
  ErrorNotice,
  Notice,
  QueryState,
  SkeletonList,
  fieldError,
  useErrorToast,
  useToast,
} from "@/ui/feedback";
import { Facts, PageHeader, Section } from "@/ui/layout";
import { NextStep } from "@/ui/NextStep";
import { DependentSelect, FilePicker, SpecialtySelect } from "@/ui/pickers";
import { clearDraft, readDraft } from "./draft";
import { groupForPatient, patientStep, type PatientStep } from "./journey";
import {
  AttachmentList,
  CareNav,
  CaseThread,
  ConsultationRoute,
  ConsultationStatusChip,
  DisclaimerCheck,
} from "./shared";

export function AskPage() {
  const { t } = useI18n();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const toast = useToast();
  const [params] = useSearchParams();
  const [draft] = useState(readDraft);
  const [specialty, setSpecialty] = useState(params.get("specialty") ?? draft?.specialty ?? "");
  const [title, setTitle] = useState(draft?.title ?? "");
  const [symptoms, setSymptoms] = useState(draft?.symptoms ?? "");
  const [anonymous, setAnonymous] = useState(false);
  const [dependentId, setDependentId] = useState<number | null>(null);
  const [accepted, setAccepted] = useState(false);
  const [emergency, setEmergency] = useState<CreateConsultationResult | null>(null);

  const create = useMutation({
    mutationFn: () =>
      consultationsApi.create({
        specialty,
        title: title.trim(),
        symptoms: symptoms.trim(),
        isAnonymous: anonymous,
        dependentId,
        acceptDisclaimer: accepted,
      }),
    onSuccess: (result) => {
      queryClient.invalidateQueries({ queryKey: keys.myConsultations });
      clearDraft();
      if (result.isEmergency) {
        // The question is saved, but the person must see the emergency advice before anything else.
        setEmergency(result);
        window.scrollTo(0, 0);
        return;
      }
      toast(t.consultations.created);
      navigate(`/consultations/${result.consultation.id}`);
    },
  });
  const err = create.error;

  if (emergency) {
    return (
      <div className="page page--form">
        <EmergencyNotice signs={emergency.warningSigns} />
        <p>
          <Link to={`/consultations/${emergency.consultation.id}`}>{t.consultations.openSaved}</Link>
        </p>
      </div>
    );
  }

  return (
    <div className="page page--form">
      <CareNav />
      <PageHeader title={t.consultations.newTitle} />
      {draft && <Notice>{t.journey.draftNote}</Notice>}
      <form
        className="form"
        noValidate
        onSubmit={(e) => {
          e.preventDefault();
          create.mutate();
        }}
      >
        <Field label={t.consultations.specialty} error={fieldError(err, "specialty")}>
          <SpecialtySelect value={specialty} onChange={setSpecialty} />
        </Field>
        <Field label={t.consultations.title} error={fieldError(err, "title")}>
          <Input
            maxLength={200}
            placeholder={t.consultations.titlePlaceholder}
            value={title}
            onChange={(e) => setTitle(e.target.value)}
          />
        </Field>
        <Field label={t.consultations.symptoms} hint={t.consultations.symptomsHint} error={fieldError(err, "symptoms")}>
          <Textarea rows={6} maxLength={4000} value={symptoms} onChange={(e) => setSymptoms(e.target.value)} />
        </Field>
        <Field label={t.consultations.forWhom}>
          <DependentSelect value={dependentId} onChange={setDependentId} selfLabel={t.requests.forMe} />
        </Field>
        <Check label={t.consultations.anonymous} checked={anonymous} onChange={(e) => setAnonymous(e.target.checked)} />
        <DisclaimerCheck checked={accepted} onChange={setAccepted} error={fieldError(err, "acceptDisclaimer")} />
        <ErrorNotice error={err} />
        <div className="form__actions">
          <Button type="submit" variant="primary" busy={create.isPending} disabled={!accepted}>
            {t.consultations.submit}
          </Button>
        </div>
      </form>
    </div>
  );
}

export function MyConsultationsPage() {
  const { t } = useI18n();
  const list = useQuery({ queryKey: keys.myConsultations, queryFn: () => consultationsApi.mine() });
  return (
    <div className="page">
      <CareNav />
      <PageHeader
        title={t.consultations.mineTitle}
        actions={
          <LinkButton to="/care" variant="primary">
            {t.consultations.newTitle}
          </LinkButton>
        }
      />
      <QueryState
        query={list}
        empty={(items) =>
          items.length === 0 && (
            <Empty action={<LinkButton to="/care">{t.care.tabs.triage}</LinkButton>}>{t.consultations.mineEmpty}</Empty>
          )
        }
      >
        {(items) => {
          const groups = groupForPatient(items);
          return (
            <>
              <ConsultationGroup title={t.journey.groups.yourMove} items={groups.yourMove} turn />
              <ConsultationGroup title={t.journey.groups.waiting} items={groups.waiting} />
              <ConsultationGroup title={t.journey.groups.done} items={groups.done} />
            </>
          );
        }}
      </QueryState>
    </div>
  );
}

function ConsultationGroup({ title, items, turn }: { title: string; items: ConsultationDto[]; turn?: boolean }) {
  if (items.length === 0) return null;
  return (
    <Section title={title}>
      <ul className="rows">
        {items.map((c) => (
          <ConsultationRow key={c.id} c={c} turn={turn} />
        ))}
      </ul>
    </Section>
  );
}

/** One consultation in a list, with the one fact that matters for its state: when a session is, who answered, or
 *  how long a question has waited. */
export function ConsultationRow({ c, turn }: { c: ConsultationDto; turn?: boolean }) {
  const { t, ago, dateTime, specialty } = useI18n();
  const context =
    c.status === "Booked" && c.scheduledAt
      ? t.journey.when(dateTime(c.scheduledAt), ago(c.scheduledAt))
      : c.doctorName
        ? c.doctorName
        : t.journey.sent(ago(c.createdAt));
  return (
    <li className={`rows__item${turn ? " rows__item--turn" : ""}`}>
      <Link to={`/consultations/${c.id}`} className="rows__link">
        <span className="rows__main">
          <strong dir="auto">{c.title}</strong>
          <span className="meta">
            {t.enums.consultationKind[c.kind]}
            {t.common.sep}
            {specialty(c.specialty)}
            {t.common.sep}
            <bdi>{context}</bdi>
          </span>
        </span>
        <span className="rows__side">
          <ConsultationStatusChip status={c.status} />
        </span>
      </Link>
    </li>
  );
}

export function ConsultationPage() {
  const id = Number(useParams().id);
  const consultation = useQuery({ queryKey: keys.consultation(id), queryFn: () => consultationsApi.get(id) });
  return (
    <div className="page">
      <CareNav />
      {consultation.isPending ? (
        <SkeletonList count={2} />
      ) : consultation.data ? (
        <ConsultationDetail c={consultation.data} />
      ) : (
        <ErrorNotice error={consultation.error} onRetry={() => consultation.refetch()} />
      )}
    </div>
  );
}

function ConsultationDetail({ c }: { c: ConsultationDto }) {
  const { t, dateTime, specialty } = useI18n();
  const queryClient = useQueryClient();
  const errorToast = useErrorToast();
  const [now] = useState(Date.now);
  const refresh = () => {
    queryClient.invalidateQueries({ queryKey: keys.consultation(c.id) });
    queryClient.invalidateQueries({ queryKey: keys.myConsultations, exact: false });
  };
  const share = useMutation({
    mutationFn: (v: boolean) => consultationsApi.shareHealthProfile(c.id, v),
    onSuccess: refresh,
    onError: errorToast,
  });

  const step = patientStep(c, now);
  const finished = step === "closed" || step === "completed" || step === "cancelled";
  const canAttach = !finished && c.attachments.length < 5;

  return (
    <>
      <PageHeader
        back={
          <LinkButton variant="quiet" to="/consultations">
            {t.common.back}
          </LinkButton>
        }
        title={<span dir="auto">{c.title}</span>}
        lead={
          <span className="row row--tight">
            <ConsultationStatusChip status={c.status} />
            <span>
              {t.enums.consultationKind[c.kind]}
              {t.common.sep}
              {specialty(c.specialty)}
            </span>
          </span>
        }
      />
      {c.isEmergency && <EmergencyNotice />}
      <PatientNextStep c={c} step={step} canAttach={canAttach} onChange={refresh} />
      <ConsultationRoute kind={c.kind} status={c.status} />

      <div className="split">
        <div className="stack">
          <Section title={t.journey.conversation}>
            <CaseThread
              author={t.journey.you}
              createdAt={c.createdAt}
              symptoms={c.symptoms}
              answers={c.answers}
              summary={c.summary}
              summaryBy={c.doctorName}
              pending={c.kind === "Question" ? t.consultations.noAnswers : undefined}
            />
          </Section>
          <Section title={t.consultations.attachments}>
            <AttachmentList attachments={c.attachments} />
            {/* While waiting, uploading is the next step and lives in that panel. */}
            {canAttach && step !== "waiting" && <AttachmentUpload id={c.id} />}
            {c.attachments.length === 0 && !canAttach && <p className="meta">{t.common.none}</p>}
          </Section>
        </div>

        <aside className="panel stack">
          <Facts
            items={[
              ...(c.scheduledAt ? [{ label: t.consultations.sessionAt, value: dateTime(c.scheduledAt) }] : []),
              ...(c.doctorName ? [{ label: t.consultations.doctor, value: <bdi>{c.doctorName}</bdi> }] : []),
              { label: t.consultations.specialty, value: specialty(c.specialty) },
            ]}
          />
          {!finished && (
            <Check
              label={t.consultations.share}
              hint={t.consultations.shareHint}
              checked={c.shareHealthProfile}
              disabled={share.isPending}
              onChange={(e) => share.mutate(e.target.checked)}
            />
          )}
          {c.doctorId && <Link to={`/doctors/${encodeURIComponent(c.doctorId)}`}>{t.consultations.doctorProfile}</Link>}
        </aside>
      </div>
    </>
  );
}

/** The panel at the top of a consultation: what the patient can do now, from patientStep(). */
function PatientNextStep({
  c,
  step,
  canAttach,
  onChange,
}: {
  c: ConsultationDto;
  step: PatientStep;
  canAttach: boolean;
  onChange: () => void;
}) {
  const { t, dateTime, ago, specialty } = useI18n();
  const errorToast = useErrorToast();
  const close = useMutation({
    mutationFn: () => consultationsApi.close(c.id),
    onSuccess: onChange,
    onError: errorToast,
  });
  const cancel = useMutation({
    mutationFn: () => consultationsApi.cancelSession(c.id),
    onSuccess: onChange,
    onError: errorToast,
  });
  const doctor = c.doctorName ?? t.consultations.doctor;
  const when = c.scheduledAt ? t.journey.when(dateTime(c.scheduledAt), ago(c.scheduledAt)) : undefined;
  const doctorPage = c.doctorId ? `/doctors/${encodeURIComponent(c.doctorId)}` : null;
  const chat = c.threadId ? `/chat/${c.threadId}` : null;
  const rate = c.doctorId ? <RateDoctor id={c.id} /> : null;

  switch (step) {
    case "waiting":
      return (
        <NextStep
          title={t.journey.waitingTitle(specialty(c.specialty))}
          actions={canAttach && <AttachmentUpload id={c.id} />}
        >
          <p>{t.journey.waitingBody}</p>
        </NextStep>
      );
    case "answered":
      return (
        <NextStep
          title={t.journey.answeredTitle(doctor)}
          actions={
            <>
              <ConfirmButton
                variant="primary"
                label={t.journey.closeResolved}
                question={t.consultations.closeConfirm}
                busy={close.isPending}
                onConfirm={() => close.mutateAsync().catch(() => undefined)}
              />
              {doctorPage && <LinkButton to={doctorPage}>{t.journey.bookSameDoctor}</LinkButton>}
            </>
          }
        >
          <p>{t.journey.answeredBody}</p>
          {rate}
        </NextStep>
      );
    case "closed":
      return (
        <NextStep
          title={t.journey.closedTitle}
          actions={
            <>
              <LinkButton to="/care" variant="primary">
                {t.journey.startOver}
              </LinkButton>
              {doctorPage && <LinkButton to={doctorPage}>{t.journey.bookSameDoctor}</LinkButton>}
            </>
          }
        >
          <p>{t.journey.closedBody}</p>
          {rate}
        </NextStep>
      );
    case "upcoming":
      return (
        <NextStep
          title={t.journey.upcomingTitle(doctor)}
          when={when}
          actions={
            <>
              {chat && (
                <LinkButton to={chat} variant="primary">
                  {t.consultations.chat}
                </LinkButton>
              )}
              <ConfirmButton
                variant="quiet"
                label={t.consultations.cancelSession}
                question={t.consultations.cancelConfirm}
                busy={cancel.isPending}
                onConfirm={() => cancel.mutateAsync().catch(() => undefined)}
              />
            </>
          }
        >
          <p>{t.journey.upcomingBody}</p>
        </NextStep>
      );
    case "inSession":
      return (
        <NextStep
          title={t.journey.inSessionTitle}
          when={when}
          actions={
            chat && (
              <LinkButton to={chat} variant="primary">
                {t.consultations.chat}
              </LinkButton>
            )
          }
        >
          <p>{t.journey.inSessionBody}</p>
        </NextStep>
      );
    case "completed":
      return (
        <NextStep
          title={t.journey.completedTitle}
          actions={
            <>
              {doctorPage && (
                <LinkButton to={doctorPage} variant="primary">
                  {t.journey.bookSameDoctor}
                </LinkButton>
              )}
              {chat && (
                <LinkButton to={chat} variant="quiet">
                  {t.consultations.chat}
                </LinkButton>
              )}
            </>
          }
        >
          <p>{t.journey.completedBody}</p>
          {rate}
        </NextStep>
      );
    case "cancelled":
      return (
        <NextStep
          title={t.journey.cancelledTitle}
          actions={
            <LinkButton to={`/slots?specialty=${encodeURIComponent(c.specialty)}`} variant="primary">
              {t.journey.bookAnother}
            </LinkButton>
          }
        >
          <p>{t.journey.cancelledBody}</p>
        </NextStep>
      );
  }
}

function AttachmentUpload({ id }: { id: number }) {
  const { t } = useI18n();
  const queryClient = useQueryClient();
  const upload = useMutation({
    mutationFn: (file: File) => consultationsApi.attach(id, file),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.consultation(id) }),
  });
  return (
    <div className="stack stack--tight">
      <FilePicker
        label={upload.isPending ? t.common.sending : t.consultations.attach}
        accept="image/jpeg,image/png,image/webp,application/pdf"
        onFile={(f) => f && upload.mutate(f)}
      />
      <p className="hint">{t.consultations.attachHint}</p>
      <ErrorNotice error={upload.error} />
    </div>
  );
}

function RateDoctor({ id }: { id: number }) {
  const { t } = useI18n();
  const [rating, setRating] = useState(0);
  const [sent, setSent] = useState(false);
  const rate = useMutation({ mutationFn: () => consultationsApi.rate(id, rating), onSuccess: () => setSent(true) });
  if (sent) return <Notice>{t.consultations.rated}</Notice>;
  // 409 means this consultation was rated already: say so instead of showing an error.
  if (rate.error && (rate.error as { status?: number }).status === 409)
    return <p className="meta">{t.consultations.alreadyRated}</p>;
  return (
    <form
      className="stack stack--tight"
      onSubmit={(e) => {
        e.preventDefault();
        rate.mutate();
      }}
    >
      <Stars value={rating} onChange={setRating} label={t.consultations.rateTitle} starLabel={t.trust.stars} />
      <ErrorNotice error={rate.error} />
      <Button type="submit" busy={rate.isPending} disabled={rating === 0}>
        {t.common.send}
      </Button>
    </form>
  );
}
