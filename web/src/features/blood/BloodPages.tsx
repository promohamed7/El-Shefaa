// Blood donation (BE3-06): nearby requests for a registered donor, the user's own requests with the donors who
// answered, the donor registration, and a new request.
import { useState } from "react";
import { Link, useNavigate, useParams } from "react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Phone } from "@phosphor-icons/react";
import { ApiError } from "@/api/client";
import { bloodApi } from "@/api/care";
import { keys } from "@/api/keys";
import {
  NEED_URGENCIES,
  type BloodDonorDto,
  type BloodRequestDto,
  type NearbyBloodRequestDto,
  type NeedUrgency,
} from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Check, Choice, Field, Input, LinkButton, Textarea } from "@/ui/controls";
import { ConfirmButton, Dialog } from "@/ui/Dialog";
import {
  Chip,
  Empty,
  ErrorNotice,
  Notice,
  QueryState,
  SkeletonList,
  fieldError,
  useErrorToast,
  useToast,
} from "@/ui/feedback";
import { Facts, PageHeader, Section, SubNav } from "@/ui/layout";
import { BloodTypeSelect, GovernorateSelect, LocateButton, useLocationValue } from "@/ui/pickers";
import { BrandSymbol } from "@/ui/brand";
import { RouteTrack } from "@/ui/RouteTrack";
import { UrgencyChip } from "@/features/donations/NeedsPages";

function BloodNav() {
  const { t } = useI18n();
  return (
    <SubNav
      label={t.nav.blood}
      items={[
        { to: "/blood", label: t.blood.tabs.nearby, end: true },
        { to: "/blood/mine", label: t.blood.tabs.mine },
        { to: "/blood/donor", label: t.blood.tabs.donor },
      ]}
    />
  );
}

function notDonor(error: unknown) {
  return (
    error instanceof ApiError && (error.status === 404 || (error.status === 400 && /donor/i.test(error.detail ?? "")))
  );
}

export function NearbyBloodPage() {
  const { t } = useI18n();
  const nearby = useQuery({ queryKey: keys.nearbyBlood, queryFn: bloodApi.nearby, retry: false });
  return (
    <div className="page">
      <BloodNav />
      <PageHeader
        title={t.blood.title}
        lead={t.blood.lead}
        actions={
          <LinkButton to="/blood/new" variant="primary">
            {t.blood.newRequest}
          </LinkButton>
        }
      />
      {notDonor(nearby.error) ? (
        <Empty action={<LinkButton to="/blood/donor">{t.blood.register}</LinkButton>}>{t.blood.nearbyNeedsDonor}</Empty>
      ) : (
        <QueryState query={nearby} empty={(list) => list.length === 0 && <Empty>{t.blood.nearbyEmpty}</Empty>}>
          {(list) => (
            <ul className="list">
              {list.map((r) => (
                <NearbyRequest key={r.id} request={r} />
              ))}
            </ul>
          )}
        </QueryState>
      )}
    </div>
  );
}

function BloodTypeBadge({ type }: { type: string }) {
  return (
    <span className="blood-type" dir="ltr">
      {type}
    </span>
  );
}

function NearbyRequest({ request }: { request: NearbyBloodRequestDto }) {
  const { t, ago, governorate } = useI18n();
  return (
    <li className="card blood-card">
      <BloodTypeBadge type={request.bloodType} />
      <div className="stack stack--tight">
        <div className="row row--between">
          <Link to={`/blood/requests/${request.id}`}>
            <strong>
              <bdi>{request.hospitalName}</bdi>
            </strong>
          </Link>
          <UrgencyChip urgency={request.urgency} />
        </div>
        <p className="meta meta--split">
          <span>{t.blood.unitsCount(request.units)}</span>
          <span className="place">
            <BrandSymbol name="pin" />
            <span>
              {governorate(request.governorate)}
              {t.common.sep}
              <bdi>{t.common.km(request.distanceKm)}</bdi>
            </span>
          </span>
          <span>{ago(request.createdAt)}</span>
        </p>
        {request.note && (
          <p className="quote" dir="auto">
            {request.note}
          </p>
        )}
        <div className="row">
          {request.alreadyResponded ? <Chip>{t.blood.responded}</Chip> : <RespondButton id={request.id} />}
        </div>
      </div>
    </li>
  );
}

