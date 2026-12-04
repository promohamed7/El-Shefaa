// /listings/:id/requests: the donor reviews who asked (BE2-08, 09), opens prescriptions, and confirms the handover
// code for in-person and pickup handovers (BE2-12).
import { useState } from "react";
import { useParams } from "react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { listingsApi, requestsApi } from "@/api/donations";
import { keys } from "@/api/keys";
import type { IncomingRequestDto, ListingDto } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Field, Input, LinkButton } from "@/ui/controls";
import { ConfirmButton } from "@/ui/Dialog";
import {
  Empty,
  ErrorNotice,
  Notice,
  QueryState,
  SkeletonList,
  fieldError,
  useErrorToast,
  useToast,
} from "@/ui/feedback";
import { PageHeader } from "@/ui/layout";
import { usePrivateFile } from "@/ui/usePrivateFile";
import { DonationsNav, ListingRoute, RequestStatusChip } from "./shared";

export function IncomingRequestsPage() {
  const id = Number(useParams().id);
  const { t } = useI18n();
  const listing = useQuery({ queryKey: keys.myListing(id), queryFn: () => listingsApi.getMine(id) });
  const requests = useQuery({ queryKey: keys.incoming(id), queryFn: () => requestsApi.forListing(id) });

  if (listing.isPending)
    return (
      <div className="page">
        <SkeletonList count={2} />
      </div>
    );
  if (!listing.data)
    return (
      <div className="page">
        <ErrorNotice error={listing.error} onRetry={() => listing.refetch()} />
      </div>
    );
  const l = listing.data;
  const accepted = requests.data?.find((r) => r.status === "Accepted");

  return (
    <div className="page">
      <DonationsNav />
      <PageHeader
        back={
          <LinkButton variant="quiet" to={`/listings/${id}`}>
            {t.common.back}
          </LinkButton>
        }
        title={t.requests.incomingTitle}
        lead={<bdi>{l.itemName}</bdi>}
      />
      <ListingRoute status={l.status} method={l.handoverMethod} />
      {accepted && <AcceptedPanel listing={l} request={accepted} />}
      <QueryState query={requests} empty={(list) => list.length === 0 && <Empty>{t.requests.incomingEmpty}</Empty>}>
        {(list) => (
          <ul className="list">
            {list.map((r) => (
              <IncomingRequest key={r.id} listing={l} request={r} />
            ))}
          </ul>
        )}
      </QueryState>
    </div>
  );
}

function IncomingRequest({ listing, request }: { listing: ListingDto; request: IncomingRequestDto }) {
  const { t, ago } = useI18n();
  const queryClient = useQueryClient();
  const toast = useToast();
  const errorToast = useErrorToast();
  const refresh = () => {
    queryClient.invalidateQueries({ queryKey: keys.incoming(listing.id) });
    queryClient.invalidateQueries({ queryKey: keys.listings });
  };
  const accept = useMutation({
    mutationFn: () => requestsApi.accept(request.id),
    onSuccess: () => {
      refresh();
      queryClient.invalidateQueries({ queryKey: keys.threads });
      toast(t.requests.accepted);
    },
    onError: errorToast,
  });
  const decline = useMutation({
    mutationFn: () => requestsApi.decline(request.id),
    onSuccess: refresh,
    onError: errorToast,
  });
  const prescription = usePrivateFile();
  const prescriptionPath = requestsApi.prescriptionPath(request.id);
  const pending = request.status === "Pending";
  const canDecide = pending && (listing.status === "Available" || listing.status === "Requested");

  return (
    <li className="card stack stack--tight">
      <div className="row row--between">
        <strong>
          <bdi>{request.seekerName}</bdi>
        </strong>
        <RequestStatusChip status={request.status} />
      </div>
      <p className="meta meta--split">
        <span>
          {t.listings.quantity}: <bdi>{request.quantity}</bdi>
        </span>
        <span>
          {t.requests.trust}: <bdi>{request.seekerTrustScore.toFixed(1)}</bdi>
        </span>
        {request.dependentName && <span>{t.requests.forDependent(request.dependentName)}</span>}
        <span>{ago(request.createdAt)}</span>
      </p>
      {request.message && (
        <p className="quote">
          <bdi>{request.message}</bdi>
        </p>
      )}
      <div className="row">
        {request.hasPrescription && (
          <Button
            variant="quiet"
            busy={prescription.busyPath === prescriptionPath}
            onClick={() => prescription.open(prescriptionPath)}
          >
            {t.requests.viewPrescription}
          </Button>
        )}
        {canDecide && (
          <>
            <ConfirmButton
              label={t.requests.accept}
              question={t.requests.acceptConfirm}
              busy={accept.isPending}
              onConfirm={() => accept.mutateAsync().catch(() => undefined)}
            />
            <Button variant="quiet" busy={decline.isPending} onClick={() => decline.mutate()}>
              {t.requests.decline}
            </Button>
          </>
        )}
      </div>
    </li>
  );
}

