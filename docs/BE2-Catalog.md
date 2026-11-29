# BE2-01: Medicine Catalog

Medicine catalog, categories, equipment types and banned substances (ERD v1.2: ENT-007, 008, 009, 025, 027, 028).

## Status
- [x] Part 1: entities (`Shefaa.Core/Entities`)
- [x] Part 2: DbSets, EF configuration, migration `AddMedicineCatalog` (`Shefaa.Data`)
- [x] Part 3: seed data (`Shefaa.Data/Seed/CatalogSeeder.cs`, called from `Program.cs`)
- [x] Part 4: services (`Shefaa.Services/Catalog/CatalogService.cs`: search, lists, `IsBannedAsync`)
- [x] Part 5: read-only endpoints (`Shefaa.API/Controllers/CatalogController.cs`)
- [ ] Part 6: tests

## Tables
| Table | Purpose |
|---|---|
| Categories | Medicine category, with `RequiresPrescription` |
| ActiveIngredients | Master list of active ingredients |
| Medicines | Catalog medicine: brand name, category, `IsColdChain` |
| MedicineIngredients | Ingredient and strength of a medicine (a medicine can have several) |
| BannedSubstances | Banned active ingredients; any medicine containing one is blocked |
| EquipmentTypes | Equipment types (wheelchair, crutches, ...) |

## Rules
- Names of categories, ingredients and equipment types are unique.
- A banned ingredient appears once.
- A medicine has at least one ingredient.
- `Strength` is text; keep one format (e.g. `500 mg`) so alternatives can be compared.

## Run locally
1. Set the secret: `dotnet user-secrets set "Jwt:Key" "<32+ chars>" --project src/Shefaa.API`
2. Run `Shefaa.API`. Migrations apply on startup to LocalDB (`ShefaaDb`).

## Seed data
`CatalogSeeder` runs on every start and only adds rows that are missing.
**It is development data.** A medical reviewer must approve the medicines, the prescription-only categories and the banned list before production.

## Endpoints (read-only, anonymous)
| Method | Route | Purpose |
|---|---|---|
| GET | `/api/catalog/categories` | Categories and prescription flag |
| GET | `/api/catalog/equipment-types` | Equipment types |
| GET | `/api/catalog/medicines?query=&categoryId=&page=&pageSize=` | Search by brand or ingredient, paged (max 50) |
| GET | `/api/catalog/medicines/{id}` | One medicine with ingredients and strengths (404 if missing) |

## Run without a launch profile
```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project src/Shefaa.API --no-launch-profile --urls "http://localhost:5000"
```
Then open `http://localhost:5000/swagger`.


## Alternatives (BE2-07)
`GET /api/catalog/medicines/{id}/alternatives` returns medicines with exactly the same active ingredients and the same strength for each one (FR-019), with the number of listings of each that are available now (visible in search and with two photos). Strengths are compared ignoring spaces and case ("500 mg" = "500mg"). 404 when the medicine does not exist.

The allergy warning (FR-021) is not done yet: it needs BE1's `Allergies` table.