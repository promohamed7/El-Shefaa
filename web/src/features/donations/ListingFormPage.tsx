// Create or edit a donation (BE2-02, 03, 05). The item itself cannot change after creation; photos are added on the
// listing page after it exists, because the API attaches them to a saved listing.
import { useState } from "react";
import { useNavigate, useParams } from "react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { catalogApi, listingsApi, ocrApi } from "@/api/donations";
import { keys } from "@/api/keys";
import type { HandoverMethod, ListingDto, ListingInput, ListingType, MedicineDto, PackScanDto } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Choice, Field, Input, Select, Textarea } from "@/ui/controls";
import { ErrorNotice, Notice, SkeletonList, fieldError, useToast } from "@/ui/feedback";
import { PageHeader } from "@/ui/layout";
import { FilePicker, GovernorateSelect, LocateButton, MedicinePicker, useLocationValue } from "@/ui/pickers";
import { DonationsNav } from "./shared";

export function NewListingPage() {
  return <ListingForm />;
}

export function EditListingPage() {
  const id = Number(useParams().id);
  const listing = useQuery({ queryKey: keys.myListing(id), queryFn: () => listingsApi.getMine(id) });
  if (listing.isPending)
    return (
      <div className="page">
        <SkeletonList count={1} />
      </div>
    );
  if (!listing.data)
    return (
      <div className="page">
        <ErrorNotice error={listing.error} onRetry={() => listing.refetch()} />
      </div>
    );
  return <ListingForm existing={listing.data} />;
}