function RespondButton({ id, primary }: { id: number; primary?: boolean }) {
  const { t } = useI18n();
  const queryClient = useQueryClient();
  const toast = useToast();
  const [open, setOpen] = useState(false);
  const [message, setMessage] = useState("");
  const respond = useMutation({
    mutationFn: () => bloodApi.respond(id, message.trim() || null),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: keys.nearbyBlood });
      toast(t.blood.respondDone);
      setOpen(false);
    },
  });
  return (
    <>
      <Button variant={primary ? "primary" : "default"} onClick={() => setOpen(true)}>
        {t.blood.respond}
      </Button>
      <Dialog open={open} onClose={() => setOpen(false)} title={t.blood.respond}>
        <form
          className="stack"
          onSubmit={(e) => {
            e.preventDefault();
            respond.mutate();
          }}
        >
          <Notice>{t.blood.respondHint}</Notice>
          <Field
            label={t.blood.respondMessage}
            optional={t.common.optional}
            error={fieldError(respond.error, "message")}
          >
            <Textarea rows={3} maxLength={500} value={message} onChange={(e) => setMessage(e.target.value)} />
          </Field>
          <ErrorNotice error={respond.error} />
          <div className="row row--end">
            <Button onClick={() => setOpen(false)}>{t.common.cancel}</Button>
            <Button type="submit" variant="primary" busy={respond.isPending}>
              {t.blood.respond}
            </Button>
          </div>
        </form>
      </Dialog>
    </>
  );
}

