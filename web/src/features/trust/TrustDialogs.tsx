// Reporting (BE1-08) and general ratings (BE1-07). Both open a small dialog from a quiet button.
import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { Flag, Star } from "@phosphor-icons/react";
import { trustApi } from "@/api/account";
import type { ReportTargetType } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Field, Stars, Textarea } from "@/ui/controls";
import { Dialog } from "@/ui/Dialog";
import { ErrorNotice, fieldError, useToast } from "@/ui/feedback";

export function ReportButton({
  targetType,
  targetId,
  label,
}: {
  targetType: ReportTargetType;
  targetId: string;
  label?: string;
}) {
  const { t } = useI18n();
  const toast = useToast();
  const [open, setOpen] = useState(false);
  const [reason, setReason] = useState("");
  const send = useMutation({
    mutationFn: () => trustApi.report(targetType, targetId, reason.trim()),
    onSuccess: () => {
      toast(t.trust.reportSent);
      setOpen(false);
      setReason("");
    },
  });
  const title = label ?? t.trust.reportTitle;
  return (
    <>
      <Button variant="quiet" icon={<Flag size={20} aria-hidden="true" />} onClick={() => setOpen(true)}>
        {title}
      </Button>
      <Dialog open={open} onClose={() => setOpen(false)} title={title}>
        <form
          className="stack"
          onSubmit={(e) => {
            e.preventDefault();
            send.mutate();
          }}
        >
          <Field label={t.trust.reason} error={fieldError(send.error, "reason")}>
            <Textarea
              rows={4}
              maxLength={1000}
              required
              placeholder={t.trust.reasonPlaceholder}
              value={reason}
              onChange={(e) => setReason(e.target.value)}
            />
          </Field>
          <ErrorNotice error={send.error} />
          <div className="row row--end">
            <Button onClick={() => setOpen(false)}>{t.common.cancel}</Button>
            <Button type="submit" variant="danger" busy={send.isPending} disabled={!reason.trim()}>
              {t.common.send}
            </Button>
          </div>
        </form>
      </Dialog>
    </>
  );
}

/** A 1 to 5 rating of another user. The API allows one general rating per pair. */
export function RateButton({ userId, name }: { userId: string; name: string }) {
  const { t } = useI18n();
  const toast = useToast();
  const [open, setOpen] = useState(false);
  const [rating, setRating] = useState(0);
  const send = useMutation({
    mutationFn: () => trustApi.review(userId, rating),
    onSuccess: () => {
      toast(t.trust.rated);
      setOpen(false);
    },
  });
  return (
    <>
      <Button variant="quiet" icon={<Star size={20} aria-hidden="true" />} onClick={() => setOpen(true)}>
        {t.requests.rate}
      </Button>
      <Dialog open={open} onClose={() => setOpen(false)} title={t.trust.rateTitle}>
        <form
          className="stack"
          onSubmit={(e) => {
            e.preventDefault();
            send.mutate();
          }}
        >
          <Stars value={rating} onChange={setRating} label={name} starLabel={t.trust.stars} />
          <ErrorNotice error={send.error} />
          <div className="row row--end">
            <Button onClick={() => setOpen(false)}>{t.common.cancel}</Button>
            <Button type="submit" variant="primary" busy={send.isPending} disabled={rating === 0}>
              {t.common.send}
            </Button>
          </div>
        </form>
      </Dialog>
    </>
  );
}
