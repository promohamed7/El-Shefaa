// The account (BE1): roles, health profile, family members, phone verification, doctor and partner profiles,
// verification documents, and signing out.
import { useState } from "react";
import { useNavigate } from "react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { PencilSimple, Trash } from "@phosphor-icons/react";
import { ApiError } from "@/api/client";
import { dependentsApi, otpApi, profileApi, verificationApi } from "@/api/account";
import { keys } from "@/api/keys";
import type { Dependent, HealthProfile, PartnerType } from "@/api/types";
import { useAuth } from "@/auth/useSession";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Check, Choice, Field, Input, Textarea } from "@/ui/controls";
import { ConfirmButton } from "@/ui/Dialog";
import { Chip, ErrorNotice, Notice, QueryState, Skeleton, fieldError, useErrorToast, useToast } from "@/ui/feedback";
import { Facts, PageHeader, Section } from "@/ui/layout";
import { BloodTypeSelect, LocateButton, SpecialtySelect, type Coords } from "@/ui/pickers";
import { partnerNumber } from "@/features/partner/partnerNumber";

export function AccountPage() {
  const { t } = useI18n();
  const { session, signOut, refreshRoles } = useAuth();
  const navigate = useNavigate();
  const toast = useToast();
  const refresh = useMutation({
    mutationFn: refreshRoles,
    onSuccess: (ok) => (ok ? toast(t.account.refreshed) : toast(t.auth.sessionEnded, "alert")),
  });
  if (!session) return null;

  return (
    <div className="page page--form">
      <PageHeader
        title={t.account.title}
        actions={
          <Button
            variant="quiet"
            onClick={() => {
              signOut();
              navigate("/");
            }}
          >
            {t.nav.signOut}
          </Button>
        }
      />
      <Section>
        <Facts
          items={[
            { label: t.account.email, value: <bdi>{session.email}</bdi> },
            {
              label: t.account.roles,
              value: (
                <span className="row row--tight">
                  {session.roles.map((r) => (
                    <Chip key={r}>{t.enums.role[r]}</Chip>
                  ))}
                </span>
              ),
            },
          ]}
        />
        <p className="hint">{t.account.rolesHint}</p>
        <Button variant="quiet" busy={refresh.isPending} onClick={() => refresh.mutate()}>
          {t.account.refreshRoles}
        </Button>
      </Section>
      <HealthSection />
      <DependentsSection />
      <PhoneSection />
      {!session.roles.includes("Doctor") && <DoctorSection />}
      {!session.roles.includes("Partner") && <PartnerSection userId={session.userId} />}
      <VerificationSection />
    </div>
  );
}

function HealthSection() {
  const { t } = useI18n();
  const health = useQuery({ queryKey: keys.health, queryFn: profileApi.health, retry: false });
  const missing = health.error instanceof ApiError && health.error.status === 404;
  return (
    <Section title={t.account.health.title} id="health">
      <p className="meta">{t.account.health.lead}</p>
      {health.isPending ? (
        <Skeleton lines={3} />
      ) : health.data || missing ? (
        <HealthForm existing={health.data} />
      ) : (
        <ErrorNotice error={health.error} onRetry={() => health.refetch()} />
      )}
    </Section>
  );
}

