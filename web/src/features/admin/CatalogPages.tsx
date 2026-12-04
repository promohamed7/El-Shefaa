// Catalog administration (US-018, BE2-16): the banned list, medicines and categories.
// A ban is the one change here that reaches people: it cancels every open listing of a medicine that contains the
// ingredient, so the dialog says how many medicines that touches before the admin confirms.
import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { MagnifyingGlass, Plus, Trash } from "@phosphor-icons/react";
import { catalogAdminApi, catalogApi } from "@/api/donations";
import { keys } from "@/api/keys";
import type { CategoryDto, IngredientDto, MedicineDto, SaveMedicineRequest } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Check, Field, Input, Select } from "@/ui/controls";
import { ConfirmButton, Dialog } from "@/ui/Dialog";
import { Chip, Empty, ErrorNotice, Notice, QueryState, fieldError, useErrorToast, useToast } from "@/ui/feedback";
import { PageHeader, Section } from "@/ui/layout";
import { AdminNav } from "./AdminNav";

/** Everything a catalog change can show up in: the admin lists, public search and the audit log. */
function useCatalogChanged() {
  const queryClient = useQueryClient();
  return () => {
    queryClient.invalidateQueries({ queryKey: ["admin", "ingredients"] });
    queryClient.invalidateQueries({ queryKey: ["catalog"] });
    queryClient.invalidateQueries({ queryKey: keys.adminAudit });
  };
}

// ---------- Banned list ----------

export function AdminIngredientsPage() {
  const { t } = useI18n();
  const [text, setText] = useState("");
  const [search, setSearch] = useState("");
  const banned = useQuery({
    queryKey: keys.adminIngredients("", true),
    queryFn: () => catalogAdminApi.ingredients(undefined, true),
  });
  const found = useQuery({
    queryKey: keys.adminIngredients(search, false),
    queryFn: () => catalogAdminApi.ingredients(search, false),
    enabled: search.length > 0,
  });

  return (
    <div className="page">
      <AdminNav />
      <PageHeader title={t.admin.tabs.ingredients} lead={t.admin.catalog.bannedLead} />

      <Section title={t.admin.catalog.bannedNow}>
        <QueryState query={banned} empty={(l) => l.length === 0 && <Empty>{t.admin.catalog.bannedEmpty}</Empty>}>
          {(list) => (
            <ul className="rows">
              {list.map((i) => (
                <IngredientRow key={i.id} ingredient={i} />
              ))}
            </ul>
          )}
        </QueryState>
      </Section>

      <Section title={t.admin.catalog.banTitle}>
        <form
          className="filters"
          role="search"
          onSubmit={(e) => {
            e.preventDefault();
            setSearch(text.trim());
          }}
        >
          <div className="filters__search">
            <Field label={t.admin.catalog.ingredientSearch}>
              <Input type="search" dir="auto" value={text} onChange={(e) => setText(e.target.value)} />
            </Field>
            <Button type="submit" icon={<MagnifyingGlass size={20} aria-hidden="true" />}>
              {t.common.search}
            </Button>
          </div>
        </form>
        {search && (
          <QueryState
            query={found}
            empty={(l) => l.length === 0 && <Empty>{t.admin.catalog.ingredientNone(search)}</Empty>}
          >
            {(list) => (
              <ul className="rows">
                {list.map((i) => (
                  <IngredientRow key={i.id} ingredient={i} />
                ))}
              </ul>
            )}
          </QueryState>
        )}
      </Section>

      <AddIngredient />
    </div>
  );
}

function IngredientRow({ ingredient: i }: { ingredient: IngredientDto }) {
  const { t } = useI18n();
  const toast = useToast();
  const errorToast = useErrorToast();
  const changed = useCatalogChanged();
  const ban = useMutation({
    mutationFn: () => catalogAdminApi.ban(i.id),
    onSuccess: (r) => {
      toast(t.admin.catalog.banned(i.name, r.cancelledListings));
      changed();
    },
    onError: errorToast,
  });
  const unban = useMutation({
    mutationFn: () => catalogAdminApi.unban(i.id),
    onSuccess: () => {
      toast(t.admin.catalog.unbanned(i.name));
      changed();
    },
    onError: errorToast,
  });
  return (
    <li className="rows__item">
      <div className="rows__item--static">
        <span className="rows__main">
          <strong dir="ltr">
            <bdi>{i.name}</bdi>
          </strong>
          <span className="meta">{t.admin.catalog.inMedicines(i.medicineCount)}</span>
        </span>
        <span className="rows__side">
          {i.isBanned && <Chip tone="alert">{t.admin.catalog.bannedChip}</Chip>}
          {i.isBanned ? (
            <ConfirmButton
              variant="quiet"
              label={t.admin.catalog.unban}
              question={t.admin.catalog.unbanQuestion(i.name)}
              busy={unban.isPending}
              onConfirm={() => unban.mutateAsync().catch(() => undefined)}
            />
          ) : (
            <ConfirmButton
              variant="danger"
              label={t.admin.catalog.ban}
              question={t.admin.catalog.banQuestion(i.name, i.medicineCount)}
              busy={ban.isPending}
              onConfirm={() => ban.mutateAsync().catch(() => undefined)}
            />
          )}
        </span>
      </div>
    </li>
  );
}

