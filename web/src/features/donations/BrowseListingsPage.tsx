import { useState } from "react";
import { useQuery, keepPreviousData } from "@tanstack/react-query";
import { MagnifyingGlass } from "@phosphor-icons/react";
import { catalogApi, listingsApi } from "@/api/donations";
import { keys } from "@/api/keys";
import type { ListingSearch, ListingSort, ListingType } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Field, Input, LinkButton, Select } from "@/ui/controls";
import { Empty, QueryState } from "@/ui/feedback";
import { PageHeader, Pager } from "@/ui/layout";
import { LocateButton, type Coords } from "@/ui/pickers";
import { DonationsNav, ListingCard } from "./shared";

const PAGE_SIZE = 12;
const RADII = [5, 10, 25, 50, 100];

/** Search the available donations (BE2-06): text, type, category or equipment type, distance and sort. */
export function BrowseListingsPage() {
  const { t } = useI18n();
  const [text, setText] = useState("");
  const [query, setQuery] = useState("");
  const [type, setType] = useState<ListingType | "">("");
  const [categoryId, setCategoryId] = useState<number | "">("");
  const [equipmentTypeId, setEquipmentTypeId] = useState<number | "">("");
  const [coords, setCoords] = useState<Coords | null>(null);
  const [radiusKm, setRadiusKm] = useState(25);
  const [sort, setSort] = useState<ListingSort>("Newest");
  const [page, setPage] = useState(1);

  const categories = useQuery({ queryKey: keys.categories, queryFn: catalogApi.categories, staleTime: Infinity });
  const equipment = useQuery({
    queryKey: keys.equipmentTypes,
    queryFn: catalogApi.equipmentTypes,
    staleTime: Infinity,
  });

  const params: ListingSearch = {
    query: query || undefined,
    listingType: type || undefined,
    categoryId: type !== "Equipment" && categoryId ? categoryId : undefined,
    equipmentTypeId: type === "Equipment" && equipmentTypeId ? equipmentTypeId : undefined,
    lat: coords?.lat,
    lng: coords?.lng,
    radiusKm: coords ? radiusKm : undefined,
    sort,
    page,
    pageSize: PAGE_SIZE,
  };
  const results = useQuery({
    queryKey: keys.listingSearch(params),
    queryFn: () => listingsApi.search(params),
    placeholderData: keepPreviousData,
  });

  const reset =
    <T,>(setter: (v: T) => void) =>
    (v: T) => {
      setter(v);
      setPage(1);
    };

  return (
    <div className="page">
      <DonationsNav />
      <PageHeader
        title={t.listings.browseTitle}
        lead={t.listings.browseLead}
        actions={
          <LinkButton to="/listings/new" variant="primary">
            {t.listings.donate}
          </LinkButton>
        }
      />

      <form
        className="filters"
        role="search"
        onSubmit={(e) => {
          e.preventDefault();
          setQuery(text.trim());
          setPage(1);
        }}
      >
        <div className="filters__search">
          <Field label={t.listings.searchLabel}>
            <Input type="search" value={text} onChange={(e) => setText(e.target.value)} />
          </Field>
          <Button type="submit" icon={<MagnifyingGlass size={20} aria-hidden="true" />}>
            {t.common.search}
          </Button>
        </div>
        <div className="filters__row">
          <Field label={t.listings.type}>
            <Select value={type} onChange={(e) => reset(setType)(e.target.value as ListingType | "")}>
              <option value="">{t.common.all}</option>
              <option value="Medicine">{t.enums.listingType.Medicine}</option>
              <option value="Equipment">{t.enums.listingType.Equipment}</option>
            </Select>
          </Field>
          {type !== "Equipment" ? (
            <Field label={t.listings.category}>
              <Select
                value={categoryId}
                onChange={(e) => reset(setCategoryId)(e.target.value ? Number(e.target.value) : "")}
              >
                <option value="">{t.common.all}</option>
                {categories.data?.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.name}
                  </option>
                ))}
              </Select>
            </Field>
          ) : (
            <Field label={t.listings.equipmentType}>
              <Select
                value={equipmentTypeId}
                onChange={(e) => reset(setEquipmentTypeId)(e.target.value ? Number(e.target.value) : "")}
              >
                <option value="">{t.common.all}</option>
                {equipment.data?.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.name}
                  </option>
                ))}
              </Select>
            </Field>
          )}
          <Field label={t.listings.sort}>
            <Select value={sort} onChange={(e) => reset(setSort)(e.target.value as ListingSort)}>
              {(["Newest", "Nearest", "ExpirySoonest"] as const).map((s) => (
                <option key={s} value={s} disabled={s === "Nearest" && !coords}>
                  {t.enums.sort[s]}
                </option>
              ))}
            </Select>
          </Field>
          {coords ? (
            <Field label={t.listings.radius}>
              <Select value={radiusKm} onChange={(e) => reset(setRadiusKm)(Number(e.target.value))}>
                {RADII.map((r) => (
                  <option key={r} value={r}>
                    {t.listings.radiusKm(r)}
                  </option>
                ))}
              </Select>
            </Field>
          ) : (
            <LocateButton
              label={t.listings.nearMe}
              onLocated={(c) => {
                setCoords(c);
                setSort("Nearest");
                setPage(1);
              }}
            />
          )}
        </div>
      </form>

      <QueryState
        query={results}
        empty={(list) =>
          list.length === 0 && (
            <Empty action={<LinkButton to="/needs/mine">{t.listings.addNeed}</LinkButton>}>{t.listings.empty}</Empty>
          )
        }
      >
        {(list) => (
          <>
            <div className="listing-grid" aria-busy={results.isFetching || undefined}>
              {list.map((l) => (
                <ListingCard key={l.id} listing={l} />
              ))}
            </div>
            <Pager page={page} onPage={setPage} hasMore={list.length === PAGE_SIZE} />
          </>
        )}
      </QueryState>
    </div>
  );
}
