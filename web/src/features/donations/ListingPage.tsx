// /listings/:id serves both sides (notification links use it for the donor too): the donor's own view when the
// listing is theirs, the public view otherwise.
import { useState } from "react";
import { Link, useNavigate, useParams } from "react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { fileUrl } from "@/api/client";
import { catalogApi, listingsApi, requestsApi } from "@/api/donations";
import { keys } from "@/api/keys";
import type { ListingDto, ListingImageType, PublicListingDto } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Field, LinkButton, Select } from "@/ui/controls";
import { ConfirmButton } from "@/ui/Dialog";
import { Empty, ErrorNotice, Notice, SkeletonList, useErrorToast, useToast } from "@/ui/feedback";
import { Facts, PageHeader, Section } from "@/ui/layout";
import { FilePicker } from "@/ui/pickers";
import { ReportButton } from "@/features/trust/TrustDialogs";
import { DonationsNav, Expiry, ListingRoute, ListingStatusChip, Place } from "./shared";
import { RequestForm } from "./RequestForm";

export function ListingPage() {
  const id = Number(useParams().id);
  const { t } = useI18n();
  const mine = useQuery({
    queryKey: keys.myListing(id),
    queryFn: () => listingsApi.getMine(id),
    retry: false,
  });
  const pub = useQuery({
    queryKey: keys.listing(id),
    queryFn: () => listingsApi.get(id),
    retry: false,
    enabled: mine.isError,
  });

  let body;
  if (mine.isPending || (mine.isError && pub.isPending)) body = <SkeletonList count={2} />;
  else if (mine.data) body = <OwnerView listing={mine.data} />;
  else if (pub.data) body = <PublicView listing={pub.data} />;
  else
    body = (
      <Empty action={<LinkButton to="/listings">{t.listings.browseTitle}</LinkButton>}>{t.listings.notAvailable}</Empty>
    );

  return (
    <div className="page">
      <DonationsNav />
      {body}
    </div>
  );
}

function Photos({ urls }: { urls: string[] }) {
  if (urls.length === 0) return null;
  return (
    <div className="photos">
      {urls.map((u) => (
        <a key={u} href={fileUrl(u)} target="_blank" rel="noreferrer">
          <img src={fileUrl(u)} alt="" loading="lazy" />
        </a>
      ))}
    </div>
  );
}

function ListingFacts({ listing }: { listing: PublicListingDto | ListingDto }) {
  const { t } = useI18n();
  return (
    <Facts
      items={[
        { label: t.listings.quantity, value: <bdi>{listing.quantity}</bdi> },
        { label: t.listings.condition, value: listing.condition },
        {
          label: t.listings.handover,
          value: t.enums.handover[listing.handoverMethod],
        },
        {
          label: t.listings.district,
          value: <Place district={listing.district} governorate={listing.governorate} />,
        },
        ...(listing.expiryDate
          ? [
              {
                label: t.listings.expiry,
                value: <Expiry date={listing.expiryDate} />,
              },
            ]
          : []),
      ]}
    />
  );
}

function PublicView({ listing }: { listing: PublicListingDto }) {
  const { t } = useI18n();
  return (
    <>
      <PageHeader
        title={<bdi>{listing.itemName}</bdi>}
        lead={
          <span className="row row--tight">
            <span>{t.enums.listingType[listing.listingType]}</span>
            {listing.isPharmacyVerified && <span className="chip chip--new">{t.listings.pharmacyVerified}</span>}
          </span>
        }
        actions={<ReportButton targetType="Listing" targetId={String(listing.id)} />}
      />
      <div className="split">
        <div className="stack">
          <Photos urls={listing.imageUrls} />
          <ListingFacts listing={listing} />
          {listing.medicineId && <Alternatives medicineId={listing.medicineId} />}
        </div>
        <aside className="panel">
          <RequestForm listing={listing} />
        </aside>
      </div>
    </>
  );
}

function Alternatives({ medicineId }: { medicineId: number }) {
  const { t } = useI18n();
  const medicine = useQuery({
    queryKey: keys.medicine(medicineId),
    queryFn: () => catalogApi.medicine(medicineId),
  });
  const alternatives = useQuery({
    queryKey: keys.alternatives(medicineId),
    queryFn: () => catalogApi.alternatives(medicineId),
  });
  return (
    <Section title={t.listings.alternatives}>
      {medicine.data && (
        <p className="meta">
          {t.listings.ingredients}:{" "}
          <bdi>{medicine.data.ingredients.map((i) => `${i.name} ${i.strength}`).join(" + ")}</bdi>
        </p>
      )}
      {alternatives.data?.length ? (
        <ul className="plain-list">
          {alternatives.data.map((a) => (
            <li key={a.medicine.id}>
              <Link to={`/medicines/${a.medicine.id}`}>
                <bdi>{a.medicine.brandName}</bdi>
              </Link>{" "}
              <span className="meta">{t.listings.availableCount(a.availableListings)}</span>
            </li>
          ))}
        </ul>
      ) : (
        alternatives.data && <p className="meta">{t.listings.alternativesEmpty}</p>
      )}
    </Section>
  );
}

