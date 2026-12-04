// Needs (BE2-13): the public board of medicines people are waiting for, the user's own needs, and a medicine page.
import { useState } from "react";
import { Link, useParams } from "react-router";
import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { catalogApi, needsApi } from "@/api/donations";
import { keys } from "@/api/keys";
import { NEED_URGENCIES, type MedicineDto, type NeedUrgency } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Choice, Field, Input, LinkButton, Select } from "@/ui/controls";
import {
  Chip,
  Empty,
  ErrorNotice,
  QueryState,
  SkeletonList,
  fieldError,
  useErrorToast,
  useToast,
  type Tone,
} from "@/ui/feedback";
import { Facts, PageHeader, Pager, Section } from "@/ui/layout";
import { GovernorateSelect, LocateButton, MedicinePicker, useLocationValue } from "@/ui/pickers";
import { DonationsNav } from "./shared";

const PAGE_SIZE = 20;
const URGENCY_TONE: Record<NeedUrgency, Tone> = { Normal: "quiet", Urgent: "default", Critical: "alert" };

export function UrgencyChip({ urgency }: { urgency: NeedUrgency }) {
  const { t } = useI18n();
  return <Chip tone={URGENCY_TONE[urgency]}>{t.enums.urgency[urgency]}</Chip>;
}

export function NeedsBoardPage() {
  const { t, ago, governorate: gov } = useI18n();
  const [governorate, setGovernorate] = useState("");
  const [urgency, setUrgency] = useState<NeedUrgency | "">("");
  const [page, setPage] = useState(1);
  const params = { governorate: governorate || undefined, urgency: urgency || undefined, page, pageSize: PAGE_SIZE };
  const board = useQuery({
    queryKey: keys.needsBoard(params),
    queryFn: () => needsApi.board(params),
    placeholderData: keepPreviousData,
  });

  return (
    <div className="page">
      <DonationsNav />
      <PageHeader
        title={t.needs.boardTitle}
        lead={t.needs.boardLead}
        actions={
          <LinkButton to="/needs/mine" variant="primary">
            {t.needs.add}
          </LinkButton>
        }
      />
      <div className="filters filters--inline">
        <Field label={t.listings.governorate}>
          <GovernorateSelect
            allowAll
            value={governorate}
            onChange={(v) => {
              setGovernorate(v);
              setPage(1);
            }}
          />
        </Field>
        <Field label={t.needs.urgency}>
          <Select
            value={urgency}
            onChange={(e) => {
              setUrgency(e.target.value as NeedUrgency | "");
              setPage(1);
            }}
          >
            <option value="">{t.common.all}</option>
            {NEED_URGENCIES.map((u) => (
              <option key={u} value={u}>
                {t.enums.urgency[u]}
              </option>
            ))}
          </Select>
        </Field>
      </div>
      <QueryState
        query={board}
        empty={(list) => list.length === 0 && page === 1 && <Empty>{t.needs.boardEmpty}</Empty>}
      >
        {(list) => (
          <>
            <ul className="rows" aria-busy={board.isFetching || undefined}>
              {list.map((n) => (
                <li key={n.id} className="rows__item rows__item--static">
                  <span className="rows__main">
                    <Link to={`/medicines/${n.medicineId}`}>
                      <strong>
                        <bdi>{n.medicineName}</bdi>
                      </strong>
                    </Link>
                    <span className="meta">
                      {gov(n.governorate)}
                      {t.common.sep}
                      {ago(n.createdAt)}
                    </span>
                  </span>
                  <span className="rows__side">
                    <UrgencyChip urgency={n.urgency} />
                    <LinkButton to="/listings/new" variant="quiet">
                      {t.needs.iHaveIt}
                    </LinkButton>
                  </span>
                </li>
              ))}
            </ul>
            <Pager page={page} onPage={setPage} hasMore={list.length === PAGE_SIZE} />
          </>
        )}
      </QueryState>
    </div>
  );
}

export function MyNeedsPage() {
  const { t, ago, governorate: gov } = useI18n();
  const queryClient = useQueryClient();
  const errorToast = useErrorToast();
  const needs = useQuery({ queryKey: keys.myNeeds, queryFn: () => needsApi.mine() });
  const fulfill = useMutation({
    mutationFn: needsApi.fulfill,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["needs"] }),
    onError: errorToast,
  });

  return (
    <div className="page">
      <DonationsNav />
      <PageHeader title={t.needs.mineTitle} />
      <div className="split">
        <QueryState query={needs} empty={(list) => list.length === 0 && <Empty>{t.needs.mineEmpty}</Empty>}>
          {(list) => (
            <ul className="rows">
              {list.map((n) => (
                <li key={n.id} className="rows__item rows__item--static">
                  <span className="rows__main">
                    <Link to={`/medicines/${n.medicineId}`}>
                      <strong>
                        <bdi>{n.medicineName}</bdi>
                      </strong>
                    </Link>
                    <span className="meta">
                      {gov(n.governorate)}
                      {t.common.sep}
                      {ago(n.createdAt)}
                    </span>
                  </span>
                  <span className="rows__side">
                    <UrgencyChip urgency={n.urgency} />
                    {n.status === "Active" ? (
                      <Button
                        variant="quiet"
                        busy={fulfill.isPending && fulfill.variables === n.id}
                        onClick={() => fulfill.mutate(n.id)}
                      >
                        {t.needs.fulfill}
                      </Button>
                    ) : (
                      <Chip tone="quiet">{t.enums.needStatus[n.status]}</Chip>
                    )}
                  </span>
                </li>
              ))}
            </ul>
          )}
        </QueryState>
        <aside className="panel">
          <NeedForm />
        </aside>
      </div>
    </div>
  );
}

