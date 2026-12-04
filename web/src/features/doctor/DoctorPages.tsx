// The doctor's clinic (BE3-01, 03, 05). It opens on what to do now (a session about to start, else the question that
// has waited longest), lets the doctor move through the queue one answer after another, groups their own
// consultations by what is left to do, and lays their open times out by day. The rules are in care/journey.ts.
import { useState, type ReactNode } from "react";
import { Link, useParams } from "react-router";
import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ApiError } from "@/api/client";
import { doctorsApi, consultationsApi, slotsApi } from "@/api/care";
import { keys } from "@/api/keys";
import { useAuth } from "@/auth/useSession";
import type { DoctorConsultationDto, DoctorQueueItemDto, SlotDto } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Field, Input, LinkButton, Select, Textarea } from "@/ui/controls";
import { ConfirmButton } from "@/ui/Dialog";
import { Chip, Empty, ErrorNotice, QueryState, SkeletonList, fieldError, useErrorToast, useToast } from "@/ui/feedback";
import { Facts, PageHeader, Pager, Section, SubNav } from "@/ui/layout";
import { NextStep } from "@/ui/NextStep";
import { doctorNext, groupForDoctor } from "@/features/care/journey";
import { AttachmentList, CaseThread, ConsultationRoute, ConsultationStatusChip } from "@/features/care/shared";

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
  const { t } = useI18n();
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
      <PageHeader title={t.doctor.title} />
      <DoctorState query={queue}>
        {(list) => (
          <>
            {page === 1 && <ClinicNext queue={list} />}
            <Section title={t.doctor.tabs.queue}>
              <p className="meta">{t.journey.queueOrder}</p>
              {list.length === 0 && page === 1 ? (
                <Empty>{t.doctor.queueEmpty}</Empty>
              ) : (
                <ul className="rows">
                  {list.map((q, i) => (
                    <QueueRow key={q.id} q={q} first={page === 1 && i === 0} />
                  ))}
                </ul>
              )}
              <Pager page={page} onPage={setPage} hasMore={list.length === PAGE_SIZE} />
            </Section>
          </>
        )}
      </DoctorState>
    </div>
  );
}

function QueueRow({ q, first }: { q: DoctorQueueItemDto; first: boolean }) {
  const { t, ago } = useI18n();
  return (
    <li className={`rows__item${first ? " rows__item--turn" : ""}`}>
      <Link to={`/doctor/consultations/${q.id}`} className="rows__link">
        <span className="rows__main">
          <strong dir="auto">{q.title}</strong>
          <span className="meta">
            <bdi>{q.patientName}</bdi>
            {t.common.sep}
            {t.journey.sent(ago(q.createdAt))}
            {q.attachmentCount > 0 && (
              <>
                {t.common.sep}
                {t.doctor.attachments(q.attachmentCount)}
              </>
            )}
          </span>
        </span>
        <span className="rows__side">
          {q.isEmergency && <Chip tone="alert">{t.care.emergencyTitle}</Chip>}
          {first && <Chip tone="signal">{t.journey.nextUp}</Chip>}
        </span>
      </Link>
    </li>
  );
}

/** The clinic's next step, from doctorNext(): a session about to start, else the head of the queue. */
function ClinicNext({ queue }: { queue: DoctorQueueItemDto[] }) {
  const { t, ago, dateTime } = useI18n();
  const [now] = useState(Date.now);
  const mine = useQuery({ queryKey: keys.doctorConsultations, queryFn: () => doctorsApi.mine(), retry: false });
  if (!mine.data) return null;
  const next = doctorNext(groupForDoctor(mine.data).sessions, queue, now);
  switch (next.kind) {
    case "session":
    case "laterSession": {
      const c = next.session;
      return (
        <NextStep
          title={(next.kind === "session" ? t.journey.sessionTitle : t.journey.laterSessionTitle)(c.patientName)}
          when={c.scheduledAt && t.journey.when(dateTime(c.scheduledAt), ago(c.scheduledAt))}
          actions={
            <>
              <LinkButton to={`/doctor/consultations/${c.id}`} variant="primary">
                {t.journey.openSession}
              </LinkButton>
              {c.threadId && <LinkButton to={`/chat/${c.threadId}`}>{t.consultations.chat}</LinkButton>}
            </>
          }
        >
          <p>{next.kind === "session" ? t.journey.sessionBody : t.doctor.queueEmpty}</p>
        </NextStep>
      );
    }
    case "question": {
      const q = next.question;
      return (
        <NextStep
          title={t.journey.questionTitle}
          actions={
            <LinkButton to={`/doctor/consultations/${q.id}`} variant="primary">
              {t.journey.openQuestion}
            </LinkButton>
          }
        >
          <p>
            <strong dir="auto">{q.title}</strong>
            {q.isEmergency && (
              <>
                {" "}
                <Chip tone="alert">{t.care.emergencyTitle}</Chip>
              </>
            )}
          </p>
          <p>{t.journey.questionBody(ago(q.createdAt))}</p>
        </NextStep>
      );
    }
    case "idle":
      return (
        <NextStep
          title={t.journey.idleTitle}
          actions={
            <LinkButton to="/doctor/slots" variant="primary">
              {t.doctor.addSlot}
            </LinkButton>
          }
        >
          <p>{t.journey.idleBody}</p>
        </NextStep>
      );
  }
}