/** After accepting: the chat, and for in-person or pickup handovers the code the seeker shows. */
function AcceptedPanel({ listing, request }: { listing: ListingDto; request: IncomingRequestDto }) {
  const { t } = useI18n();
  const handover = useQuery({ queryKey: keys.handover(request.id), queryFn: () => requestsApi.handover(request.id) });
  const viaPharmacy = listing.handoverMethod === "PartnerPharmacy";
  const open = listing.status === "Reserved";

  return (
    <section className="panel stack" aria-labelledby="handover-title">
      <div className="row row--between">
        <h2 id="handover-title">{t.requests.handoverTitle}</h2>
        {handover.data && (
          <LinkButton to={`/chat/${handover.data.chatThreadId}`} variant="quiet">
            {t.requests.openChat}
          </LinkButton>
        )}
      </div>
      <p>
        <bdi>{request.seekerName}</bdi>
        {t.common.sep}
        {t.enums.handover[listing.handoverMethod]}
      </p>
      {viaPharmacy ? (
        <Notice>{t.requests.pharmacyNote}</Notice>
      ) : (
        open && <ConfirmCode requestId={request.id} listingId={listing.id} primary />
      )}
    </section>
  );
}

/** The donor or pharmacy types the 4-digit code the seeker shows. Five wrong codes lock the handover. */
export function ConfirmCode({
  requestId,
  listingId,
  primary,
  onDone,
}: {
  requestId: number;
  listingId: number;
  primary?: boolean;
  onDone?: () => void;
}) {
  const { t } = useI18n();
  const queryClient = useQueryClient();
  const toast = useToast();
  const [code, setCode] = useState("");
  const confirm = useMutation({
    mutationFn: () => requestsApi.confirmHandover(requestId, code),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: keys.listings });
      queryClient.invalidateQueries({ queryKey: keys.incoming(listingId) });
      queryClient.invalidateQueries({ queryKey: keys.partnerHandovers });
      toast(t.requests.confirmed);
      setCode("");
      onDone?.();
    },
  });
  return (
    <form
      className="stack stack--tight"
      onSubmit={(e) => {
        e.preventDefault();
        confirm.mutate();
      }}
    >
      <h3>{t.requests.confirmTitle}</h3>
      <p className="meta">{t.requests.confirmLead}</p>
      <div className="row row--end-align">
        <Field label={t.requests.code} hint={t.requests.lockedNote} error={fieldError(confirm.error, "code")}>
          <Input
            className="input--code"
            inputMode="numeric"
            autoComplete="one-time-code"
            dir="ltr"
            maxLength={4}
            value={code}
            onChange={(e) => setCode(e.target.value.replace(/\D/g, ""))}
          />
        </Field>
        <Button
          type="submit"
          variant={primary ? "primary" : "default"}
          busy={confirm.isPending}
          disabled={code.length !== 4}
        >
          {t.requests.confirm}
        </Button>
      </div>
      <ErrorNotice error={confirm.error} />
    </form>
  );
}