function NeedForm({ initial }: { initial?: MedicineDto | null }) {
  const { t } = useI18n();
  const queryClient = useQueryClient();
  const toast = useToast();
  const [medicine, setMedicine] = useState<MedicineDto | null>(initial ?? null);
  const [urgency, setUrgency] = useState<NeedUrgency>("Normal");
  const [radius, setRadius] = useState("");
  const place = useLocationValue();
  const create = useMutation({
    mutationFn: () =>
      needsApi.create({
        medicineId: medicine?.id ?? 0,
        urgency,
        governorate: place.governorate,
        lat: place.coords?.lat ?? null,
        lng: place.coords?.lng ?? null,
        radiusKm: place.coords && radius ? Number(radius) : null,
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["needs"] });
      toast(t.needs.created);
      setMedicine(null);
    },
  });
  const err = create.error;
  return (
    <form
      className="stack"
      noValidate
      onSubmit={(e) => {
        e.preventDefault();
        create.mutate();
      }}
    >
      <h2>{t.needs.add}</h2>
      <MedicinePicker
        value={medicine}
        onChange={setMedicine}
        label={t.listings.medicine}
        error={fieldError(err, "medicineId")}
      />
      <Choice
        name="urgency"
        legend={t.needs.urgency}
        value={urgency}
        onChange={setUrgency}
        options={NEED_URGENCIES.map((u) => ({ value: u, label: t.enums.urgency[u] }))}
      />
      <Field label={t.listings.governorate} error={fieldError(err, "governorate")}>
        <GovernorateSelect value={place.governorate} onChange={place.setGovernorate} />
      </Field>
      <LocateButton label={t.needs.useLocation} onLocated={place.setCoords} />
      {place.coords && (
        <Field label={t.needs.radius} optional={t.common.optional} error={fieldError(err, "radiusKm")}>
          <Input
            inputMode="numeric"
            dir="ltr"
            value={radius}
            onChange={(e) => setRadius(e.target.value.replace(/\D/g, ""))}
          />
        </Field>
      )}
      <ErrorNotice error={err} />
      <Button type="submit" variant="primary" busy={create.isPending} disabled={!medicine}>
        {t.needs.add}
      </Button>
    </form>
  );
}

/** A catalog medicine: its ingredients, alternatives with available donations, and a way to ask for it. */
export function MedicinePage() {
  const id = Number(useParams().id);
  const { t } = useI18n();
  const medicine = useQuery({ queryKey: keys.medicine(id), queryFn: () => catalogApi.medicine(id) });
  const alternatives = useQuery({ queryKey: keys.alternatives(id), queryFn: () => catalogApi.alternatives(id) });

  if (medicine.isPending)
    return (
      <div className="page">
        <SkeletonList count={1} />
      </div>
    );
  if (!medicine.data)
    return (
      <div className="page">
        <ErrorNotice error={medicine.error} onRetry={() => medicine.refetch()} />
      </div>
    );
  const m = medicine.data;

  return (
    <div className="page">
      <DonationsNav />
      <PageHeader title={<bdi>{m.brandName}</bdi>} lead={<bdi>{m.categoryName}</bdi>} />
      <div className="split">
        <div className="stack">
          <Facts
            items={[
              {
                label: t.listings.ingredients,
                value: <bdi>{m.ingredients.map((i) => `${i.name} ${i.strength}`).join(" + ")}</bdi>,
              },
              { label: t.medicine.prescription, value: m.requiresPrescription ? t.common.yes : t.common.no },
              { label: t.listings.coldChain, value: m.isColdChain ? t.common.yes : t.common.no },
            ]}
          />
          <Section title={t.listings.alternatives}>
            <QueryState
              query={alternatives}
              empty={(list) => list.length === 0 && <p className="meta">{t.listings.alternativesEmpty}</p>}
            >
              {(list) => (
                <ul className="rows">
                  {list.map((a) => (
                    <li key={a.medicine.id} className="rows__item">
                      <Link to={`/medicines/${a.medicine.id}`} className="rows__link">
                        <span className="rows__main">
                          <strong>
                            <bdi>{a.medicine.brandName}</bdi>
                          </strong>
                        </span>
                        <span className="rows__side meta">{t.listings.availableCount(a.availableListings)}</span>
                      </Link>
                    </li>
                  ))}
                </ul>
              )}
            </QueryState>
          </Section>
        </div>
        <aside className="panel">
          <NeedForm initial={m} />
        </aside>
      </div>
    </div>
  );
}
