import { lazy, Suspense, useEffect, useRef, useState } from "react";
import { Link } from "react-router";
import { useQuery, keepPreviousData } from "@tanstack/react-query";
import { MagnifyingGlass } from "@phosphor-icons/react";
import { catalogApi, listingsApi } from "@/api/donations";
import { keys } from "@/api/keys";
import type { ListingSearch, ListingSort, ListingType, PublicListingDto } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Choice, Field, Input, LinkButton, Select } from "@/ui/controls";
import { Empty, QueryState, Skeleton } from "@/ui/feedback";
import { PageHeader, Pager } from "@/ui/layout";
import { LocateButton, type Coords } from "@/ui/pickers";
import { groupByArea } from "./mapAreas";
import { DonationsNav, ListingCard } from "./shared";

// Leaflet only loads for people who open the map.
const ListingsMap = lazy(() => import("./ListingsMap"));

const PAGE_SIZE = 12;
/** The map shows one page of the API's largest size, so the pins cover more than a list page. */
const MAP_PAGE_SIZE = 50;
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
  const [view, setView] = useState<"list" | "map">("list");
  const [area, setArea] = useState<string | null>(null);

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
    page: view === "map" ? 1 : page,
    pageSize: view === "map" ? MAP_PAGE_SIZE : PAGE_SIZE,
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
      setArea(null);
    };
  const searchFrom = (c: Coords) => {
    setCoords(c);
    setSort("Nearest");
    setPage(1);
    setArea(null);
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
            <>
              <Field label={t.listings.radius}>
                <Select value={radiusKm} onChange={(e) => reset(setRadiusKm)(Number(e.target.value))}>
                  {RADII.map((r) => (
                    <option key={r} value={r}>
                      {t.listings.radiusKm(r)}
                    </option>
                  ))}
                </Select>
              </Field>
              <Button
                variant="quiet"
                onClick={() => {
                  setCoords(null);
                  setSort("Newest");
                  setPage(1);
                  setArea(null);
                }}
              >
                {t.listings.clearPoint}
              </Button>
            </>
          ) : (
            <LocateButton label={t.listings.nearMe} onLocated={searchFrom} />
          )}
        </div>
      </form>

      <Choice
        name="view"
        legend={t.listings.view}
        value={view}
        onChange={(v) => {
          setView(v);
          setArea(null);
        }}
        options={[
          { value: "list", label: t.listings.viewList },
          { value: "map", label: t.listings.viewMap },
        ]}
      />

      <QueryState
        query={results}
        empty={(list) =>
          view === "list" &&
          list.length === 0 && (
            <Empty action={<LinkButton to="/needs/mine">{t.listings.addNeed}</LinkButton>}>{t.listings.empty}</Empty>
          )
        }
      >
        {(list) =>
          view === "map" ? (
            <MapView
              list={list}
              coords={coords}
              radiusKm={radiusKm}
              area={area}
              onArea={setArea}
              onPickCenter={searchFrom}
              capped={list.length === MAP_PAGE_SIZE}
            />
          ) : (
            <>
              <div className="listing-grid" aria-busy={results.isFetching || undefined}>
                {list.map((l) => (
                  <ListingCard key={l.id} listing={l} />
                ))}
              </div>
              <Pager page={page} onPage={setPage} hasMore={list.length === PAGE_SIZE} />
            </>
          )
        }
      </QueryState>
    </div>
  );
}

function MapView({
  list,
  coords,
  radiusKm,
  area,
  onArea,
  onPickCenter,
  capped,
}: {
  list: PublicListingDto[];
  coords: Coords | null;
  radiusKm: number;
  area: string | null;
  onArea: (key: string | null) => void;
  onPickCenter: (c: Coords) => void;
  capped: boolean;
}) {
  const { t } = useI18n();
  const chosen = groupByArea(list).find((a) => a.key === area) ?? null;
  const panel = useRef<HTMLElement>(null);
  // On a phone the panel sits under the map, so opening an area brings it into view.
  useEffect(() => {
    if (chosen && window.matchMedia("(max-width: 899px)").matches) panel.current?.scrollIntoView({ block: "start" });
  }, [chosen]);
  return (
    <div className="stack">
      <p className="meta">
        {coords ? t.listings.mapHintSearching(radiusKm) : t.listings.mapHint}
        {capped && ` ${t.listings.mapCapped(MAP_PAGE_SIZE)}`}
      </p>
      <div className="map-layout">
        <Suspense fallback={<Skeleton lines={8} />}>
          <ListingsMap
            listings={list}
            center={coords}
            radiusKm={radiusKm}
            selected={area}
            onSelect={onArea}
            onPickCenter={onPickCenter}
          />
        </Suspense>
        <section ref={panel} className="map-panel" aria-live="polite" aria-labelledby="map-area-title">
          {chosen ? (
            <>
              <h2 id="map-area-title">{t.listings.mapArea(chosen.listings[0].district, chosen.listings.length)}</h2>
              <ul className="rows">
                {chosen.listings.map((l) => (
                  <li key={l.id} className="rows__item">
                    <Link to={`/listings/${l.id}`} className="rows__link">
                      <span className="rows__main">
                        <strong dir="auto">{l.itemName}</strong>
                        <span className="meta">
                          {t.enums.listingType[l.listingType]}
                          {l.distanceKm != null && (
                            <>
                              {t.common.sep}
                              <bdi>{t.common.km(l.distanceKm)}</bdi>
                            </>
                          )}
                        </span>
                      </span>
                    </Link>
                  </li>
                ))}
              </ul>
            </>
          ) : (
            <p id="map-area-title" className="meta">
              {list.length === 0 ? t.listings.mapEmpty : t.listings.mapPick}
            </p>
          )}
        </section>
      </div>
    </div>
  );
}
