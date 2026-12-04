import { useState } from "react";
import { Link } from "react-router";
import { useQuery } from "@tanstack/react-query";
import { listingsApi } from "@/api/donations";
import { keys } from "@/api/keys";
import type { ListingStatus } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Field, LinkButton, Select } from "@/ui/controls";
import { Empty, QueryState } from "@/ui/feedback";
import { PageHeader } from "@/ui/layout";
import { DonationsNav, Expiry, ListingStatusChip, Place } from "./shared";

const STATUSES: ListingStatus[] = [
  "Available",
  "Requested",
  "Reserved",
  "AwaitingVerification",
  "Paused",
  "Completed",
  "Cancelled",
  "Expired",
];

/** The donor's own listings (BE2-04) and their impact counter (BE2-15). */
export function MyListingsPage() {
  const { t } = useI18n();
  const [status, setStatus] = useState<ListingStatus | "">("");
  const impact = useQuery({ queryKey: keys.donorImpact, queryFn: listingsApi.impact });
  const listings = useQuery({
    queryKey: [...keys.myListings, status],
    queryFn: () => listingsApi.mine(status || undefined),
  });

  return (
    <div className="page">
      <DonationsNav />
      <PageHeader
        title={t.listings.mineTitle}
        lead={
          impact.data && impact.data.total > 0
            ? t.listings.impact(impact.data.completed, impact.data.active, impact.data.total)
            : undefined
        }
        actions={
          <LinkButton to="/listings/new" variant="primary">
            {t.listings.donate}
          </LinkButton>
        }
      />
      <div className="filters filters--inline">
        <Field label={t.admin.status}>
          <Select value={status} onChange={(e) => setStatus(e.target.value as ListingStatus | "")}>
            <option value="">{t.common.all}</option>
            {STATUSES.map((s) => (
              <option key={s} value={s}>
                {t.enums.listingStatus[s]}
              </option>
            ))}
          </Select>
        </Field>
      </div>
      <QueryState query={listings} empty={(list) => list.length === 0 && <Empty>{t.listings.mineEmpty}</Empty>}>
        {(list) => (
          <ul className="rows">
            {list.map((l) => (
              <li key={l.id} className="rows__item">
                <Link to={`/listings/${l.id}`} className="rows__link">
                  <span className="rows__main">
                    <strong>
                      <bdi>{l.itemName}</bdi>
                    </strong>
                    <Place district={l.district} governorate={l.governorate} />
                  </span>
                  <span className="rows__side">
                    <ListingStatusChip status={l.status} />
                    <Expiry date={l.expiryDate} />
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