function AddIngredient() {
  const { t } = useI18n();
  const toast = useToast();
  const changed = useCatalogChanged();
  const [name, setName] = useState("");
  const add = useMutation({
    mutationFn: () => catalogAdminApi.addIngredient(name.trim()),
    onSuccess: (i) => {
      toast(t.admin.catalog.ingredientAdded(i.name));
      setName("");
      changed();
    },
  });
  return (
    <Section title={t.admin.catalog.addIngredient}>
      <form
        className="form__group stack"
        onSubmit={(e) => {
          e.preventDefault();
          add.mutate();
        }}
      >
        {add.error && !fieldError(add.error, "name") && <ErrorNotice error={add.error} />}
        <Field
          label={t.admin.catalog.ingredientName}
          hint={t.admin.catalog.ingredientHint}
          error={fieldError(add.error, "name")}
        >
          <Input dir="ltr" required value={name} onChange={(e) => setName(e.target.value)} />
        </Field>
        <div className="row">
          <Button type="submit" busy={add.isPending} disabled={!name.trim()}>
            {t.admin.catalog.addIngredient}
          </Button>
        </div>
      </form>
    </Section>
  );
}

// ---------- Medicines and categories ----------

export function AdminCatalogPage() {
  const { t } = useI18n();
  const [text, setText] = useState("");
  const [search, setSearch] = useState("");
  const [editing, setEditing] = useState<MedicineDto | "new" | null>(null);
  const medicines = useQuery({
    queryKey: keys.medicines(`admin:${search}`),
    queryFn: () => catalogApi.medicines(search || undefined, undefined, 1, 50),
  });

  return (
    <div className="page">
      <AdminNav />
      <PageHeader
        title={t.admin.tabs.catalog}
        lead={t.admin.catalog.catalogLead}
        actions={
          <Button variant="primary" icon={<Plus size={20} aria-hidden="true" />} onClick={() => setEditing("new")}>
            {t.admin.catalog.addMedicine}
          </Button>
        }
      />

      <Section title={t.admin.catalog.medicines}>
        <form
          className="filters"
          role="search"
          onSubmit={(e) => {
            e.preventDefault();
            setSearch(text.trim());
          }}
        >
          <div className="filters__search">
            <Field label={t.admin.catalog.medicineSearch}>
              <Input type="search" dir="auto" value={text} onChange={(e) => setText(e.target.value)} />
            </Field>
            <Button type="submit" icon={<MagnifyingGlass size={20} aria-hidden="true" />}>
              {t.common.search}
            </Button>
          </div>
        </form>
        <QueryState query={medicines} empty={(l) => l.length === 0 && <Empty>{t.admin.catalog.medicinesEmpty}</Empty>}>
          {(list) => (
            <ul className="rows">
              {list.map((m) => (
                <li key={m.id} className="rows__item">
                  <button type="button" className="rows__link" onClick={() => setEditing(m)}>
                    <span className="rows__main">
                      <strong dir="ltr">
                        <bdi>{m.brandName}</bdi>
                      </strong>
                      <span className="meta" dir="ltr">
                        <bdi>{m.ingredients.map((i) => `${i.name} ${i.strength}`).join(" + ")}</bdi>
                      </span>
                    </span>
                    <span className="rows__side">
                      <Chip tone="quiet">{m.categoryName}</Chip>
                      {m.requiresPrescription && <Chip>{t.admin.catalog.prescription}</Chip>}
                      {m.isColdChain && <Chip>{t.admin.catalog.coldChain}</Chip>}
                    </span>
                  </button>
                </li>
              ))}
            </ul>
          )}
        </QueryState>
      </Section>

      <Categories />

      {editing && <MedicineDialog medicine={editing === "new" ? null : editing} onClose={() => setEditing(null)} />}
    </div>
  );
}

