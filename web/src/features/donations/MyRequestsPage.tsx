// The seeker's side of a donation (BE2-08, 12): their requests, and once accepted, the code, place and chat.
import { useState } from "react";
import { Link, useParams } from "react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { requestsApi } from "@/api/donations";
import { keys } from "@/api/keys";
import type { RequestDto, RequestStatus } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Field, LinkButton, Select } from "@/ui/controls";
import { ConfirmButton } from "@/ui/Dialog";
import { Empty, ErrorNotice, Notice, QueryState, SkeletonList, useErrorToast } from "@/ui/feedback";
import { Facts, PageHeader } from "@/ui/layout";
import { RouteTrack } from "@/ui/RouteTrack";
import { BrandSymbol } from "@/ui/brand";
import { DonationsNav, RequestStatusChip } from "./shared";

const STATUSES: RequestStatus[] = ["Pending", "Accepted", "Declined", "Withdrawn"];

export function MyRequestsPage() {
  const { t, ago } = useI18n();
  const [status, setStatus] = useState<RequestStatus | "">("");
  const requests = useQuery({
    queryKey: [...keys.myRequests, status],
    queryFn: () => requestsApi.mine(status || undefined),
  });

  return (
    <div className="page">
      <DonationsNav />
      <PageHeader title={t.requests.title} />
      <div className="filters filters--inline">
        <Field label={t.admin.status}>
          <Select value={status} onChange={(e) => setStatus(e.target.value as RequestStatus | "")}>
            <option value="">{t.common.all}</option>
            {STATUSES.map((s) => (
              <option key={s} value={s}>
                {t.enums.requestStatus[s]}
              </option>
            ))}
          </Select>
        </Field>
      </div>
      <QueryState
        query={requests}
        empty={(list) =>
          list.length === 0 && (
            <Empty action={<LinkButton to="/listings">{t.listings.browseTitle}</LinkButton>}>{t.requests.empty}</Empty>
          )
        }
      >
        {(list) => (
          <ul className="rows">
            {list.map((r) => (
              <li key={r.id} className="rows__item">
                <Link to={`/requests/${r.id}`} className="rows__link">
                  <span className="rows__main">
                    <strong>
                      <bdi>{r.itemName}</bdi>
                    </strong>
                    <span className="meta">
                      {t.listings.quantity}: <bdi>{r.quantity}</bdi>
                      {t.common.sep}
                      {ago(r.createdAt)}
                    </span>
                  </span>
                  <span className="rows__side">
                    <RequestStatusChip status={r.status} />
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

/** /requests/:id, the target of the "request accepted" and "request declined" notifications. */
export function RequestPage() {
  const id = Number(useParams().id);
  const { t } = useI18n();
  // The API has no single-request read for the seeker; the full list is small (3 pending at most, plus history).
  const requests = useQuery({ queryKey: keys.myRequests, queryFn: () => requestsApi.mine() });
  const request = requests.data?.find((r) => r.id === id);

  let body;
  if (requests.isPending) body = <SkeletonList count={1} />;
  else if (requests.error) body = <ErrorNotice error={requests.error} onRetry={() => requests.refetch()} />;
  else if (!request)
    body = <Empty action={<LinkButton to="/requests">{t.requests.title}</LinkButton>}>{t.errors[404]}</Empty>;
  else body = <RequestDetail request={request} />;

  return (
    <div className="page">
      <DonationsNav />
      {body}
    </div>
  );
}

function RequestDetail({ request }: { request: RequestDto }) {
  const { t, dateTime } = useI18n();
  const queryClient = useQueryClient();
  const errorToast = useErrorToast();
  const withdraw = useMutation({
    mutationFn: () => requestsApi.withdraw(request.id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: keys.myRequests });
      queryClient.invalidateQueries({ queryKey: keys.listings });
    },
    onError: errorToast,
  });
  const stops = [t.requests.routeSent, t.requests.routeAccepted, t.requests.routeReceived];
  const stopped = request.status === "Declined" || request.status === "Withdrawn";

  return (
    <>
      <PageHeader
        back={
          <LinkButton variant="quiet" to="/requests">
            {t.common.back}
          </LinkButton>
        }
        title={<bdi>{request.itemName}</bdi>}
        lead={<RequestStatusChip status={request.status} />}
        actions={
          request.status === "Pending" && (
            <ConfirmButton
              variant="quiet"
              label={t.requests.withdraw}
              question={t.requests.withdrawConfirm}
              busy={withdraw.isPending}
              onConfirm={() => withdraw.mutateAsync().catch(() => undefined)}
            />
          )
        }
      />
      <RouteTrack
        label={t.requests.title}
        stops={stops}
        current={request.status === "Accepted" ? 1 : 0}
        stoppedAt={stopped ? t.enums.requestStatus[request.status] : undefined}
        signal={request.status !== "Accepted"}
      />
      <div className="split">
        <div className="stack">
          <Facts
            items={[
              { label: t.listings.quantity, value: <bdi>{request.quantity}</bdi> },
              { label: t.requests.sentAt, value: dateTime(request.createdAt) },
              ...(request.message ? [{ label: t.requests.message, value: <bdi>{request.message}</bdi> }] : []),
            ]}
          />
          <p>
            <Link to={`/listings/${request.listingId}`}>{t.requests.viewListing}</Link>
          </p>
        </div>
        {request.status === "Accepted" && <Handover requestId={request.id} />}
        {request.status === "Declined" && (
          <Notice action={<LinkButton to="/listings">{t.listings.browseTitle}</LinkButton>}>
            {t.requests.declinedNote}
          </Notice>
        )}
      </div>
    </>
  );
}

function Handover({ requestId }: { requestId: number }) {
  const { t } = useI18n();
  const info = useQuery({ queryKey: keys.handover(requestId), queryFn: () => requestsApi.handover(requestId) });
  if (info.isPending) return <SkeletonList count={1} />;
  if (!info.data) return <ErrorNotice error={info.error} onRetry={() => info.refetch()} />;
  const h = info.data;
  return (
    <aside className="panel stack" aria-labelledby="code-title">
      <h2 id="code-title">{t.requests.codeTitle}</h2>
      {h.code && (
        <p className="code" dir="ltr" aria-label={h.code.split("").join(" ")}>
          {h.code}
        </p>
      )}
      <p className="meta">{t.requests.codeLead}</p>
      <h3>{t.requests.whereTitle}</h3>
      <p className="meta">{t.enums.handover[h.method]}</p>
      {h.location ? (
        <div className="stack stack--tight">
          <p className="place">
            <BrandSymbol name="pin" />
            <bdi>{h.location.description}</bdi>
          </p>
          <a
            className="btn btn--quiet"
            href={`https://www.google.com/maps?q=${h.location.lat},${h.location.lng}`}
            target="_blank"
            rel="noreferrer"
          >
            <span>{t.requests.openMap}</span>
          </a>
        </div>
      ) : (
        <p className="meta">{t.requests.inPersonNote}</p>
      )}
      <LinkButton to={`/chat/${h.chatThreadId}`}>{t.requests.openChat}</LinkButton>
    </aside>
  );
}