export function DoctorConsultationsPage() {
  const { t } = useI18n();
  const list = useQuery({ queryKey: keys.doctorConsultations, queryFn: () => doctorsApi.mine(), retry: false });
  return (
    <div className="page">
      <DoctorNav />
      <PageHeader title={t.doctor.tabs.mine} />
      <DoctorState query={list} empty={(items) => items.length === 0 && <Empty>{t.doctor.mineEmpty}</Empty>}>
        {(items) => {
          const groups = groupForDoctor(items);
          return (
            <>
              <DoctorGroup title={t.journey.doctorGroups.sessions} items={groups.sessions} turn />
              <DoctorGroup
                title={t.journey.doctorGroups.followUps}
                hint={t.journey.followUpHint}
                items={groups.followUps}
              />
              <DoctorGroup title={t.journey.doctorGroups.done} items={groups.done} />
            </>
          );
        }}
      </DoctorState>
    </div>
  );
}

function DoctorGroup({
  title,
  hint,
  items,
  turn,
}: {
  title: string;
  hint?: string;
  items: DoctorConsultationDto[];
  turn?: boolean;
}) {
  const { t, dateTime, ago } = useI18n();
  if (items.length === 0) return null;
  return (
    <Section title={title}>
      {hint && <p className="meta">{hint}</p>}
      <ul className="rows">
        {items.map((c) => (
          <li key={c.id} className={`rows__item${turn ? " rows__item--turn" : ""}`}>
            <Link to={`/doctor/consultations/${c.id}`} className="rows__link">
              <span className="rows__main">
                <strong dir="auto">{c.title}</strong>
                <span className="meta">
                  <bdi>{c.patientName}</bdi>
                  {t.common.sep}
                  {c.scheduledAt ? t.journey.when(dateTime(c.scheduledAt), ago(c.scheduledAt)) : ago(c.createdAt)}
                </span>
              </span>
              <span className="rows__side">
                <ConsultationStatusChip status={c.status} viewer="doctor" />
              </span>
            </Link>
          </li>
        ))}
      </ul>
    </Section>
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
        <Detail key={id} c={c.data} />
      ) : (
        <DoctorState query={c}>{() => null}</DoctorState>
      )}
    </div>
  );
}

