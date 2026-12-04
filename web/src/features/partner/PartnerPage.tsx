// The partner pharmacy (BE2-12): medicines on their way through it. It marks a medicine as received and checked,
// then completes the handover with the seeker's code.
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ApiError } from "@/api/client";
import { partnerApi } from "@/api/donations";
import { keys } from "@/api/keys";
import type { PartnerHandoverDto } from "@/api/types";
import { useAuth } from "@/auth/useSession";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, LinkButton } from "@/ui/controls";
import { Empty, Notice, QueryState, useErrorToast, useToast } from "@/ui/feedback";
import { PageHeader } from "@/ui/layout";
import { ConfirmCode } from "@/features/donations/IncomingRequestsPage";
import { Expiry, ListingStatusChip } from "@/features/donations/shared";
import { partnerNumber } from "./partnerNumber";

export function PartnerPage() {
  const { t } = useI18n();
  const { session } = useAuth();
  const handovers = useQuery({ queryKey: keys.partnerHandovers, queryFn: partnerApi.handovers, retry: false });
  const number = session ? partnerNumber.get(session.userId) : null;

  return (
    <div className="page">
      <PageHeader title={t.partner.title} lead={t.partner.lead} />
      {number != null && (
        <Notice tone="signal" title={t.partner.yourNumber}>
          <p className="code code--inline" dir="ltr">
            {number}
          </p>
        </Notice>
      )}
      {handovers.error instanceof ApiError && handovers.error.status === 403 ? (
        <Empty action={<LinkButton to="/account">{t.doctor.toAccount}</LinkButton>}>{t.partner.notPartner}</Empty>
      ) : (
        <QueryState query={handovers} empty={(list) => list.length === 0 && <Empty>{t.partner.empty}</Empty>}>
          {(list) => (
            <ul className="list">
              {list.map((h) => (
                <Handover key={h.requestId} handover={h} />
              ))}
            </ul>
          )}
        </QueryState>
      )}
    </div>
  );
}

function Handover({ handover }: { handover: PartnerHandoverDto }) {
  const { t } = useI18n();
  const queryClient = useQueryClient();
  const toast = useToast();
  const errorToast = useErrorToast();
  const received = useMutation({
    mutationFn: () => partnerApi.received(handover.listingId),
    onSuccess: () => {
      toast(t.partner.receivedDone);
      queryClient.invalidateQueries({ queryKey: keys.partnerHandovers });
    },
    onError: errorToast,
  });
  return (
    <li className="card stack stack--tight">
      <div className="row row--between">
        <strong>
          <bdi>{handover.itemName}</bdi>
        </strong>
        <ListingStatusChip status={handover.status} />
      </div>
      <p className="meta meta--split">
        <span>
          {t.listings.quantity}: <bdi>{handover.quantity}</bdi>
        </span>
        <span>
          {t.partner.seeker}: <bdi>{handover.seekerName}</bdi>
        </span>
      </p>
      <Expiry date={handover.expiryDate} />
      {handover.status === "Reserved" && (
        <div className="row">
          <Button busy={received.isPending} onClick={() => received.mutate()}>
            {t.partner.received}
          </Button>
        </div>
      )}
      {handover.status === "AwaitingVerification" && (
        <ConfirmCode requestId={handover.requestId} listingId={handover.listingId} />
      )}
    </li>
  );
}
