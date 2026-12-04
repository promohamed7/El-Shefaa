// Verified doctors (BE3-04) and their open slots, with booking (BE3-05).
import { useState } from "react";
import { Link, useLocation, useNavigate, useParams, useSearchParams } from "react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { SealCheck } from "@phosphor-icons/react";
import { doctorsApi, slotsApi } from "@/api/care";
import { keys } from "@/api/keys";
import type { AvailableSlotDto, DoctorProfileDto } from "@/api/types";
import { useAuth } from "@/auth/useSession";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Field, Input, LinkButton, Textarea } from "@/ui/controls";
import { Dialog } from "@/ui/Dialog";
import {
  EmergencyNotice,
  Empty,
  ErrorNotice,
  Notice,
  QueryState,
  SkeletonList,
  fieldError,
  useToast,
} from "@/ui/feedback";
import { PageHeader, Section } from "@/ui/layout";
import { DependentSelect, SpecialtySelect } from "@/ui/pickers";
import { ReportButton } from "@/features/trust/TrustDialogs";
import { clearDraft, readDraft } from "./draft";
import { CareNav, DisclaimerCheck } from "./shared";

function DoctorStats({ doctor }: { doctor: DoctorProfileDto }) {
  const { t } = useI18n();
  return (
    <p className="meta meta--split">
      {doctor.experienceYears != null && <span>{t.doctors.experience(doctor.experienceYears)}</span>}
      <span>
        {doctor.averageRating != null
          ? t.doctors.rating(doctor.averageRating, doctor.ratingsCount)
          : t.doctors.noRating}
      </span>
      <span>{t.doctors.answered(doctor.answeredCount)}</span>
    </p>
  );
}

