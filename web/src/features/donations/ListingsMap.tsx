// Search results on a map (US-005). Listings carry only an area (their point rounded to about 1 km), so the map shows
// one pin per area with how many listings are there, never a door. A click on the map sets where to search from, and
// the radius is drawn around it, so "search on the map" and "filter by distance" are one gesture.
import { useEffect, useMemo, useRef } from "react";
import L from "leaflet";
import "leaflet/dist/leaflet.css";
import type { PublicListingDto } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import type { Coords } from "@/ui/pickers";
import { groupByArea } from "./mapAreas";

const EGYPT: L.LatLngTuple = [26.8, 30.8];

export default function ListingsMap({
  listings,
  center,
  radiusKm,
  selected,
  onSelect,
  onPickCenter,
}: {
  listings: PublicListingDto[];
  center: Coords | null;
  radiusKm: number;
  selected: string | null;
  onSelect: (key: string | null) => void;
  onPickCenter: (c: Coords) => void;
}) {
  const { t } = useI18n();
  const box = useRef<HTMLDivElement>(null);
  const map = useRef<L.Map | null>(null);
  const layer = useRef<L.LayerGroup | null>(null);
  const fitted = useRef("");
  const areas = useMemo(() => groupByArea(listings), [listings]);
  // The handlers change on every render; the map is created once, so it reads them through refs.
  const pick = useRef(onPickCenter);
  const select = useRef(onSelect);
  useEffect(() => {
    pick.current = onPickCenter;
    select.current = onSelect;
  });

  useEffect(() => {
    if (!box.current) return;
    const m = L.map(box.current, { zoomControl: true, attributionControl: true }).setView(EGYPT, 6);
    L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
      maxZoom: 18,
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>',
    }).addTo(m);
    m.on("click", (e: L.LeafletMouseEvent) => pick.current({ lat: e.latlng.lat, lng: e.latlng.lng }));
    layer.current = L.layerGroup().addTo(m);
    map.current = m;
    return () => {
      m.remove();
      map.current = null;
    };
  }, []);

  // Pins and the search circle are redrawn from the data; the view moves only when the results or the centre change.
  useEffect(() => {
    const m = map.current;
    const g = layer.current;
    if (!m || !g) return;
    g.clearLayers();
    const bounds = L.latLngBounds([]);
    if (center) {
      const circle = L.circle([center.lat, center.lng], {
        radius: radiusKm * 1000,
        className: "map-radius",
        interactive: false,
      }).addTo(g);
      L.marker([center.lat, center.lng], {
        icon: L.divIcon({ className: "map-me", iconSize: [18, 18] }),
        keyboard: false,
        interactive: false,
      }).addTo(g);
      bounds.extend(circle.getBounds());
    }
    for (const a of areas) {
      const count = a.listings.length;
      const marker = L.marker([a.lat, a.lng], {
        icon: L.divIcon({
          className: `map-pin${a.key === selected ? " map-pin--on" : ""}`,
          html: `<span>${count.toLocaleString("en-US")}</span>`,
          iconSize: [40, 40],
        }),
        title: t.listings.mapArea(a.listings[0].district, count),
        alt: t.listings.mapArea(a.listings[0].district, count),
        riseOnHover: true,
      }).addTo(g);
      marker.on("click", (e) => {
        L.DomEvent.stopPropagation(e);
        select.current(a.key);
      });
      marker.on("keypress", (e) => {
        if ((e.originalEvent as KeyboardEvent).key === "Enter") select.current(a.key);
      });
      if (!center) bounds.extend([a.lat, a.lng]);
    }
    // Selecting a pin must not move the map; new results or a new search point do.
    const fit = `${center?.lat},${center?.lng},${radiusKm}|${areas.map((a) => a.key).join(";")}`;
    if (fit !== fitted.current && bounds.isValid()) m.fitBounds(bounds, { padding: [32, 32], maxZoom: 14 });
    fitted.current = fit;
  }, [areas, center, radiusKm, selected, t]);

  return <div ref={box} className="map" role="application" aria-label={t.listings.mapLabel} />;
}