function HealthForm({ existing }: { existing?: HealthProfile }) {
  const { t } = useI18n();
  const queryClient = useQueryClient();
  const toast = useToast();
  const [bloodType, setBloodType] = useState(existing?.bloodType ?? "");
  const [chronic, setChronic] = useState(existing?.chronicConditions ?? "");
  const [medications, setMedications] = useState(existing?.currentMedications ?? "");
  const [isPrivate, setPrivate] = useState(existing?.isPrivate ?? true);
  const save = useMutation({
    mutationFn: () =>
      profileApi.saveHealth({
        bloodType: bloodType || null,
        chronicConditions: chronic.trim() || null,
        currentMedications: medications.trim() || null,
        isPrivate,
      }),
    onSuccess: (saved) => {
      queryClient.setQueryData(keys.health, saved);
      toast(t.common.saved);
    },
  });
  const err = save.error;
  return (
    <form
      className="stack"
      onSubmit={(e) => {
        e.preventDefault();
        save.mutate();
      }}
    >
      <Field label={t.account.health.bloodType} optional={t.common.optional} error={fieldError(err, "bloodType")}>
        <BloodTypeSelect value={bloodType} onChange={setBloodType} allowEmpty={t.common.unknown} />
      </Field>
      <Field label={t.account.health.chronic} optional={t.common.optional} error={fieldError(err, "chronicConditions")}>
        <Textarea rows={2} maxLength={1000} value={chronic} onChange={(e) => setChronic(e.target.value)} />
      </Field>
      <Field
        label={t.account.health.medications}
        optional={t.common.optional}
        error={fieldError(err, "currentMedications")}
      >
        <Textarea rows={2} maxLength={1000} value={medications} onChange={(e) => setMedications(e.target.value)} />
      </Field>
      <Check label={t.account.health.private} checked={isPrivate} onChange={(e) => setPrivate(e.target.checked)} />
      <ErrorNotice error={err} />
      <div>
        <Button type="submit" variant="primary" busy={save.isPending}>
          {t.common.save}
        </Button>
      </div>
    </form>
  );
}

function DependentsSection() {
  const { t } = useI18n();
  const queryClient = useQueryClient();
  const dependents = useQuery({ queryKey: keys.dependents, queryFn: dependentsApi.list });
  const [name, setName] = useState("");
  const add = useMutation({
    mutationFn: () => dependentsApi.add(name.trim()),
    onSuccess: () => {
      setName("");
      queryClient.invalidateQueries({ queryKey: keys.dependents });
    },
  });
  return (
    <Section title={t.account.dependents.title} id="dependents">
      <p className="meta">{t.account.dependents.lead}</p>
      <QueryState
        query={dependents}
        skeleton={<Skeleton lines={2} />}
        empty={(list) => list.length === 0 && <p className="meta">{t.account.dependents.empty}</p>}
      >
        {(list) => (
          <ul className="rows">
            {list.map((d) => (
              <DependentRow key={d.id} dependent={d} />
            ))}
          </ul>
        )}
      </QueryState>
      <form
        className="row row--end-align"
        onSubmit={(e) => {
          e.preventDefault();
          add.mutate();
        }}
      >
        <Field label={t.account.dependents.name} error={fieldError(add.error, "name")}>
          <Input maxLength={100} value={name} onChange={(e) => setName(e.target.value)} />
        </Field>
        <Button type="submit" busy={add.isPending} disabled={!name.trim()}>
          {t.account.dependents.add}
        </Button>
      </form>
      {!fieldError(add.error, "name") && <ErrorNotice error={add.error} />}
    </Section>
  );
}