function Detail({ c }: { c: DoctorConsultationDto }) {
  const { t, dateTime, ago, specialty } = useI18n();
  const { session } = useAuth();
  const [now] = useState(Date.now);
  const [justAnswered, setJustAnswered] = useState(false);
  const queryClient = useQueryClient();
  const errorToast = useErrorToast();
  const cancel = useMutation({
    mutationFn: () => consultationsApi.cancelSession(c.id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["doctor"] }),
    onError: errorToast,
  });
  const isSession = c.kind === "Session";
  // A booked session has its doctor from the start; a question gets one with its first answer.
  const assigned = isSession || c.answers.some((a) => a.doctorId === session?.userId);
  const canAnswer = !isSession && (c.status === "Open" || c.status === "Answered");
  const booked = isSession && c.status === "Booked";
  const started = booked && c.scheduledAt != null && new Date(c.scheduledAt).getTime() <= now;

  return (
    <>
      <PageHeader
        back={
          <LinkButton variant="quiet" to={isSession ? "/doctor/consultations" : "/doctor"}>
            {t.common.back}
          </LinkButton>
        }
        title={<span dir="auto">{c.title}</span>}
        lead={
          <span className="row row--tight">
            <ConsultationStatusChip status={c.status} viewer="doctor" />
            <span>
              {t.enums.consultationKind[c.kind]}
              {t.common.sep}
              {specialty(c.specialty)}
            </span>
            {c.isEmergency && <Chip tone="alert">{t.care.emergencyTitle}</Chip>}
          </span>
        }
      />
      {justAnswered && <AfterAnswer currentId={c.id} />}
      {booked && (
        <NextStep
          title={t.journey.sessionTitle(c.patientName)}
          when={c.scheduledAt && t.journey.when(dateTime(c.scheduledAt), ago(c.scheduledAt))}
          actions={
            <>
              {c.threadId && (
                <LinkButton to={`/chat/${c.threadId}`} variant="primary">
                  {t.consultations.chat}
                </LinkButton>
              )}
              {!started && (
                <ConfirmButton
                  variant="quiet"
                  label={t.consultations.cancelSession}
                  question={t.consultations.cancelConfirm}
                  busy={cancel.isPending}
                  onConfirm={() => cancel.mutateAsync().catch(() => undefined)}
                />
              )}
            </>
          }
        >
          <p>{t.journey.sessionBody}</p>
        </NextStep>
      )}
      <ConsultationRoute kind={c.kind} status={c.status} />
      <div className="split">
        <div className="stack">
          <Section title={t.journey.patientCase}>
            <CaseThread
              author={<bdi>{c.patientName}</bdi>}
              createdAt={c.createdAt}
              symptoms={c.symptoms}
              answers={c.answers}
              summary={c.summary}
            />
          </Section>
          {c.attachments.length > 0 && (
            <Section title={t.consultations.attachments}>
              <AttachmentList attachments={c.attachments} />
            </Section>
          )}
          <HealthProfile id={c.id} shared={c.healthProfileShared} assigned={assigned} />
          {isSession && !booked && c.threadId && (
            <LinkButton to={`/chat/${c.threadId}`} variant="quiet">
              {t.consultations.chat}
            </LinkButton>
          )}
        </div>
        {(canAnswer || booked) && (
          <aside className="panel stack">
            {canAnswer && (
              <AnswerForm
                id={c.id}
                followUp={c.status === "Answered"}
                onAnswered={() => {
                  setJustAnswered(true);
                  window.scrollTo({ top: 0 });
                }}
              />
            )}
            {booked && <CompleteForm id={c.id} />}
          </aside>
        )}
      </div>
    </>
  );
}

/** After an answer: the doctor moves on to the next question without going back to the list. */
function AfterAnswer({ currentId }: { currentId: number }) {
  const { t } = useI18n();
  const queue = useQuery({ queryKey: keys.doctorQueue(1), queryFn: () => doctorsApi.queue(1, PAGE_SIZE) });
  const rest = (queue.data ?? []).filter((q) => q.id !== currentId);
  return (
    <NextStep
      title={t.journey.answerSentTitle}
      actions={
        <>
          {rest[0] && (
            <LinkButton to={`/doctor/consultations/${rest[0].id}`} variant="primary">
              {t.journey.nextQuestion}
            </LinkButton>
          )}
          <LinkButton to="/doctor">{t.journey.backToQueue}</LinkButton>
        </>
      }
    >
      {queue.data && <p>{t.journey.moreWaiting(rest.length)}</p>}
    </NextStep>
  );
}

function AnswerForm({ id, followUp, onAnswered }: { id: number; followUp: boolean; onAnswered: () => void }) {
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
      onAnswered();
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
      <h2>{followUp ? t.journey.followUpTitle : t.journey.answerTitle}</h2>
      {followUp && <p className="meta">{t.journey.followUpHint}</p>}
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
  const { t } = useI18n();
  // Past times are of no use here; ask only for what is still ahead.
  const [from] = useState(() => new Date().toISOString());
  const slots = useQuery({ queryKey: keys.mySlots, queryFn: () => slotsApi.mine(from), retry: false });
  return (
    <div className="page">
      <DoctorNav />
      <PageHeader title={t.doctor.slotsTitle} />
      <div className="split">
        <DoctorState query={slots} empty={(list) => list.length === 0 && <Empty>{t.doctor.slotsEmpty}</Empty>}>
          {(list) => (
            <div className="stack">
              {byDay(list).map(([day, items]) => (
                <SlotDay key={day} day={day} slots={items} />
              ))}
            </div>
          )}
        </DoctorState>
        <aside className="panel">
          <SlotForm />
        </aside>
      </div>
    </div>
  );
}

