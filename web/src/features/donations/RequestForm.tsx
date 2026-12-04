import { useState } from "react";
import { useNavigate } from "react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { catalogApi, requestsApi } from "@/api/donations";
import { keys } from "@/api/keys";
import type { PublicListingDto } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Field, Input, Textarea } from "@/ui/controls";
import { ErrorNotice, Notice, fieldError, useToast } from "@/ui/feedback";
import { DependentSelect, FilePicker } from "@/ui/pickers";

/** Request a listing (BE2-08). A prescription photo is required when the medicine's category needs one (FR-020). */
export function RequestForm({ listing }: { listing: PublicListingDto }) {
  const { t } = useI18n();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const toast = useToast();
  const [quantity, setQuantity] = useState(1);
  const [message, setMessage] = useState("");
  const [dependentId, setDependentId] = useState<number | null>(null);
  const [prescription, setPrescription] = useState<File | null>(null);

  const medicine = useQuery({
    queryKey: keys.medicine(listing.medicineId ?? 0),
    queryFn: () => catalogApi.medicine(listing.medicineId!),
    enabled: listing.medicineId != null,
  });
  const needsPrescription = medicine.data?.requiresPrescription ?? false;

  const send = useMutation({
    mutationFn: () => requestsApi.create(listing.id, { quantity, message: message.trim(), dependentId, prescription }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: keys.myRequests });
      queryClient.invalidateQueries({ queryKey: keys.listings });
      toast(t.requests.sent);
      navigate("/requests");
    },
  });

  return (
    <form
      className="stack"
      noValidate
      onSubmit={(e) => {
        e.preventDefault();
        send.mutate();
      }}
    >
      <h2>{t.requests.requestTitle}</h2>
      <Field
        label={t.requests.quantity}
        hint={t.forms.between(1, listing.quantity)}
        error={fieldError(send.error, "quantity")}
      >
        <Input
          type="number"
          inputMode="numeric"
          min={1}
          max={listing.quantity}
          value={quantity}
          onChange={(e) => setQuantity(Math.max(1, Math.min(listing.quantity, Number(e.target.value) || 1)))}
        />
      </Field>
      <Field label={t.requests.forWhom}>
        <DependentSelect value={dependentId} onChange={setDependentId} selfLabel={t.requests.forMe} />
      </Field>
      <Field label={t.requests.message} optional={t.common.optional} error={fieldError(send.error, "message")}>
        <Textarea
          rows={3}
          maxLength={1000}
          placeholder={t.requests.messagePlaceholder}
          value={message}
          onChange={(e) => setMessage(e.target.value)}
        />
      </Field>
      {needsPrescription && (
        <div className="stack stack--tight">
          <Notice>{t.requests.prescriptionRequired}</Notice>
          <FilePicker
            label={t.requests.prescription}
            accept="image/jpeg,image/png,image/webp"
            onFile={setPrescription}
            file={prescription}
          />
        </div>
      )}
      <ErrorNotice error={send.error} />
      <Button type="submit" variant="primary" busy={send.isPending} disabled={needsPrescription && !prescription}>
        {t.requests.submit}
      </Button>
      <p className="hint">{t.requests.limits}</p>
    </form>
  );
}