function ListingForm({ existing }: { existing?: ListingDto }) {
  const { t } = useI18n();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const toast = useToast();

  const [type, setType] = useState<ListingType>(existing?.listingType ?? "Medicine");
  const [medicine, setMedicine] = useState<MedicineDto | null>(null);
  const [equipmentTypeId, setEquipmentTypeId] = useState<number | "">(existing?.equipmentTypeId ?? "");
  const [quantity, setQuantity] = useState(existing?.quantity ?? 1);
  const [expiryDate, setExpiryDate] = useState(existing?.expiryDate ?? "");
  const [condition, setCondition] = useState(existing?.condition ?? "");
  const [address, setAddress] = useState(existing?.location ?? "");
  const [district, setDistrict] = useState(existing?.district ?? "");
  const [chosenMethod, setMethod] = useState<HandoverMethod>(existing?.handoverMethod ?? "InPerson");
  const [partnerId, setPartnerId] = useState(existing?.partnerId ? String(existing.partnerId) : "");
  const place = useLocationValue({
    governorate: existing?.governorate,
    lat: existing?.locationLat,
    lng: existing?.locationLng,
  });
  const [scan, setScan] = useState<PackScanDto | null>(null);

  const equipment = useQuery({
    queryKey: keys.equipmentTypes,
    queryFn: catalogApi.equipmentTypes,
    staleTime: Infinity,
  });
  // Editing a medicine listing: load its catalog entry to know whether it needs cooling.
  const existingMedicine = useQuery({
    queryKey: keys.medicine(existing?.medicineId ?? 0),
    queryFn: () => catalogApi.medicine(existing!.medicineId!),
    enabled: existing?.medicineId != null,
  });
  const chosenMedicine = existing ? (existingMedicine.data ?? null) : medicine;
  const coldChain = type === "Medicine" && (chosenMedicine?.isColdChain ?? false);
  const method: HandoverMethod = coldChain ? "PartnerPharmacy" : chosenMethod;

  const scanPack = useMutation({
    mutationFn: (file: File) => ocrApi.scanPack(file),
    onSuccess: async (result) => {
      setScan(result);
      if (result.expiryDate) setExpiryDate(result.expiryDate);
      if (result.medicineId) setMedicine(await catalogApi.medicine(result.medicineId));
    },
  });

  const input = (): ListingInput => ({
    quantity,
    expiryDate: type === "Medicine" ? expiryDate || null : null,
    condition: condition.trim(),
    location: address.trim(),
    locationLat: place.resolved?.lat ?? 0,
    locationLng: place.resolved?.lng ?? 0,
    district: district.trim(),
    governorate: place.governorate,
    handoverMethod: method,
    partnerId: method === "PartnerPharmacy" && partnerId ? Number(partnerId) : null,
  });

  const save = useMutation({
    mutationFn: () =>
      existing
        ? listingsApi.update(existing.id, input())
        : listingsApi.create({
            ...input(),
            listingType: type,
            medicineId: type === "Medicine" ? (medicine?.id ?? null) : null,
            equipmentTypeId: type === "Equipment" && equipmentTypeId ? equipmentTypeId : null,
          }),
    onSuccess: (saved) => {
      queryClient.setQueryData(keys.myListing(saved.id), saved);
      queryClient.invalidateQueries({ queryKey: keys.listings });
      toast(existing ? t.common.saved : t.listings.created);
      navigate(`/listings/${saved.id}`);
    },
  });
  const err = save.error;

  return (
    <div className="page page--form">
      <DonationsNav />
      <PageHeader title={existing ? t.listings.editTitle : t.listings.newTitle} />
      <form
        className="form"
        noValidate
        onSubmit={(e) => {
          e.preventDefault();
          save.mutate();
        }}
      >
        {existing ? (
          <h2 className="form__item">
            <bdi>{existing.itemName}</bdi>
          </h2>
        ) : (
          <fieldset className="form__group">
            <Choice
              name="listingType"
              legend={t.listings.whatType}
              value={type}
              onChange={setType}
              options={[
                { value: "Medicine", label: t.enums.listingType.Medicine },
                { value: "Equipment", label: t.enums.listingType.Equipment },
              ]}
            />
            {type === "Medicine" ? (
              <>
                <FilePicker
                  label={scanPack.isPending ? t.listings.scanning : t.listings.scan}
                  accept="image/jpeg,image/png,image/webp"
                  capture="environment"
                  onFile={(f) => f && scanPack.mutate(f)}
                />
                <ErrorNotice error={scanPack.error} />
                {scan && <ScanResult scan={scan} onPick={async (id) => setMedicine(await catalogApi.medicine(id))} />}
                <MedicinePicker
                  value={medicine}
                  onChange={setMedicine}
                  label={t.listings.medicine}
                  error={fieldError(err, "medicineId")}
                />
              </>
            ) : (
              <Field label={t.listings.equipmentType} error={fieldError(err, "equipmentTypeId")}>
                <Select
                  value={equipmentTypeId}
                  onChange={(e) => setEquipmentTypeId(e.target.value ? Number(e.target.value) : "")}
                >
                  <option value="">{t.forms.pickOne}</option>
                  {equipment.data?.map((et) => (
                    <option key={et.id} value={et.id}>
                      {et.name}
                    </option>
                  ))}
                </Select>
              </Field>
            )}
          </fieldset>
        )}

        <fieldset className="form__group">
          <div className="form__pair">
            <Field label={t.listings.quantity} error={fieldError(err, "quantity")}>
              <Input
                type="number"
                inputMode="numeric"
                min={1}
                max={1000}
                value={quantity}
                onChange={(e) => setQuantity(Number(e.target.value) || 1)}
              />
            </Field>
            {type === "Medicine" && (
              <Field label={t.listings.expiry} hint={t.listings.expiryHint} error={fieldError(err, "expiryDate")}>
                <Input type="date" value={expiryDate} onChange={(e) => setExpiryDate(e.target.value)} />
              </Field>
            )}
          </div>
          <Field label={t.listings.condition} error={fieldError(err, "condition")}>
            <Input
              maxLength={200}
              placeholder={t.listings.conditionPlaceholder}
              value={condition}
              onChange={(e) => setCondition(e.target.value)}
            />
          </Field>
        </fieldset>

        <fieldset className="form__group">
          <Choice
            name="handover"
            legend={t.listings.handover}
            value={method}
            onChange={setMethod}
            options={(["InPerson", "Pickup", "PartnerPharmacy"] as const)
              .filter((m) => !coldChain || m === "PartnerPharmacy")
              .map((m) => ({ value: m, label: t.enums.handover[m] }))}
          />
          {coldChain && <Notice>{t.listings.coldChainNote}</Notice>}
          {method === "PartnerPharmacy" && (
            <Field label={t.listings.partnerId} hint={t.listings.partnerHint} error={fieldError(err, "partnerId")}>
              <Input
                inputMode="numeric"
                dir="ltr"
                value={partnerId}
                onChange={(e) => setPartnerId(e.target.value.replace(/\D/g, ""))}
              />
            </Field>
          )}
        </fieldset>

        <fieldset className="form__group">
          <div className="form__pair">
            <Field label={t.listings.governorate} error={fieldError(err, "governorate")}>
              <GovernorateSelect value={place.governorate} onChange={place.setGovernorate} />
            </Field>
            <Field label={t.listings.districtLabel} hint={t.listings.districtHint} error={fieldError(err, "district")}>
              <Input maxLength={100} value={district} onChange={(e) => setDistrict(e.target.value)} />
            </Field>
          </div>
          <Field label={t.listings.location} hint={t.listings.locationHint} error={fieldError(err, "location")}>
            <Textarea rows={2} maxLength={500} value={address} onChange={(e) => setAddress(e.target.value)} />
          </Field>
          <LocateButton label={t.blood.useLocation} onLocated={place.setCoords} />
          {!place.precise && <p className="hint">{t.blood.usingGovernorate}</p>}
        </fieldset>

        <ErrorNotice error={err} />
        <div className="form__actions">
          <Button type="submit" variant="primary" busy={save.isPending}>
            {existing ? t.common.save : t.listings.donate}
          </Button>
          <Button onClick={() => navigate(-1)}>{t.common.cancel}</Button>
        </div>
      </form>
    </div>
  );
}

function ScanResult({ scan, onPick }: { scan: PackScanDto; onPick: (id: number) => void }) {
  const { t, date } = useI18n();
  return (
    <Notice>
      <p>{scan.medicineName ? t.listings.scanResult(scan.medicineName) : t.listings.scanNoMatch}</p>
      {scan.expiryDate && <p>{t.listings.scanExpiry(date(scan.expiryDate))}</p>}
      {!scan.medicineId && scan.candidates.length > 0 && (
        <>
          <p>{t.listings.candidates}</p>
          <div className="row row--tight">
            {scan.candidates.map((c) => (
              <Button key={c.id} variant="quiet" onClick={() => onPick(c.id)}>
                <bdi>{c.brandName}</bdi>
              </Button>
            ))}
          </div>
        </>
      )}
    </Notice>
  );
}