/** Slots grouped by local calendar day, in time order. */
function byDay(slots: SlotDto[]): [string, SlotDto[]][] {
  const days = new Map<string, SlotDto[]>();
  for (const s of [...slots].sort((a, b) => a.startsAt.localeCompare(b.startsAt))) {
    const d = new Date(s.startsAt);
    const key = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;
    days.set(key, [...(days.get(key) ?? []), s]);
  }
  return [...days.entries()];
}

function SlotDay({ day, slots }: { day: string; slots: SlotDto[] }) {
  const { t, date, time } = useI18n();
  const queryClient = useQueryClient();
  const errorToast = useErrorToast();
  const remove = useMutation({
    mutationFn: slotsApi.remove,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.mySlots }),
    onError: errorToast,
  });
  const [today] = useState(() => new Date());
  const tomorrow = new Date(today.getTime() + 86_400_000);
  const same = (d: Date) => d.toDateString() === new Date(`${day}T00:00:00`).toDateString();
  const label = same(today) ? t.journey.today : same(tomorrow) ? t.journey.tomorrow : date(day);
  const booked = slots.filter((s) => s.isBooked).length;
  return (
    <Section title={label} actions={<span className="meta">{t.journey.freeCount(slots.length - booked, booked)}</span>}>
      <ul className="rows">
        {slots.map((s) => (
          <li key={s.id} className={`rows__item rows__item--static${s.isBooked ? " rows__item--turn" : ""}`}>
            <span className="rows__main">
              <strong>{time(s.startsAt)}</strong>
              <span className="meta">
                {t.slots.duration(Math.round((new Date(s.endsAt).getTime() - new Date(s.startsAt).getTime()) / 60_000))}
              </span>
            </span>
            <span className="rows__side">
              {s.isBooked ? (
                <>
                  <Chip tone="signal">{t.doctor.slotBooked}</Chip>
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
    </Section>
  );
}

const REPEATS = [1, 2, 4, 8];
const WEEK = 7 * 86_400_000;

/** One time, or the same time every week for a few weeks: each is its own slot in the API. */
function SlotForm() {
  const { t } = useI18n();
  const queryClient = useQueryClient();
  const toast = useToast();
  const [startsAt, setStartsAt] = useState("");
  const [duration, setDuration] = useState(30);
  const [weeks, setWeeks] = useState(1);
  const [past, setPast] = useState(false);
  const create = useMutation({
    mutationFn: async () => {
      const first = new Date(startsAt).getTime();
      for (let w = 0; w < weeks; w++) await slotsApi.create(new Date(first + w * WEEK).toISOString(), duration);
    },
    onSuccess: () => {
      toast(t.journey.created(weeks));
      setStartsAt("");
    },
    // Some may have been added before a failure, so refresh either way.
    onSettled: () => queryClient.invalidateQueries({ queryKey: keys.mySlots }),
  });
  return (
    <form
      className="stack"
      onSubmit={(e) => {
        e.preventDefault();
        const tooEarly = new Date(startsAt).getTime() <= Date.now();
        setPast(tooEarly);
        if (!tooEarly) create.mutate();
      }}
    >
      <h2>{t.doctor.addSlot}</h2>
      <Field label={t.doctor.startsAt} error={past ? t.journey.pastError : fieldError(create.error, "startsAt")}>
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
      <Field label={t.journey.repeat}>
        <Select value={weeks} onChange={(e) => setWeeks(Number(e.target.value))}>
          {REPEATS.map((w) => (
            <option key={w} value={w}>
              {w === 1 ? t.journey.repeatOnce : t.journey.repeatWeeks(w)}
            </option>
          ))}
        </Select>
      </Field>
      <ErrorNotice error={create.error} />
      <Button type="submit" variant="primary" busy={create.isPending} disabled={!startsAt}>
        {t.doctor.addSlot}
      </Button>
    </form>
  );
}