function OwnerView({ listing }: { listing: ListingDto }) {
  const { t } = useI18n();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const errorToast = useErrorToast();
  const incoming = useQuery({
    queryKey: keys.incoming(listing.id),
    queryFn: () => requestsApi.forListing(listing.id),
  });

  const refresh = (updated?: ListingDto) => {
    if (updated) queryClient.setQueryData(keys.myListing(listing.id), updated);
    queryClient.invalidateQueries({ queryKey: keys.listings });
  };
  const pause = useMutation({
    mutationFn: () => listingsApi.pause(listing.id),
    onSuccess: refresh,
    onError: errorToast,
  });
  const resume = useMutation({
    mutationFn: () => listingsApi.resume(listing.id),
    onSuccess: refresh,
    onError: errorToast,
  });
  const cancel = useMutation({
    mutationFn: () => listingsApi.cancel(listing.id),
    onSuccess: () => {
      refresh();
      navigate("/listings/mine");
    },
    onError: errorToast,
  });

  const editable = listing.status === "Available" || listing.status === "Paused";
  const final = ["Completed", "Cancelled", "Expired"].includes(listing.status);
  // Once someone is chosen the requests page holds the handover; after it, the record of who received the donation.
  const withRequests = ["Reserved", "AwaitingVerification", "Completed"].includes(listing.status);
  const pending = incoming.data?.filter((r) => r.status === "Pending").length ?? 0;

  return (
    <>
      <PageHeader
        title={<bdi>{listing.itemName}</bdi>}
        lead={
          <span className="row row--tight">
            <ListingStatusChip status={listing.status} />
            <span>{t.listings.yours}</span>
          </span>
        }
        actions={
          (listing.status === "Requested" || pending > 0) && (
            <LinkButton to={`/listings/${listing.id}/requests`} variant="primary">
              {t.listings.viewRequests} ({t.listings.incomingCount(pending)})
            </LinkButton>
          )
        }
      />
      <ListingRoute status={listing.status} method={listing.handoverMethod} />
      <div className="split">
        <div className="stack">
          <ListingFacts listing={listing} />
          <Facts items={[{ label: t.listings.location, value: listing.location }]} />
          {listing.handoverMethod === "PartnerPharmacy" && listing.partnerId && (
            <Facts
              items={[
                {
                  label: t.listings.partnerId,
                  value: <bdi>{listing.partnerId}</bdi>,
                },
              ]}
            />
          )}
          <Section title={t.listings.photos}>
            <Photos urls={listing.imageUrls} />
            {!final && <PhotoUpload listing={listing} />}
          </Section>
        </div>
        {(!final || withRequests) && (
          <aside className="panel stack">
            {editable && <LinkButton to={`/listings/${listing.id}/edit`}>{t.common.edit}</LinkButton>}
            {listing.status === "Available" && (
              <Button busy={pause.isPending} onClick={() => pause.mutate()}>
                {t.listings.pause}
              </Button>
            )}
            {listing.status === "Paused" && (
              <Button busy={resume.isPending} onClick={() => resume.mutate()}>
                {t.listings.resume}
              </Button>
            )}
            {withRequests && <LinkButton to={`/listings/${listing.id}/requests`}>{t.listings.incoming}</LinkButton>}
            {!final && (
              <ConfirmButton
                variant="quiet"
                label={t.listings.cancelListing}
                question={t.listings.cancelConfirm}
                busy={cancel.isPending}
                onConfirm={() => cancel.mutateAsync().catch(() => undefined)}
              />
            )}
          </aside>
        )}
      </div>
    </>
  );
}

function PhotoUpload({ listing }: { listing: ListingDto }) {
  const { t } = useI18n();
  const queryClient = useQueryClient();
  const toast = useToast();
  const [type, setType] = useState<ListingImageType>(listing.imageUrls.length === 0 ? "Pack" : "ExpiryLabel");
  const upload = useMutation({
    mutationFn: (file: File) => listingsApi.addImage(listing.id, file, type),
    onSuccess: (updated) => {
      queryClient.setQueryData(keys.myListing(listing.id), updated);
      toast(t.listings.photoAdded);
    },
  });
  if (listing.imageUrls.length >= 5) return <p className="meta">{t.listings.photoLimit}</p>;
  return (
    <div className="stack stack--tight">
      {listing.listingType === "Medicine" && listing.imageUrls.length < 2 && <Notice>{t.listings.photosLead}</Notice>}
      <div className="row">
        <Field label={t.listings.photos}>
          <Select value={type} onChange={(e) => setType(e.target.value as ListingImageType)}>
            <option value="Pack">{t.enums.imageType.Pack}</option>
            <option value="ExpiryLabel">{t.enums.imageType.ExpiryLabel}</option>
          </Select>
        </Field>
        <FilePicker
          label={upload.isPending ? t.common.sending : t.listings.addPhoto}
          accept="image/jpeg,image/png,image/webp"
          capture="environment"
          onFile={(f) => f && upload.mutate(f)}
        />
      </div>
      <p className="hint">{t.listings.photoLimit}</p>
      <ErrorNotice error={upload.error} />
    </div>
  );
}