export function MyBloodRequestsPage() {
  const { t, ago } = useI18n();
  const mine = useQuery({ queryKey: keys.myBlood, queryFn: bloodApi.mine });
  return (
    <div className="page">
      <BloodNav />
      <PageHeader
        title={t.blood.tabs.mine}
        actions={
          <LinkButton to="/blood/new" variant="primary">
            {t.blood.newRequest}
          </LinkButton>
        }
      />
      <QueryState query={mine} empty={(list) => list.length === 0 && <Empty>{t.blood.mineEmpty}</Empty>}>
        {(list) => (
          <ul className="rows">
            {list.map((r) => (
              <li key={r.id} className="rows__item">
                <Link to={`/blood/requests/${r.id}`} className="rows__link">
                  <BloodTypeBadge type={r.bloodType} />
                  <span className="rows__main">
                    <strong>
                      <bdi>{r.hospitalName}</bdi>
                    </strong>
                    <span className="meta">
                      {t.blood.responses(r.responsesCount)}
                      {t.common.sep}
                      {ago(r.createdAt)}
                    </span>
                  </span>
                  <span className="rows__side">
                    <Chip tone={r.status === "Open" ? "default" : "quiet"}>{t.enums.bloodStatus[r.status]}</Chip>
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

/** /blood/requests/:id serves the requester (responders, close) and a nearby donor (respond), like the notifications. */
export function BloodRequestPage() {
  const id = Number(useParams().id);
  const { t } = useI18n();
  const mine = useQuery({ queryKey: keys.myBlood, queryFn: bloodApi.mine });
  const own = mine.data?.find((r) => r.id === id);
  const nearby = useQuery({
    queryKey: keys.nearbyBlood,
    queryFn: bloodApi.nearby,
    retry: false,
    enabled: mine.isSuccess && !own,
  });
  const near = nearby.data?.find((r) => r.id === id);

  let body;
  if (mine.isPending || (!own && nearby.isPending && nearby.fetchStatus !== "idle")) body = <SkeletonList count={1} />;
  else if (own) body = <OwnRequest request={own} />;
  else if (near) body = <NearbyDetail request={near} />;
  else if (mine.error) body = <ErrorNotice error={mine.error} onRetry={() => mine.refetch()} />;
  else body = <Empty action={<LinkButton to="/blood">{t.blood.tabs.nearby}</LinkButton>}>{t.blood.notFound}</Empty>;

  return (
    <div className="page">
      <BloodNav />
      {body}
    </div>
  );
}

function NearbyDetail({ request }: { request: NearbyBloodRequestDto }) {
  const { t, governorate, dateTime } = useI18n();
  return (
    <>
      <PageHeader title={<bdi>{request.hospitalName}</bdi>} lead={<UrgencyChip urgency={request.urgency} />} />
      <div className="split">
        <Facts
          items={[
            { label: t.blood.bloodType, value: <BloodTypeBadge type={request.bloodType} /> },
            { label: t.blood.units, value: <bdi>{request.units}</bdi> },
            {
              label: t.listings.governorate,
              value: `${governorate(request.governorate)}${t.common.sep}${t.common.km(request.distanceKm)}`,
            },
            { label: t.requests.sentAt, value: dateTime(request.createdAt) },
            ...(request.note ? [{ label: t.blood.note, value: <span dir="auto">{request.note}</span> }] : []),
          ]}
        />
        <aside className="panel stack">
          {request.alreadyResponded ? <Notice>{t.blood.responded}</Notice> : <RespondButton id={request.id} primary />}
        </aside>
      </div>
    </>
  );
}

function OwnRequest({ request }: { request: BloodRequestDto }) {
  const { t, governorate, dateTime } = useI18n();
  const queryClient = useQueryClient();
  const toast = useToast();
  const errorToast = useErrorToast();
  const responders = useQuery({
    queryKey: keys.responders(request.id),
    queryFn: () => bloodApi.responders(request.id),
  });
  const close = useMutation({
    mutationFn: (fulfilled: boolean) => bloodApi.close(request.id, fulfilled),
    onSuccess: () => {
      toast(t.blood.closed);
      queryClient.invalidateQueries({ queryKey: keys.myBlood });
    },
    onError: errorToast,
  });
  const open = request.status === "Open";
  const current = request.status === "Fulfilled" ? 2 : request.responsesCount > 0 ? 1 : 0;

  return (
    <>
      <PageHeader
        back={
          <LinkButton variant="quiet" to="/blood/mine">
            {t.common.back}
          </LinkButton>
        }
        title={<bdi>{request.hospitalName}</bdi>}
        lead={
          <span className="row row--tight">
            <Chip tone={open ? "default" : "quiet"}>{t.enums.bloodStatus[request.status]}</Chip>
            <UrgencyChip urgency={request.urgency} />
          </span>
        }
      />
      <RouteTrack
        label={t.blood.title}
        stops={t.blood.route}
        current={request.status === "Cancelled" ? 0 : current}
        stoppedAt={request.status === "Cancelled" ? t.enums.bloodStatus.Cancelled : undefined}
        signal={!open}
      />
      <div className="split">
        <div className="stack">
          <Facts
            items={[
              { label: t.blood.bloodType, value: <BloodTypeBadge type={request.bloodType} /> },
              { label: t.blood.units, value: <bdi>{request.units}</bdi> },
              { label: t.listings.governorate, value: governorate(request.governorate) },
              { label: t.blood.radiusShort, value: t.listings.radiusKm(request.radiusKm) },
              { label: t.requests.sentAt, value: dateTime(request.createdAt) },
            ]}
          />
          <p className="meta">{t.blood.alerted(request.alertedDonors)}</p>
          <Section title={t.blood.responders}>
            <QueryState
              query={responders}
              empty={(list) => list.length === 0 && <p className="meta">{t.blood.respondersEmpty}</p>}
            >
              {(list) => (
                <ul className="rows">
                  {list.map((d) => (
                    <li key={d.responseId} className="rows__item rows__item--static">
                      <BloodTypeBadge type={d.bloodType} />
                      <span className="rows__main">
                        <strong>
                          <bdi>{d.donorName}</bdi>
                        </strong>
                        <span className="meta">{t.common.km(d.distanceKm)}</span>
                        {d.message && (
                          <span className="quote" dir="auto">
                            {d.message}
                          </span>
                        )}
                      </span>
                      <span className="rows__side">
                        {d.phoneNumber && (
                          <a className="btn" href={`tel:${d.phoneNumber}`}>
                            <Phone size={20} aria-hidden="true" />
                            <span dir="ltr">{d.phoneNumber}</span>
                          </a>
                        )}
                      </span>
                    </li>
                  ))}
                </ul>
              )}
            </QueryState>
          </Section>
        </div>
        {open && (
          <aside className="panel stack">
            <Button
              variant="primary"
              busy={close.isPending && close.variables === true}
              onClick={() => close.mutate(true)}
            >
              {t.blood.closeFulfilled}
            </Button>
            <ConfirmButton
              variant="quiet"
              label={t.blood.cancelRequest}
              question={t.blood.cancelConfirm}
              busy={close.isPending && close.variables === false}
              onConfirm={() => close.mutateAsync(false).catch(() => undefined)}
            />
          </aside>
        )}
      </div>
    </>
  );
}

export function DonorPage() {
  const { t } = useI18n();
  const donor = useQuery({ queryKey: keys.bloodDonor, queryFn: bloodApi.myDonor, retry: false });
  const missing = donor.error instanceof ApiError && donor.error.status === 404;
  return (
    <div className="page page--form">
      <BloodNav />
      <PageHeader title={t.blood.donorTitle} lead={missing ? t.blood.notDonor : undefined} />
      {donor.isPending ? (
        <SkeletonList count={1} />
      ) : donor.data || missing ? (
        <DonorForm existing={donor.data} />
      ) : (
        <ErrorNotice error={donor.error} onRetry={() => donor.refetch()} />
      )}
    </div>
  );
}

function DonorForm({ existing }: { existing?: BloodDonorDto }) {
  const { t, date } = useI18n();
  const queryClient = useQueryClient();
  const toast = useToast();
  const [bloodType, setBloodType] = useState(existing?.bloodType ?? "");
  const [available, setAvailable] = useState(existing?.isAvailable ?? true);
  const [lastDonation, setLastDonation] = useState(existing?.lastDonationDate ?? "");
  const place = useLocationValue({ governorate: existing?.governorate, lat: existing?.lat, lng: existing?.lng });
  const save = useMutation({
    mutationFn: () =>
      bloodApi.saveDonor({
        bloodType,
        governorate: place.governorate,
        lat: place.resolved?.lat ?? 0,
        lng: place.resolved?.lng ?? 0,
        isAvailable: available,
        lastDonationDate: lastDonation || null,
      }),
    onSuccess: (saved) => {
      queryClient.setQueryData(keys.bloodDonor, saved);
      queryClient.invalidateQueries({ queryKey: keys.nearbyBlood });
      toast(t.blood.saved);
    },
  });
  const err = save.error;
  const current = save.data ?? existing;
  return (
    <form
      className="form"
      noValidate
      onSubmit={(e) => {
        e.preventDefault();
        save.mutate();
      }}
    >
      {current && (
        <Notice>
          {current.canDonateFrom ? t.blood.canDonateFrom(date(current.canDonateFrom)) : t.blood.canDonateNow}
        </Notice>
      )}
      <div className="form__pair">
        <Field label={t.blood.bloodType} error={fieldError(err, "bloodType")}>
          <BloodTypeSelect value={bloodType} onChange={setBloodType} />
        </Field>
        <Field label={t.blood.lastDonation} optional={t.common.optional} error={fieldError(err, "lastDonationDate")}>
          <Input
            type="date"
            max={new Date().toISOString().slice(0, 10)}
            value={lastDonation}
            onChange={(e) => setLastDonation(e.target.value)}
          />
        </Field>
      </div>
      <Field label={t.listings.governorate} error={fieldError(err, "governorate")}>
        <GovernorateSelect value={place.governorate} onChange={place.setGovernorate} />
      </Field>
      <LocateButton label={t.blood.useLocation} onLocated={place.setCoords} />
      {!place.precise && <p className="hint">{t.blood.usingGovernorate}</p>}
      <Check label={t.blood.available} checked={available} onChange={(e) => setAvailable(e.target.checked)} />
      <ErrorNotice error={err} />
      <div className="form__actions">
        <Button type="submit" variant="primary" busy={save.isPending} disabled={!bloodType || !place.governorate}>
          {existing ? t.common.save : t.blood.register}
        </Button>
      </div>
    </form>
  );
}

export function NewBloodRequestPage() {
  const { t } = useI18n();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const toast = useToast();
  const [bloodType, setBloodType] = useState("");
  const [units, setUnits] = useState(1);
  const [hospital, setHospital] = useState("");
  const [radius, setRadius] = useState("");
  const [urgency, setUrgency] = useState<NeedUrgency>("Urgent");
  const [note, setNote] = useState("");
  const place = useLocationValue();
  const create = useMutation({
    mutationFn: () =>
      bloodApi.create({
        bloodType,
        units,
        hospitalName: hospital.trim(),
        governorate: place.governorate,
        lat: place.resolved?.lat ?? 0,
        lng: place.resolved?.lng ?? 0,
        radiusKm: radius ? Number(radius) : null,
        urgency,
        note: note.trim() || null,
      }),
    onSuccess: (created) => {
      queryClient.invalidateQueries({ queryKey: keys.myBlood });
      toast(t.blood.created(created.alertedDonors));
      navigate(`/blood/requests/${created.id}`);
    },
  });
  const err = create.error;
  return (
    <div className="page page--form">
      <BloodNav />
      <PageHeader title={t.blood.newTitle} />
      <form
        className="form"
        noValidate
        onSubmit={(e) => {
          e.preventDefault();
          create.mutate();
        }}
      >
        <div className="form__pair">
          <Field label={t.blood.bloodType} error={fieldError(err, "bloodType")}>
            <BloodTypeSelect value={bloodType} onChange={setBloodType} />
          </Field>
          <Field label={t.blood.units} error={fieldError(err, "units")}>
            <Input
              type="number"
              inputMode="numeric"
              min={1}
              max={20}
              value={units}
              onChange={(e) => setUnits(Number(e.target.value) || 1)}
            />
          </Field>
        </div>
        <Field label={t.blood.hospital} error={fieldError(err, "hospitalName")}>
          <Input maxLength={200} value={hospital} onChange={(e) => setHospital(e.target.value)} />
        </Field>
        <Field label={t.listings.governorate} error={fieldError(err, "governorate")}>
          <GovernorateSelect value={place.governorate} onChange={place.setGovernorate} />
        </Field>
        <LocateButton label={t.blood.useLocation} onLocated={place.setCoords} />
        {!place.precise && <p className="hint">{t.blood.usingGovernorate}</p>}
        <Field
          label={t.blood.radius}
          hint={t.blood.radiusHint}
          optional={t.common.optional}
          error={fieldError(err, "radiusKm")}
        >
          <Input
            className="input--short"
            inputMode="numeric"
            dir="ltr"
            value={radius}
            onChange={(e) => setRadius(e.target.value.replace(/\D/g, ""))}
          />
        </Field>
        <Choice
          name="urgency"
          legend={t.blood.urgency}
          value={urgency}
          onChange={setUrgency}
          options={NEED_URGENCIES.map((u) => ({ value: u, label: t.enums.urgency[u] }))}
        />
        <Field label={t.blood.note} optional={t.common.optional} error={fieldError(err, "note")}>
          <Textarea
            rows={2}
            maxLength={500}
            placeholder={t.blood.notePlaceholder}
            value={note}
            onChange={(e) => setNote(e.target.value)}
          />
        </Field>
        <ErrorNotice error={err} />
        <div className="form__actions">
          <Button
            type="submit"
            variant="primary"
            busy={create.isPending}
            disabled={!bloodType || !hospital.trim() || !place.governorate}
          >
            {t.blood.newRequest}
          </Button>
        </div>
      </form>
    </div>
  );
}
