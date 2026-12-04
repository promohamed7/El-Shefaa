// Pieces shared by the patient's and the doctor's consultation pages.
import { useQuery } from "@tanstack/react-query";
import { FileText } from "@phosphor-icons/react";
import { consultationsApi } from "@/api/care";
import { keys } from "@/api/keys";
import type { AnswerDto, AttachmentDto, ConsultationKind, ConsultationStatus } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Check } from "@/ui/controls";
import { Chip, Skeleton, type Tone } from "@/ui/feedback";
import { SubNav } from "@/ui/layout";
import { RouteTrack } from "@/ui/RouteTrack";
import { usePrivateFile } from "@/ui/usePrivateFile";

export function CareNav() {
  const { t } = useI18n();
  return (
    <SubNav
      label={t.nav.care}
      items={[
        { to: "/care", label: t.care.tabs.triage, end: true },
        { to: "/consultations", label: t.care.tabs.mine },
        { to: "/doctors", label: t.care.tabs.doctors },
        { to: "/slots", label: t.care.tabs.slots },
      ]}
    />
  );
}

const TONE: Record<ConsultationStatus, Tone> = {
  Open: "default",
  Answered: "default",
  Closed: "quiet",
  Booked: "default",
  Completed: "quiet",
  Cancelled: "alert",
};

export function ConsultationStatusChip({ status }: { status: ConsultationStatus }) {
  const { t } = useI18n();
  return <Chip tone={TONE[status]}>{t.enums.consultationStatus[status]}</Chip>;
}

/** A question goes asked, answered, closed; a session goes booked, held, completed (or cancelled). */
export function ConsultationRoute({
  kind,
  status,
  signal,
}: {
  kind: ConsultationKind;
  status: ConsultationStatus;
  signal?: boolean;
}) {
  const { t } = useI18n();
  if (kind === "Question") {
    const current = status === "Open" ? 0 : status === "Answered" ? 1 : 2;
    return (
      <RouteTrack
        label={t.consultations.answers}
        stops={t.consultations.routeQuestion}
        current={current}
        signal={signal}
      />
    );
  }
  const cancelled = status === "Cancelled";
  return (
    <RouteTrack
      label={t.consultations.sessionAt}
      stops={t.consultations.routeSession}
      current={status === "Completed" ? 2 : 0}
      stoppedAt={cancelled ? t.enums.consultationStatus.Cancelled : undefined}
      signal={signal}
    />
  );
}

export function Answers({ answers }: { answers: AnswerDto[] }) {
  const { t, dateTime } = useI18n();
  if (answers.length === 0) return <p className="meta">{t.consultations.noAnswers}</p>;
  return (
    <ol className="answers">
      {answers.map((a) => (
        <li key={a.id} className="answer">
          <p className="answer__by">
            <strong>
              <bdi>{a.doctorName}</bdi>
            </strong>
            <time className="meta" dateTime={a.createdAt}>
              {dateTime(a.createdAt)}
            </time>
          </p>
          <p className="answer__text" dir="auto">
            {a.content}
          </p>
        </li>
      ))}
    </ol>
  );
}

/** Private files: fetched with the token and opened from an object URL. */
export function AttachmentList({ attachments }: { attachments: AttachmentDto[] }) {
  const { t, date } = useI18n();
  const file = usePrivateFile();
  if (attachments.length === 0) return null;
  return (
    <ul className="files">
      {attachments.map((a, i) => (
        <li key={a.id}>
          <Button
            variant="quiet"
            icon={<FileText size={20} aria-hidden="true" />}
            busy={file.busyPath === a.url}
            onClick={() => file.open(a.url)}
          >
            {t.consultations.attachmentN(i + 1)}
          </Button>
          <span className="meta">{date(a.uploadedAt)}</span>
        </li>
      ))}
    </ul>
  );
}

/** The medical disclaimer from the API, with the checkbox the API requires before a question or a booking. */
export function DisclaimerCheck({
  checked,
  onChange,
  error,
}: {
  checked: boolean;
  onChange: (v: boolean) => void;
  error?: string | null;
}) {
  const { t, server } = useI18n();
  const disclaimer = useQuery({ queryKey: keys.disclaimer, queryFn: consultationsApi.disclaimer, staleTime: Infinity });
  return (
    <div className="disclaimer">
      <h3>{t.care.disclaimerTitle}</h3>
      {disclaimer.isPending ? (
        <Skeleton lines={2} />
      ) : (
        disclaimer.data && <p className="meta">{server(disclaimer.data.text)}</p>
      )}
      <Check label={t.care.accept} checked={checked} onChange={(e) => onChange(e.target.checked)} required />
      {error && (
        <span className="error" role="alert">
          {error}
        </span>
      )}
    </div>
  );
}