function DependentRow({ dependent }: { dependent: Dependent }) {
  const { t } = useI18n();
  const queryClient = useQueryClient();
  const errorToast = useErrorToast();
  const [editing, setEditing] = useState(false);
  const [name, setName] = useState(dependent.name);
  const refresh = () => queryClient.invalidateQueries({ queryKey: keys.dependents });
  const rename = useMutation({
    mutationFn: () => dependentsApi.rename(dependent.id, name.trim()),
    onSuccess: () => {
      setEditing(false);
      refresh();
    },
    onError: errorToast,
  });
  const remove = useMutation({
    mutationFn: () => dependentsApi.remove(dependent.id),
    onSuccess: refresh,
    onError: errorToast,
  });

  if (editing) {
    return (
      <li className="rows__item rows__item--static">
        <form
          className="row row--end-align rows__main"
          onSubmit={(e) => {
            e.preventDefault();
            rename.mutate();
          }}
        >
          <Field label={t.account.dependents.name}>
            <Input maxLength={100} value={name} onChange={(e) => setName(e.target.value)} autoFocus />
          </Field>
          <Button type="submit" busy={rename.isPending} disabled={!name.trim()}>
            {t.common.save}
          </Button>
          <Button variant="quiet" onClick={() => setEditing(false)}>
            {t.common.cancel}
          </Button>
        </form>
      </li>
    );
  }
  return (
    <li className="rows__item rows__item--static">
      <span className="rows__main">
        <bdi>{dependent.name}</bdi>
      </span>
      <span className="rows__side">
        <button
          type="button"
          className="icon-btn"
          aria-label={`${t.common.edit} ${dependent.name}`}
          onClick={() => setEditing(true)}
        >
          <PencilSimple size={20} aria-hidden="true" />
        </button>
        <ConfirmButton
          variant="quiet"
          label={t.common.delete}
          question={t.account.dependents.removeConfirm(dependent.name)}
          busy={remove.isPending}
          onConfirm={() => remove.mutateAsync().catch(() => undefined)}
          icon={<Trash size={20} aria-hidden="true" />}
        />
      </span>
    </li>
  );
}

function PhoneSection() {
  const { t } = useI18n();
  const toast = useToast();
  const [phone, setPhone] = useState("");
  const [code, setCode] = useState("");
  const send = useMutation({ mutationFn: () => otpApi.send(phone.trim()) });
  const verify = useMutation({
    mutationFn: () => otpApi.verify(phone.trim(), code.trim()),
    onSuccess: () => {
      toast(t.account.phone.verified);
      send.reset();
      setCode("");
    },
  });
  return (
    <Section title={t.account.phone.title} id="phone">
      <p className="meta">{t.account.phone.lead}</p>
      <form
        className="row row--end-align"
        onSubmit={(e) => {
          e.preventDefault();
          send.mutate();
        }}
      >
        <Field
          label={t.account.phone.number}
          hint={t.account.phone.numberHint}
          error={fieldError(send.error, "phoneNumber")}
        >
          <Input type="tel" dir="ltr" autoComplete="tel" value={phone} onChange={(e) => setPhone(e.target.value)} />
        </Field>
        <Button type="submit" busy={send.isPending} disabled={!phone.trim()}>
          {t.account.phone.sendCode}
        </Button>
      </form>
      {!fieldError(send.error, "phoneNumber") && <ErrorNotice error={send.error} />}
      {send.isSuccess && (
        <form
          className="row row--end-align"
          onSubmit={(e) => {
            e.preventDefault();
            verify.mutate();
          }}
        >
          <Field label={t.account.phone.code} hint={t.account.phone.codeSent} error={fieldError(verify.error, "code")}>
            <Input
              className="input--code"
              inputMode="numeric"
              autoComplete="one-time-code"
              dir="ltr"
              maxLength={6}
              value={code}
              onChange={(e) => setCode(e.target.value.replace(/\D/g, ""))}
            />
          </Field>
          <Button type="submit" busy={verify.isPending} disabled={code.length !== 6}>
            {t.account.phone.verify}
          </Button>
        </form>
      )}
      {!fieldError(verify.error, "code") && <ErrorNotice error={verify.error} />}
    </Section>
  );
}

