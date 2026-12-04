// The doctor's workspace (BE3-01, 03, 05): the queue of open questions in their specialty, their consultations,
// answering, the patient's shared health profile, completing sessions, and their slots.
import { useState, type ReactNode } from "react";
import { Link, useParams } from "react-router";
import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ApiError } from "@/api/client";
import { doctorsApi, consultationsApi, slotsApi } from "@/api/care";
import { keys } from "@/api/keys";
import { useAuth } from "@/auth/useSession";
import type { DoctorConsultationDto } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Field, Input, LinkButton, Textarea } from "@/ui/controls";
import { ConfirmButton } from "@/ui/Dialog";
import { Chip, Empty, ErrorNotice, QueryState, SkeletonList, fieldError, useErrorToast, useToast } from "@/ui/feedback";
import { Facts, PageHeader, Pager, Section, SubNav } from "@/ui/layout";
import { AttachmentList, Answers, ConsultationRoute, ConsultationStatusChip } from "@/features/care/shared";

function DoctorNav() {
  const { t } = useI18n();
  return (
    <SubNav
      label={t.nav.doctor}
      items={[
        { to: "/doctor", label: t.doctor.tabs.queue, end: true },
        { to: "/doctor/consultations", label: t.doctor.tabs.mine },
        { to: "/doctor/slots", label: t.doctor.tabs.slots },
      ]}
    />
  );
}

/** A 403 from the doctor endpoints means the profile is not verified yet; say that instead of a generic error. */
function DoctorState<T>({
  query,
  children,
  empty,
}: {
  query: Parameters<typeof QueryState<T>>[0]["query"];
  empty?: (d: T) => ReactNode | false;
  children: (d: T) => ReactNode;
}) {
  const { t } = useI18n();
  if (query.error instanceof ApiError && query.error.status === 403) {
    return <Empty action={<LinkButton to="/account">{t.doctor.toAccount}</LinkButton>}>{t.doctor.pending}</Empty>;
  }
  return (
    <QueryState query={query} empty={empty}>
      {children}
    </QueryState>
  );
}

const PAGE_SIZE = 20;

export function DoctorQueuePage() {
  const { t, ago, specialty } = useI18n();
  const [page, setPage] = useState(1);
  const queue = useQuery({
    queryKey: keys.doctorQueue(page),
    queryFn: () => doctorsApi.queue(page, PAGE_SIZE),
    placeholderData: keepPreviousData,
    retry: false,
  });
  return (
    <div className="page">
      <DoctorNav />
      <PageHeader title={t.doctor.tabs.queue} />
      <DoctorState
        query={queue}
        empty={(list) => list.length === 0 && page === 1 && <Empty>{t.doctor.queueEmpty}</Empty>}
      >
        {(list) => (
          <>
            <ul className="rows">
              {list.map((q) => (
                <li key={q.id} className="rows__item">
                  <Link to={`/doctor/consultations/${q.id}`} className="rows__link">
                    <span className="rows__main">
                      <strong dir="auto">{q.title}</strong>
                      <span className="meta">
                        <bdi>{q.patientName}</bdi>
                        {t.common.sep}
                        {specialty(q.specialty)}
                        {t.common.sep}
                        {ago(q.createdAt)}
                      </span>
                    </span>
                    <span className="rows__side">
                      {q.isEmergency && <Chip tone="alert">{t.care.emergencyTitle}</Chip>}
                      {q.attachmentCount > 0 && <span className="meta">{t.doctor.attachments(q.attachmentCount)}</span>}
                    </span>
                  </Link>
                </li>
              ))}
            </ul>
            <Pager page={page} onPage={setPage} hasMore={list.length === PAGE_SIZE} />
          </>
        )}
      </DoctorState>
    </div>
  );
}