export function DoctorsPage() {
  const { t, specialty: name } = useI18n();
  const { session } = useAuth();
  const [specialty, setSpecialty] = useState("");
  const doctors = useQuery({
    queryKey: keys.doctors(specialty || undefined),
    queryFn: () => doctorsApi.list(specialty || undefined),
  });
  return (
    <div className="page">
      {session && <CareNav />}
      <PageHeader title={t.doctors.title} lead={t.doctors.lead} />
      <div className="filters filters--inline">
        <Field label={t.consultations.specialty}>
          <SpecialtySelect allowAll value={specialty} onChange={setSpecialty} />
        </Field>
      </div>
      <QueryState query={doctors} empty={(list) => list.length === 0 && <Empty>{t.doctors.empty}</Empty>}>
        {(list) => (
          <ul className="rows">
            {list.map((d) => (
              <li key={d.userId} className="rows__item">
                <Link to={`/doctors/${encodeURIComponent(d.userId)}`} className="rows__link">
                  <span className="rows__main">
                    <strong className="row row--tight">
                      <bdi>{d.name}</bdi>
                      {d.isVerified && (
                        <SealCheck size={20} weight="fill" className="verified" aria-label={t.doctors.verified} />
                      )}
                    </strong>
                    <span className="meta">{name(d.specialty)}</span>
                  </span>
                  <span className="rows__side">
                    <DoctorStats doctor={d} />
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

export function DoctorPage() {
  const userId = useParams().userId ?? "";
  const { t, specialty } = useI18n();
  const { session } = useAuth();
  const doctor = useQuery({ queryKey: keys.doctor(userId), queryFn: () => doctorsApi.profile(userId) });
  const slots = useQuery({
    queryKey: keys.slots({ doctorId: userId }),
    queryFn: () => slotsApi.available({ doctorId: userId }),
  });

  if (doctor.isPending)
    return (
      <div className="page">
        <SkeletonList count={1} />
      </div>
    );
  if (!doctor.data)
    return (
      <div className="page">
        <ErrorNotice error={doctor.error} onRetry={() => doctor.refetch()} />
      </div>
    );
  const d = doctor.data;

  return (
    <div className="page">
      {session && <CareNav />}
      <PageHeader
        back={
          <LinkButton variant="quiet" to="/doctors">
            {t.common.back}
          </LinkButton>
        }
        title={<bdi>{d.name}</bdi>}
        lead={
          <span className="row row--tight">
            {d.isVerified && <SealCheck size={20} weight="fill" className="verified" aria-hidden="true" />}
            <span>{specialty(d.specialty)}</span>
          </span>
        }
        actions={
          session &&
          session.userId !== d.userId && <ReportButton targetType="User" targetId={d.userId} label={t.doctors.report} />
        }
      />
      <DoctorStats doctor={d} />
      <Section title={t.doctors.slots}>
        <QueryState query={slots} empty={(list) => list.length === 0 && <p className="meta">{t.doctors.noSlots}</p>}>
          {(list) => <SlotList slots={list} />}
        </QueryState>
      </Section>
    </div>
  );
}

export function SlotsPage() {
  const { t } = useI18n();
  const { session } = useAuth();
  const [params, setParams] = useSearchParams();
  const specialty = params.get("specialty") ?? "";
  const filter = { specialty: specialty || undefined };
  const slots = useQuery({ queryKey: keys.slots(filter), queryFn: () => slotsApi.available(filter) });
  return (
    <div className="page">
      {session && <CareNav />}
      <PageHeader title={t.slots.title} />
      <div className="filters filters--inline">
        <Field label={t.consultations.specialty}>
          <SpecialtySelect
            allowAll
            value={specialty}
            onChange={(v) => setParams(v ? { specialty: v } : {}, { replace: true })}
          />
        </Field>
      </div>
      <QueryState
        query={slots}
        empty={(list) =>
          list.length === 0 && (
            <Empty action={session && <LinkButton to="/care/ask">{t.consultations.newTitle}</LinkButton>}>
              {t.slots.empty}
            </Empty>
          )
        }
      >
        {(list) => <SlotList slots={list} showDoctor />}
      </QueryState>
    </div>
  );
}

function minutes(s: { startsAt: string; endsAt: string }) {
  return Math.round((new Date(s.endsAt).getTime() - new Date(s.startsAt).getTime()) / 60_000);
}

function SlotList({ slots, showDoctor }: { slots: AvailableSlotDto[]; showDoctor?: boolean }) {
  const { t, dateTime, specialty } = useI18n();
  const { session } = useAuth();
  const location = useLocation();
  const [booking, setBooking] = useState<AvailableSlotDto | null>(null);
  return (
    <>
      <ul className="rows">
        {slots.map((s) => (
          <li key={s.id} className="rows__item rows__item--static">
            <span className="rows__main">
              <strong>{dateTime(s.startsAt)}</strong>
              <span className="meta">
                {t.slots.duration(minutes(s))}
                {showDoctor && (
                  <>
                    {t.common.sep}
                    <Link to={`/doctors/${encodeURIComponent(s.doctorId)}`}>
                      <bdi>{s.doctorName}</bdi>
                    </Link>
                    {t.common.sep}
                    {specialty(s.specialty)}
                  </>
                )}
              </span>
            </span>
            <span className="rows__side">
              {session ? (
                session.userId !== s.doctorId && <Button onClick={() => setBooking(s)}>{t.slots.book}</Button>
              ) : (
                <LinkButton to={`/login?next=${encodeURIComponent(location.pathname + location.search)}`}>
                  {t.slots.book}
                </LinkButton>
              )}
            </span>
          </li>
        ))}
      </ul>
      {booking && <BookDialog slot={booking} onClose={() => setBooking(null)} />}
    </>
  );
}

function BookDialog({ slot, onClose }: { slot: AvailableSlotDto; onClose: () => void }) {
  const { t, dateTime } = useI18n();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const toast = useToast();
  const [draft] = useState(readDraft);
  const [title, setTitle] = useState(draft?.title ?? "");
  const [symptoms, setSymptoms] = useState(draft?.symptoms ?? "");
  const [dependentId, setDependentId] = useState<number | null>(null);
  const [accepted, setAccepted] = useState(false);
  const book = useMutation({
    mutationFn: () =>
      slotsApi.book(slot.id, {
        title: title.trim(),
        symptoms: symptoms.trim(),
        dependentId,
        acceptDisclaimer: accepted,
      }),
    onSuccess: (result) => {
      clearDraft();
      queryClient.invalidateQueries({ queryKey: ["care"] });
      queryClient.invalidateQueries({ queryKey: keys.threads });
      if (!result.isEmergency) {
        toast(t.slots.booked);
        navigate(`/consultations/${result.consultationId}`);
      }
    },
    onError: (e) => {
      // Someone else took the slot: refresh the list so it disappears.
      if ((e as { status?: number }).status === 409) queryClient.invalidateQueries({ queryKey: ["care", "slots"] });
    },
  });
  const err = book.error;
  const taken = (err as { status?: number } | null)?.status === 409;

  return (
    <Dialog open onClose={onClose} title={t.slots.bookTitle}>
      {book.data?.isEmergency ? (
        <div className="stack">
          <EmergencyNotice />
          <LinkButton to={`/consultations/${book.data.consultationId}`}>{t.consultations.openSaved}</LinkButton>
        </div>
      ) : (
        <form
          className="stack"
          noValidate
          onSubmit={(e) => {
            e.preventDefault();
            book.mutate();
          }}
        >
          <p className="meta">
            <bdi>{slot.doctorName}</bdi>
            {t.common.sep}
            {dateTime(slot.startsAt)}
          </p>
          {draft && <Notice>{t.journey.draftNote}</Notice>}
          <Field label={t.consultations.title} error={fieldError(err, "title")}>
            <Input
              maxLength={200}
              placeholder={t.consultations.titlePlaceholder}
              value={title}
              onChange={(e) => setTitle(e.target.value)}
            />
          </Field>
          <Field label={t.consultations.symptoms} error={fieldError(err, "symptoms")}>
            <Textarea rows={4} maxLength={4000} value={symptoms} onChange={(e) => setSymptoms(e.target.value)} />
          </Field>
          <Field label={t.consultations.forWhom}>
            <DependentSelect value={dependentId} onChange={setDependentId} selfLabel={t.requests.forMe} />
          </Field>
          <DisclaimerCheck checked={accepted} onChange={setAccepted} error={fieldError(err, "acceptDisclaimer")} />
          {!taken && <ErrorNotice error={err} />}
          {taken && (
            <p className="error" role="alert">
              {t.slots.taken}
            </p>
          )}
          <div className="row row--end">
            <Button onClick={onClose}>{t.common.cancel}</Button>
            <Button type="submit" variant="primary" busy={book.isPending} disabled={!accepted || taken}>
              {t.slots.book}
            </Button>
          </div>
        </form>
      )}
    </Dialog>
  );
}
