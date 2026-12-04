// The patient's consultations (BE3-01, 03, 04, 05): ask a question, follow it, attach files, share the health
// profile, close and rate; and for booked sessions the time, the chat, cancellation and the doctor's summary.
import { useState } from "react";
import { Link, useNavigate, useParams, useSearchParams } from "react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { consultationsApi } from "@/api/care";
import { keys } from "@/api/keys";
import type { ConsultationDto, ConsultationStatus, CreateConsultationResult } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Check, Field, Input, LinkButton, Select, Stars, Textarea } from "@/ui/controls";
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
import { DependentSelect, FilePicker, SpecialtySelect } from "@/ui/pickers";
import { AttachmentList, Answers, CareNav, ConsultationRoute, ConsultationStatusChip, DisclaimerCheck } from "./shared";

export function AskPage() {
  const { t } = useI18n();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const toast = useToast();
  const [params] = useSearchParams();
  const [specialty, setSpecialty] = useState(params.get("specialty") ?? "");
  const [title, setTitle] = useState("");
  const [symptoms, setSymptoms] = useState("");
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

const STATUSES: ConsultationStatus[] = ["Open", "Answered", "Closed", "Booked", "Completed", "Cancelled"];

export function MyConsultationsPage() {
  const { t, ago, specialty } = useI18n();
  const [status, setStatus] = useState<ConsultationStatus | "">("");
  const list = useQuery({
    queryKey: [...keys.myConsultations, status],
    queryFn: () => consultationsApi.mine(status || undefined),
  });
  return (
    <div className="page">
      <CareNav />
      <PageHeader
        title={t.consultations.mineTitle}
        actions={
          <LinkButton to="/care/ask" variant="primary">
            {t.consultations.newTitle}
          </LinkButton>
        }
      />
      <div className="filters filters--inline">
        <Field label={t.admin.status}>
          <Select value={status} onChange={(e) => setStatus(e.target.value as ConsultationStatus | "")}>
            <option value="">{t.common.all}</option>
            {STATUSES.map((s) => (
              <option key={s} value={s}>
                {t.enums.consultationStatus[s]}
              </option>
            ))}
          </Select>
        </Field>
      </div>
      <QueryState
        query={list}
        empty={(items) =>
          items.length === 0 && (
            <Empty action={<LinkButton to="/care">{t.care.tabs.triage}</LinkButton>}>{t.consultations.mineEmpty}</Empty>
          )
        }
      >
        {(items) => (
          <ul className="rows">
            {items.map((c) => (
              <li key={c.id} className="rows__item">
                <Link to={`/consultations/${c.id}`} className="rows__link">
                  <span className="rows__main">
                    <strong dir="auto">{c.title}</strong>
                    <span className="meta">
                      {t.enums.consultationKind[c.kind]}
                      {t.common.sep}
                      {specialty(c.specialty)}
                      {t.common.sep}
                      {ago(c.createdAt)}
                    </span>
                  </span>
                  <span className="rows__side">
                    <ConsultationStatusChip status={c.status} />
                  </span>
                </Link>
              </li>
            ))}
          </ul>
        )}
      </QueryState>
    </div>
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
  const refresh = () => {
    queryClient.invalidateQueries({ queryKey: keys.consultation(c.id) });
    queryClient.invalidateQueries({ queryKey: keys.myConsultations, exact: false });
  };
  const close = useMutation({
    mutationFn: () => consultationsApi.close(c.id),
    onSuccess: refresh,
    onError: errorToast,
  });
  const cancel = useMutation({
    mutationFn: () => consultationsApi.cancelSession(c.id),
    onSuccess: refresh,
    onError: errorToast,
  });
  const share = useMutation({
    mutationFn: (v: boolean) => consultationsApi.shareHealthProfile(c.id, v),
    onSuccess: refresh,
    onError: errorToast,
  });

  const isSession = c.kind === "Session";
  const finished = c.status === "Closed" || c.status === "Completed" || c.status === "Cancelled";
  const canRate = c.doctorId != null && (c.status === "Answered" || c.status === "Closed" || c.status === "Completed");
  const sessionLive = isSession && c.status === "Booked";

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
        actions={
          sessionLive &&
          c.threadId && (
            <LinkButton to={`/chat/${c.threadId}`} variant="primary">
              {t.consultations.chat}
            </LinkButton>
          )
        }
      />
      {c.isEmergency && <EmergencyNotice />}
      <ConsultationRoute kind={c.kind} status={c.status} signal={!sessionLive} />

      <div className="split">
        <div className="stack">
          <Facts
            items={[
              ...(c.scheduledAt ? [{ label: t.consultations.sessionAt, value: dateTime(c.scheduledAt) }] : []),
              ...(c.doctorName ? [{ label: t.consultations.doctor, value: <bdi>{c.doctorName}</bdi> }] : []),
            ]}
          />
          <Section title={t.consultations.symptoms}>
            <p dir="auto" className="prewrap">
              {c.symptoms}
            </p>
          </Section>
          {c.summary && (
            <Section title={t.consultations.summary}>
              <p dir="auto" className="prewrap">
                {c.summary}
              </p>
            </Section>
          )}
          {!isSession && (
            <Section title={t.consultations.answers}>
              <Answers answers={c.answers} />
            </Section>
          )}
          <Section title={t.consultations.attachments}>
            <AttachmentList attachments={c.attachments} />
            {!finished && c.attachments.length < 5 && <AttachmentUpload id={c.id} />}
          </Section>
        </div>

        <aside className="panel stack">
          {!finished && (
            <Check
              label={t.consultations.share}
              hint={t.consultations.shareHint}
              checked={c.shareHealthProfile}
              disabled={share.isPending}
              onChange={(e) => share.mutate(e.target.checked)}
            />
          )}
          {!isSession && (c.status === "Open" || c.status === "Answered") && (
            <ConfirmButton
              variant="quiet"
              label={t.consultations.close}
              question={t.consultations.closeConfirm}
              busy={close.isPending}
              onConfirm={() => close.mutateAsync().catch(() => undefined)}
            />
          )}
          {sessionLive && (
            <ConfirmButton
              variant="quiet"
              label={t.consultations.cancelSession}
              question={t.consultations.cancelConfirm}
              busy={cancel.isPending}
              onConfirm={() => cancel.mutateAsync().catch(() => undefined)}
            />
          )}
          {isSession && !sessionLive && c.threadId && (
            <LinkButton to={`/chat/${c.threadId}`} variant="quiet">
              {t.consultations.chat}
            </LinkButton>
          )}
          {canRate && <RateDoctor id={c.id} />}
          {c.doctorId && (
            <Link to={`/doctors/${encodeURIComponent(c.doctorId)}`} className="meta">
              {t.consultations.doctorProfile}
            </Link>
          )}
        </aside>
      </div>
    </>
  );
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