interface IngredientLine {
  key: number;
  activeIngredientId: number | "";
  strength: string;
}

let lineKey = 0;
const line = (activeIngredientId: number | "" = "", strength = ""): IngredientLine => ({
  key: ++lineKey,
  activeIngredientId,
  strength,
});

function MedicineDialog({ medicine, onClose }: { medicine: MedicineDto | null; onClose: () => void }) {
  const { t } = useI18n();
  const toast = useToast();
  const changed = useCatalogChanged();
  const categories = useQuery({ queryKey: keys.categories, queryFn: catalogApi.categories });
  const ingredients = useQuery({
    queryKey: keys.adminIngredients(""),
    queryFn: () => catalogAdminApi.ingredients(),
  });
  const [brandName, setBrandName] = useState(medicine?.brandName ?? "");
  const [categoryId, setCategoryId] = useState<number | "">(medicine?.categoryId ?? "");
  const [isColdChain, setColdChain] = useState(medicine?.isColdChain ?? false);
  const [lines, setLines] = useState<IngredientLine[]>(
    medicine ? medicine.ingredients.map((i) => line(i.activeIngredientId, i.strength)) : [line()],
  );

  const save = useMutation({
    mutationFn: () => {
      const body: SaveMedicineRequest = {
        brandName: brandName.trim(),
        categoryId: Number(categoryId),
        isColdChain,
        ingredients: lines.map((l) => ({
          activeIngredientId: Number(l.activeIngredientId),
          strength: l.strength.trim(),
        })),
      };
      return medicine ? catalogAdminApi.updateMedicine(medicine.id, body) : catalogAdminApi.addMedicine(body);
    },
    onSuccess: (m) => {
      toast(medicine ? t.admin.catalog.medicineSaved(m.brandName) : t.admin.catalog.medicineAdded(m.brandName));
      changed();
      onClose();
    },
  });

  const chosen = lines.map((l) => l.activeIngredientId).filter((id) => id !== "");
  const bannedPicked = (ingredients.data ?? []).filter((i) => i.isBanned && chosen.includes(i.id));
  const complete =
    brandName.trim() && categoryId !== "" && lines.every((l) => l.activeIngredientId !== "" && l.strength.trim());
  const update = (key: number, patch: Partial<IngredientLine>) =>
    setLines((ls) => ls.map((l) => (l.key === key ? { ...l, ...patch } : l)));
  const formError = save.error;

  return (
    <Dialog open onClose={onClose} title={medicine ? t.admin.catalog.editMedicine : t.admin.catalog.addMedicine}>
      <form
        className="stack"
        noValidate
        onSubmit={(e) => {
          e.preventDefault();
          save.mutate();
        }}
      >
        {formError && <ErrorNotice error={formError} />}
        <Field label={t.admin.catalog.brandName} error={fieldError(formError, "brandName")}>
          <Input dir="ltr" required value={brandName} onChange={(e) => setBrandName(e.target.value)} />
        </Field>
        <Field label={t.listings.category} error={fieldError(formError, "categoryId")}>
          <Select value={categoryId} onChange={(e) => setCategoryId(e.target.value ? Number(e.target.value) : "")}>
            <option value="">{t.forms.pickOne}</option>
            {categories.data?.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
                {c.requiresPrescription ? ` (${t.admin.catalog.prescription})` : ""}
              </option>
            ))}
          </Select>
        </Field>
        <Check
          label={t.admin.catalog.coldChain}
          hint={t.admin.catalog.coldChainHint}
          checked={isColdChain}
          onChange={(e) => setColdChain(e.target.checked)}
        />

        <fieldset className="stack stack--tight">
          <legend>{t.admin.catalog.ingredients}</legend>
          <p className="meta">{t.admin.catalog.strengthHint}</p>
          {lines.map((l, index) => (
            <div key={l.key} className="ingredient-line">
              <Field label={t.admin.catalog.ingredientN(index + 1)}>
                <Select
                  value={l.activeIngredientId}
                  onChange={(e) => update(l.key, { activeIngredientId: e.target.value ? Number(e.target.value) : "" })}
                >
                  <option value="">{t.forms.pickOne}</option>
                  {ingredients.data?.map((i) => (
                    <option key={i.id} value={i.id} disabled={i.id !== l.activeIngredientId && chosen.includes(i.id)}>
                      {i.name}
                      {i.isBanned ? ` (${t.admin.catalog.bannedChip})` : ""}
                    </option>
                  ))}
                </Select>
              </Field>
              <Field label={t.admin.catalog.strength}>
                <Input
                  dir="ltr"
                  placeholder="500 mg"
                  value={l.strength}
                  onChange={(e) => update(l.key, { strength: e.target.value })}
                />
              </Field>
              {lines.length > 1 && (
                <Button
                  variant="quiet"
                  icon={<Trash size={20} aria-hidden="true" />}
                  aria-label={t.admin.catalog.removeIngredient(index + 1)}
                  onClick={() => setLines((ls) => ls.filter((x) => x.key !== l.key))}
                />
              )}
            </div>
          ))}
          <div className="row">
            <Button
              variant="quiet"
              icon={<Plus size={20} aria-hidden="true" />}
              onClick={() => setLines((ls) => [...ls, line()])}
            >
              {t.admin.catalog.addLine}
            </Button>
          </div>
        </fieldset>

        {bannedPicked.length > 0 && (
          <Notice tone="alert">
            {t.admin.catalog.containsBanned(bannedPicked.map((i) => i.name).join(t.common.sep))}
          </Notice>
        )}

        <div className="row">
          <Button type="submit" variant="primary" busy={save.isPending} disabled={!complete}>
            {medicine ? t.common.save : t.admin.catalog.addMedicine}
          </Button>
          <Button variant="quiet" onClick={onClose}>
            {t.common.cancel}
          </Button>
        </div>
      </form>
    </Dialog>
  );
}