function DoctorSection() {
  const { t } = useI18n();
  const toast = useToast();
  const [specialty, setSpecialty] = useState("");
  const [years, setYears] = useState("");
  const create = useMutation({
    mutationFn: () => profileApi.createDoctor(specialty, years ? Number(years) : null),
    onSuccess: () => toast(t.account.doctorProfile.created),
  });
  return (
    <Section title={t.account.doctorProfile.title} id="doctor">
      <p className="meta">{t.account.doctorProfile.lead}</p>
      {create.isSuccess ? (
        <Notice>{t.account.doctorProfile.created}</Notice>
      ) : (
        <form
          className="stack"
          onSubmit={(e) => {
            e.preventDefault();
            create.mutate();
          }}
        >
          <div className="form__pair">
            <Field label={t.account.doctorProfile.specialty} error={fieldError(create.error, "specialty")}>
              <SpecialtySelect value={specialty} onChange={setSpecialty} />
            </Field>
            <Field
              label={t.account.doctorProfile.experience}
              optional={t.common.optional}
              error={fieldError(create.error, "experienceYears")}
            >
              <Input
                inputMode="numeric"
                dir="ltr"
                maxLength={2}
                value={years}
                onChange={(e) => setYears(e.target.value.replace(/\D/g, ""))}
              />
            </Field>
          </div>
          <ErrorNotice error={create.error} />
          <div>
            <Button type="submit" busy={create.isPending} disabled={!specialty}>
              {t.account.doctorProfile.create}
            </Button>
          </div>
        </form>
      )}
    </Section>
  );
}

function PartnerSection({ userId }: { userId: string }) {
  const { t } = useI18n();
  const [type, setType] = useState<PartnerType>("Pharmacy");
  const [name, setName] = useState("");
  const [coords, setCoords] = useState<Coords | null>(null);
  const create = useMutation({
    mutationFn: () =>
      profileApi.createPartner({
        partnerType: type,
        name: name.trim(),
        locationLat: coords?.lat ?? null,
        locationLng: coords?.lng ?? null,
      }),
    onSuccess: (profile) => partnerNumber.set(userId, profile.id),
  });
  return (
    <Section title={t.account.partnerProfile.title} id="partner">
      <p className="meta">{t.account.partnerProfile.lead}</p>
      {create.data ? (
        <Notice tone="signal">{t.account.partnerProfile.created(create.data.id)}</Notice>
      ) : (
        <form
          className="stack"
          onSubmit={(e) => {
            e.preventDefault();
            create.mutate();
          }}
        >
          <Choice
            name="partnerType"
            legend={t.account.partnerProfile.type}
            value={type}
            onChange={setType}
            options={(["Pharmacy", "Charity", "Clinic"] as const).map((p) => ({
              value: p,
              label: t.enums.partnerType[p],
            }))}
          />
          <Field label={t.account.partnerProfile.name} error={fieldError(create.error, "name")}>
            <Input maxLength={200} value={name} onChange={(e) => setName(e.target.value)} />
          </Field>
          {coords ? (
            <p className="hint">{t.account.partnerProfile.located}</p>
          ) : (
            <LocateButton label={t.account.partnerProfile.useLocation} onLocated={setCoords} />
          )}
          <ErrorNotice error={create.error} />
          <div>
            <Button type="submit" busy={create.isPending} disabled={!name.trim()}>
              {t.account.partnerProfile.create}
            </Button>
          </div>
        </form>
      )}
    </Section>
  );
}

function VerificationSection() {
  const { t } = useI18n();
  const [url, setUrl] = useState("");
  const submit = useMutation({ mutationFn: () => verificationApi.submit(url.trim()) });
  return (
    <Section title={t.account.verification.title} id="verification">
      <p className="meta">{t.account.verification.lead}</p>
      {submit.isSuccess ? (
        <Notice>{t.account.verification.submitted}</Notice>
      ) : (
        <form
          className="row row--end-align"
          onSubmit={(e) => {
            e.preventDefault();
            submit.mutate();
          }}
        >
          <Field
            label={t.account.verification.url}
            hint={t.account.verification.urlHint}
            error={fieldError(submit.error, "fileUrl")}
          >
            <Input
              type="url"
              dir="ltr"
              inputMode="url"
              placeholder="https://"
              value={url}
              onChange={(e) => setUrl(e.target.value)}
            />
          </Field>
          <Button type="submit" busy={submit.isPending} disabled={!url.trim().startsWith("https://")}>
            {t.account.verification.submit}
          </Button>
        </form>
      )}
      {!fieldError(submit.error, "fileUrl") && <ErrorNotice error={submit.error} />}
    </Section>
  );
}
