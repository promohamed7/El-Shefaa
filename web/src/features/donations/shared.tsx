// Pieces shared by the donation pages.
import { useState } from "react";
import { Link } from "react-router";
import { fileUrl } from "@/api/client";
import type { HandoverMethod, ListingStatus, PublicListingDto, RequestStatus } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { BrandSymbol } from "@/ui/brand";
import { Chip, type Tone } from "@/ui/feedback";
import { SubNav } from "@/ui/layout";
import { RouteTrack } from "@/ui/RouteTrack";

export function DonationsNav() {
  const { t } = useI18n();
  return (
    <SubNav
      label={t.nav.donations}
      items={[
        { to: "/listings", label: t.listings.browseTitle, end: true },
        { to: "/listings/mine", label: t.listings.mineTitle },
        { to: "/requests", label: t.requests.title },
        { to: "/needs", label: t.needs.boardTitle },
      ]}
    />
  );
}

const STATUS_TONE: Record<ListingStatus, Tone> = {
  Available: "default",
  Requested: "default",
  Reserved: "default",
  AwaitingVerification: "default",
  Completed: "quiet",
  Cancelled: "quiet",
  Expired: "alert",
  Paused: "quiet",
};

export function ListingStatusChip({ status }: { status: ListingStatus }) {
  const { t } = useI18n();
  return <Chip tone={STATUS_TONE[status]}>{t.enums.listingStatus[status]}</Chip>;
}

const REQUEST_TONE: Record<RequestStatus, Tone> = {
  Pending: "default",
  Accepted: "default",
  Declined: "alert",
  Withdrawn: "quiet",
};

export function RequestStatusChip({ status }: { status: RequestStatus }) {
  const { t } = useI18n();
  return <Chip tone={REQUEST_TONE[status]}>{t.enums.requestStatus[status]}</Chip>;
}

/** Where a listing is on its way: listed, requested, reserved, (at the pharmacy,) handed over. */
export function ListingRoute({
  status,
  method,
  signal,
}: {
  status: ListingStatus;
  method: HandoverMethod;
  signal?: boolean;
}) {
  const { t } = useI18n();
  const pharmacy = method === "PartnerPharmacy";
  const stops = pharmacy ? t.listings.routePharmacy : t.listings.route;
  const index: Partial<Record<ListingStatus, number>> = pharmacy
    ? { Available: 0, Paused: 0, Requested: 1, Reserved: 2, AwaitingVerification: 3, Completed: 4 }
    : { Available: 0, Paused: 0, Requested: 1, Reserved: 2, Completed: 3 };
  const stopped = status === "Cancelled" || status === "Expired";
  return (
    <RouteTrack
      label={t.listings.handover}
      stops={stops}
      current={stopped ? 0 : (index[status] ?? 0)}
      stoppedAt={stopped ? t.enums.listingStatus[status] : undefined}
      signal={signal}
    />
  );
}

/** Expiry with the Deadline symbol; the alert style only when 3 days or fewer remain (IDENTITY.md). */
export function Expiry({ date }: { date: string | null }) {
  const { t, date: fmt } = useI18n();
  const [now] = useState(Date.now);
  if (!date) return null;
  const days = (new Date(`${date}T00:00:00`).getTime() - now) / 86_400_000;
  const soon = days <= 3;
  return (
    <span className={`expiry${soon ? " expiry--soon" : ""}`}>
      <BrandSymbol name="deadline" />
      <span>
        {soon ? t.listings.expiresSoon : t.listings.expires} <bdi>{fmt(date)}</bdi>
      </span>
    </span>
  );
}

export function Place({ district, governorate }: { district: string; governorate: string }) {
  const { t, governorate: gov } = useI18n();
  return (
    <span className="place">
      <BrandSymbol name="pin" />
      <span>
        {district}
        {t.common.sep}
        {gov(governorate)}
      </span>
    </span>
  );
}

export function ListingCard({ listing }: { listing: PublicListingDto }) {
  const { t } = useI18n();
  const image = listing.imageUrls[0];
  return (
    <article className="listing-card">
      <Link to={`/listings/${listing.id}`} className="listing-card__link">
        <div className="listing-card__media" data-empty={!image || undefined}>
          {image ? (
            <img src={fileUrl(image)} alt="" loading="lazy" />
          ) : (
            <span>{t.enums.listingType[listing.listingType]}</span>
          )}
        </div>
        <div className="listing-card__body">
          <h3>
            <bdi>{listing.itemName}</bdi>
          </h3>
          <div className="row row--tight">
            <Chip>{t.enums.listingType[listing.listingType]}</Chip>
            {listing.isPharmacyVerified && <Chip>{t.listings.pharmacyVerified}</Chip>}
          </div>
          <Place district={listing.district} governorate={listing.governorate} />
          <Expiry date={listing.expiryDate} />
          <p className="meta meta--split">
            <span>
              {t.listings.quantity}: <bdi>{listing.quantity}</bdi>
            </span>
            {listing.distanceKm != null && (
              <span>
                {t.listings.distance} <bdi>{t.common.km(listing.distanceKm)}</bdi>
              </span>
            )}
          </p>
        </div>
      </Link>
    </article>
  );
}