function Categories() {
  const { t } = useI18n();
  const categories = useQuery({ queryKey: keys.categories, queryFn: catalogApi.categories });
  const [editing, setEditing] = useState<CategoryDto | "new" | null>(null);
  return (
    <Section
      title={t.admin.catalog.categories}
      actions={
        <Button icon={<Plus size={20} aria-hidden="true" />} onClick={() => setEditing("new")}>
          {t.admin.catalog.addCategory}
        </Button>
      }
    >
      <p className="meta">{t.admin.catalog.categoriesLead}</p>
      <QueryState query={categories}>
        {(list) => (
          <ul className="rows">
            {list.map((c) => (
              <li key={c.id} className="rows__item">
                <button type="button" className="rows__link" onClick={() => setEditing(c)}>
                  <span className="rows__main">
                    <strong dir="auto">{c.name}</strong>
                  </span>
                  <span className="rows__side">
                    {c.requiresPrescription ? (
                      <Chip>{t.admin.catalog.prescription}</Chip>
                    ) : (
                      <Chip tone="quiet">{t.admin.catalog.noPrescription}</Chip>
                    )}
                  </span>
                </button>
              </li>
            ))}
          </ul>
        )}
      </QueryState>
      {editing && <CategoryDialog category={editing === "new" ? null : editing} onClose={() => setEditing(null)} />}
    </Section>
  );
}

function CategoryDialog({ category, onClose }: { category: CategoryDto | null; onClose: () => void }) {
  const { t } = useI18n();
  const toast = useToast();
  const changed = useCatalogChanged();
  const [name, setName] = useState(category?.name ?? "");
  const [requiresPrescription, setRx] = useState(category?.requiresPrescription ?? false);
  const save = useMutation({
    mutationFn: () => {
      const body = { name: name.trim(), requiresPrescription };
      return category ? catalogAdminApi.updateCategory(category.id, body) : catalogAdminApi.addCategory(body);
    },
    onSuccess: (c) => {
      toast(t.admin.catalog.categorySaved(c.name));
      changed();
      onClose();
    },
  });
  return (
    <Dialog open onClose={onClose} title={category ? t.admin.catalog.editCategory : t.admin.catalog.addCategory}>
      <form
        className="stack"
        noValidate
        onSubmit={(e) => {
          e.preventDefault();
          save.mutate();
        }}
      >
        {save.error && !fieldError(save.error, "name") && <ErrorNotice error={save.error} />}
        <Field label={t.admin.catalog.categoryName} error={fieldError(save.error, "name")}>
          <Input dir="auto" required value={name} onChange={(e) => setName(e.target.value)} />
        </Field>
        <Check
          label={t.admin.catalog.prescription}
          hint={t.admin.catalog.prescriptionHint}
          checked={requiresPrescription}
          onChange={(e) => setRx(e.target.checked)}
        />
        <div className="row">
          <Button type="submit" variant="primary" busy={save.isPending} disabled={!name.trim()}>
            {t.common.save}
          </Button>
          <Button variant="quiet" onClick={onClose}>
            {t.common.cancel}
          </Button>
        </div>
      </form>
    </Dialog>
  );
}
