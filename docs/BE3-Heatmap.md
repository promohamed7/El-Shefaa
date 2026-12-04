# BE3-10: Shortage heatmap (FR-052)

A public map of where medicines and blood are short, per governorate. Only counts are returned: no users, no exact locations.

## Endpoint
| Method | Route | Who | Purpose |
|---|---|---|---|
| GET | `/api/shortages/heatmap?medicineId=` | anyone | One row per governorate with demand, worst first |

Each row (`GovernorateShortageDto`):

| Field | Source |
|---|---|
| `normalNeeds`, `urgentNeeds`, `criticalNeeds` | Active `MedicineNeed` rows (BE2, FR-052) by urgency |
| `openBloodRequests` | Open `BloodRequest` rows (BE3-06) |
| `availableListings` | `DonationListing` rows with status Available and a medicine (the supply) |
| `demand` | needs weighted 1 / 2 / 3 by urgency + 3 per blood request |
| `intensity` | 0–1 for the colour: `max(0, demand − supply)` divided by the worst governorate's value |
| `topMedicines` | Up to three most needed medicines there |

With `medicineId`, needs and listings are limited to that medicine and blood requests are left out ("where is this medicine short?"). Governorates that have supply but no demand are not listed: the map shows shortage.

## Notes
- Grouping runs in the database; only aggregates are loaded.
- Governorate is free text in listings, needs and blood requests, so names that differ only in case or spaces are merged. The frontend should offer a fixed list of the 27 governorates so the names stay consistent.
- The response carries `Cache-Control: max-age=300`.