export function DoctorConsultationsPage() {
  const { t, dateTime, ago } = useI18n();
  const list = useQuery({ queryKey: keys.doctorConsultations, queryFn: () => doctorsApi.mine(), retry: false });
  return (
    <div className="page">
      <DoctorNav />
      <PageHeader title={t.doctor.tabs.mine} />
      <DoctorState query={list} empty={(items) => items.length === 0 && <Empty>{t.doctor.mineEmpty}</Empty>}>
        {(items) => (
          <ul className="rows">
            {items.map((c) => (
              <li key={c.id} className="rows__item">
                <Link to={`/doctor/consultations/${c.id}`} className="rows__link">
                  <span className="rows__main">
                    <strong dir="auto">{c.title}</strong>
                    <span className="meta">
                      <bdi>{c.patientName}</bdi>
                      {t.common.sep}
                      {c.scheduledAt ? dateTime(c.scheduledAt) : ago(c.createdAt)}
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
      </DoctorState>
    </div>
  );
}

export function DoctorConsultationPage() {
  const id = Number(useParams().id);
  const c = useQuery({ queryKey: keys.doctorConsultation(id), queryFn: () => doctorsApi.get(id), retry: false });
  return (
    <div className="page">
      <DoctorNav />
      {c.isPending ? (
        <SkeletonList count={2} />
      ) : c.data ? (
        <Detail c={c.data} />
      ) : (
        <DoctorState query={c}>{() => null}</DoctorState>
      )}
    </div>
  );
}

function Detail({ c }: { c: DoctorConsultationDto }) {
  const { t, dateTime, specialty } = useI18n();
  const { session } = useAuth();
  // A booked session has its doctor from the start; a question gets one with its first answer.
  const assigned = c.kind === "Session" || c.answers.some((a) => a.doctorId === session?.userId);
  const queryClient = useQueryClient();
  const errorToast = useErrorToast();
  const refresh = () => {
    queryClient.invalidateQueries({ queryKey: ["doctor"] });
  };
  const cancel = useMutation({
    mutationFn: () => consultationsApi.cancelSession(c.id),
    onSuccess: refresh,
    onError: errorToast,
  });
  const isSession = c.kind === "Session";
  const canAnswer = !isSession && (c.status === "Open" || c.status === "Answered");
  const booked = isSession && c.status === "Booked";

  return (
    <>
      <PageHeader
        back={
          <LinkButton variant="quiet" to="/doctor/consultations">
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
            {c.isEmergency && <Chip tone="alert">{t.care.emergencyTitle}</Chip>}
          </span>
        }
        actions={
          isSession &&
          c.threadId && (
            <LinkButton to={`/chat/${c.threadId}`} variant={booked ? "default" : "quiet"}>
              {t.consultations.chat}
            </LinkButton>
          )
        }
      />
      <ConsultationRoute kind={c.kind} status={c.status} />
      <div className="split">
        <div className="stack">
          <Facts
            items={[
              { label: t.doctor.patient, value: <bdi>{c.patientName}</bdi> },
              ...(c.scheduledAt ? [{ label: t.consultations.sessionAt, value: dateTime(c.scheduledAt) }] : []),
            ]}
          />
          <Section title={t.consultations.symptoms}>
            <p dir="auto" className="prewrap">
              {c.symptoms}
            </p>
          </Section>
          {c.attachments.length > 0 && (
            <Section title={t.consultations.attachments}>
              <AttachmentList attachments={c.attachments} />
            </Section>
          )}
          {!isSession && (
            <Section title={t.consultations.answers}>
              <Answers answers={c.answers} />
            </Section>
          )}
          {c.summary && (
            <Section title={t.consultations.summary}>
              <p dir="auto" className="prewrap">
                {c.summary}
              </p>
            </Section>
          )}
        </div>
        <aside className="panel stack">
          {canAnswer && <AnswerForm id={c.id} />}
          {booked && <CompleteForm id={c.id} />}
          <HealthProfile id={c.id} shared={c.healthProfileShared} assigned={assigned} />
          {booked && (
            <ConfirmButton
              variant="quiet"
              label={t.consultations.cancelSession}
              question={t.consultations.cancelConfirm}
              busy={cancel.isPending}
              onConfirm={() => cancel.mutateAsync().catch(() => undefined)}
            />
          )}
        </aside>
      </div>
    </>
  );
}

function AnswerForm({ id }: { id: number }) {
  const { t } = useI18n();
  const queryClient = useQueryClient();
  const toast = useToast();
  const [content, setContent] = useState("");
  const answer = useMutation({
    mutationFn: () => doctorsApi.answer(id, content.trim()),
    onSuccess: () => {
      setContent("");
      toast(t.doctor.answered);
      queryClient.invalidateQueries({ queryKey: ["doctor"] });
    },
  });
  return (
    <form
      className="stack"
      onSubmit={(e) => {
        e.preventDefault();
        answer.mutate();
      }}
    >
      <Field label={t.doctor.answer} error={fieldError(answer.error, "content")}>
        <Textarea
          rows={8}
          maxLength={4000}
          dir="auto"
          placeholder={t.doctor.answerPlaceholder}
          value={content}
          onChange={(e) => setContent(e.target.value)}
        />
      </Field>
      <ErrorNotice error={answer.error} />
      <Button type="submit" variant="primary" busy={answer.isPending} disabled={!content.trim()}>
        {t.doctor.sendAnswer}
      </Button>
    </form>
  );
}

function CompleteForm({ id }: { id: number }) {
  const { t } = useI18n();
  const queryClient = useQueryClient();
  const toast = useToast();
  const [summary, setSummary] = useState("");
  const complete = useMutation({
    mutationFn: () => doctorsApi.complete(id, summary.trim()),
    onSuccess: () => {
      toast(t.doctor.completed);
      queryClient.invalidateQueries({ queryKey: ["doctor"] });
    },
  });
  return (
    <form
      className="stack"
      onSubmit={(e) => {
        e.preventDefault();
        complete.mutate();
      }}
    >
      <Field label={t.doctor.summaryLabel} error={fieldError(complete.error, "summary")}>
        <Textarea
          rows={6}
          maxLength={4000}
          dir="auto"
          placeholder={t.doctor.summaryPlaceholder}
          value={summary}
          onChange={(e) => setSummary(e.target.value)}
        />
      </Field>
      <ErrorNotice error={complete.error} />
      <Button type="submit" variant="primary" busy={complete.isPending} disabled={!summary.trim()}>
        {t.doctor.complete}
      </Button>
    </form>
  );
}

/** The API shows a shared profile only to the doctor the consultation belongs to. An open question has no doctor yet,
 *  so the profile appears once this doctor answers it (answering refreshes every "doctor" query). */
function HealthProfile({ id, shared, assigned }: { id: number; shared: boolean; assigned: boolean }) {
  const { t } = useI18n();
  const profile = useQuery({
    queryKey: keys.doctorHealth(id),
    queryFn: () => doctorsApi.healthProfile(id),
    enabled: shared && assigned,
    retry: false,
  });
  return (
    <Section title={t.doctor.healthProfile}>
      {!shared ? (
        <p className="meta">{t.doctor.healthNotShared}</p>
      ) : !assigned ? (
        <p className="meta">{t.doctor.healthAfterAnswer}</p>
      ) : profile.data ? (
        <Facts
          items={[
            { label: t.doctor.bloodType, value: <bdi>{profile.data.bloodType ?? t.common.unknown}</bdi> },
            { label: t.doctor.chronic, value: profile.data.chronicConditions || t.common.none },
            { label: t.doctor.medications, value: profile.data.currentMedications || t.common.none },
          ]}
        />
      ) : profile.error ? (
        <p className="meta">{t.doctor.healthNotShared}</p>
      ) : (
        <SkeletonList count={1} />
      )}
    </Section>
  );
}

export function DoctorSlotsPage() {
  const { t, dateTime } = useI18n();
  const queryClient = useQueryClient();
  const errorToast = useErrorToast();
  const slots = useQuery({ queryKey: keys.mySlots, queryFn: () => slotsApi.mine(), retry: false });
  const remove = useMutation({
    mutationFn: slotsApi.remove,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.mySlots }),
    onError: errorToast,
  });
  return (
    <div className="page">
      <DoctorNav />
      <PageHeader title={t.doctor.slotsTitle} />
      <div className="split">
        <DoctorState query={slots} empty={(list) => list.length === 0 && <Empty>{t.doctor.slotsEmpty}</Empty>}>
          {(list) => (
            <ul className="rows">
              {list.map((s) => (
                <li key={s.id} className="rows__item rows__item--static">
                  <span className="rows__main">
                    <strong>{dateTime(s.startsAt)}</strong>
                    <span className="meta">
                      {t.slots.duration(
                        Math.round((new Date(s.endsAt).getTime() - new Date(s.startsAt).getTime()) / 60_000),
                      )}
                    </span>
                  </span>
                  <span className="rows__side">
                    {s.isBooked ? (
                      <>
                        <Chip>{t.doctor.slotBooked}</Chip>
                        {s.consultationId && (
                          <LinkButton variant="quiet" to={`/doctor/consultations/${s.consultationId}`}>
                            {t.doctor.openSession}
                          </LinkButton>
                        )}
                      </>
                    ) : (
                      <>
                        <Chip tone="quiet">{t.doctor.slotFree}</Chip>
                        <Button
                          variant="quiet"
                          busy={remove.isPending && remove.variables === s.id}
                          onClick={() => remove.mutate(s.id)}
                        >
                          {t.common.delete}
                        </Button>
                      </>
                    )}
                  </span>
                </li>
              ))}
            </ul>
          )}
        </DoctorState>
        <aside className="panel">
          <SlotForm />
        </aside>
      </div>
    </div>
  );
}

/** A datetime-local value is the doctor's local time; the API takes UTC. */
function toUtc(local: string): string {
  return new Date(local).toISOString();
}

function SlotForm() {
  const { t } = useI18n();
  const queryClient = useQueryClient();
  const toast = useToast();
  const [startsAt, setStartsAt] = useState("");
  const [duration, setDuration] = useState(30);
  const create = useMutation({
    mutationFn: () => slotsApi.create(toUtc(startsAt), duration),
    onSuccess: () => {
      toast(t.common.saved);
      setStartsAt("");
      queryClient.invalidateQueries({ queryKey: keys.mySlots });
    },
  });
  return (
    <form
      className="stack"
      onSubmit={(e) => {
        e.preventDefault();
        create.mutate();
      }}
    >
      <h2>{t.doctor.addSlot}</h2>
      <Field label={t.doctor.startsAt} error={fieldError(create.error, "startsAt")}>
        <Input type="datetime-local" value={startsAt} onChange={(e) => setStartsAt(e.target.value)} />
      </Field>
      <Field
        label={t.doctor.durationLabel}
        hint={t.doctor.durationHint}
        error={fieldError(create.error, "durationMinutes")}
      >
        <Input
          type="number"
          inputMode="numeric"
          min={15}
          max={120}
          step={15}
          value={duration}
          onChange={(e) => setDuration(Number(e.target.value) || 30)}
        />
      </Field>
      <ErrorNotice error={create.error} />
      <Button type="submit" variant="primary" busy={create.isPending} disabled={!startsAt}>
        {t.doctor.addSlot}
      </Button>
    </form>
  );
}
