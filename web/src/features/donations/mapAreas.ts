// Listings carry only a rounded area, so the map groups them by it: one pin per area, never per door.
import type { PublicListingDto } from "@/api/types";

export interface Area {
  key: string;
  lat: number;
  lng: number;
  listings: PublicListingDto[];
}

/** Listings grouped by their rounded area, biggest group first. */
export function groupByArea(listings: PublicListingDto[]): Area[] {
  const areas = new Map<string, Area>();
  for (const l of listings) {
    const key = `${l.areaLat},${l.areaLng}`;
    const area = areas.get(key) ?? { key, lat: l.areaLat, lng: l.areaLng, listings: [] };
    area.listings.push(l);
    areas.set(key, area);
  }
  return [...areas.values()].sort((a, b) => b.listings.length - a.listings.length);
}
