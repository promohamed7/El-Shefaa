// Administration (BE1-09, 10, 11): verification documents, reports, user status and the audit log.
// The overview is in OverviewPage.tsx and the catalog in CatalogPages.tsx.
import { useState } from "react";
import { Link } from "react-router";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowSquareOut, MagnifyingGlass } from "@phosphor-icons/react";
import { adminApi } from "@/api/account";
import { keys } from "@/api/keys";
import type { AccountStatus, Report, UserSummary, VerificationDocument } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Field, Input, Select, Textarea } from "@/ui/controls";
import { Dialog } from "@/ui/Dialog";
import { Chip, Empty, ErrorNotice, QueryState, useErrorToast, useToast } from "@/ui/feedback";
import { PageHeader } from "@/ui/layout";
import { AdminNav } from "./AdminNav";

function Id({ value }: { value: string }) {
  return (
    <code className="id" dir="ltr" title={value}>
      {value.slice(0, 8)}
    </code>
  );
}

/** Shows who is behind a user id: the name (and email on hover), falling back to the short id. */
function Person({ userId }: { userId: string }) {
  const user = useQuery({ queryKey: keys.adminUser(userId), queryFn: () => adminApi.user(userId), staleTime: 300_000 });
  const name = user.data?.fullName || user.data?.email;
  if (!name) return <Id value={userId} />;
  return (
    <bdi className="person" title={user.data?.email ?? userId}>
      {name}
    </bdi>
  );
}

export function AdminVerificationsPage() {
  const { t } = useI18n();
  const docs = useQuery({ queryKey: keys.adminVerifications, queryFn: adminApi.pendingVerifications });
  return (
    <div className="page">
      <AdminNav />
      <PageHeader title={t.admin.tabs.verifications} lead={t.admin.verificationsLead} />
      <QueryState query={docs} empty={(list) => list.length === 0 && <Empty>{t.admin.verificationsEmpty}</Empty>}>
        {(list) => (
          <ul className="list">
            {list.map((d) => (
              <VerificationItem key={d.id} doc={d} />
            ))}
          </ul>
        )}
      </QueryState>
    </div>
  );
}

function VerificationItem({ doc }: { doc: VerificationDocument }) {
  const { t, ago } = useI18n();
  const queryClient = useQueryClient();
  const toast = useToast();
  const [rejecting, setRejecting] = useState(false);
  const [reason, setReason] = useState("");
  const decide = useMutation({
    mutationFn: (approve: boolean) => adminApi.decideVerification(doc.id, approve, approve ? null : reason.trim()),
    onSuccess: () => {
      toast(t.admin.decided);
      setRejecting(false);
      queryClient.invalidateQueries({ queryKey: keys.adminVerifications });
      queryClient.invalidateQueries({ queryKey: keys.impact });
    },
  });
  return (
    <li className="card stack stack--tight">
      <div className="row row--between">
        <span className="meta">
          {t.admin.user}: <Person userId={doc.userId} />
          {t.common.sep}
          {ago(doc.createdAt)}
        </span>
        <a className="btn btn--quiet" href={doc.fileUrl} target="_blank" rel="noreferrer noopener">
          <ArrowSquareOut size={20} aria-hidden="true" />
          <span>{t.admin.document}</span>
        </a>
      </div>
      <p className="meta" dir="ltr">
        <bdi>{doc.fileUrl}</bdi>
      </p>
      <div className="row">
        <Button busy={decide.isPending && decide.variables === true} onClick={() => decide.mutate(true)}>
          {t.admin.approve}
        </Button>
        <Button variant="quiet" onClick={() => setRejecting(true)}>
          {t.admin.reject}
        </Button>
      </div>
      {!rejecting && <ErrorNotice error={decide.error} />}
      <Dialog open={rejecting} onClose={() => setRejecting(false)} title={t.admin.reject}>
        <form
          className="stack"
          onSubmit={(e) => {
            e.preventDefault();
            decide.mutate(false);
          }}
        >
          <Field label={t.admin.rejectReason}>
            <Textarea rows={3} maxLength={500} value={reason} onChange={(e) => setReason(e.target.value)} />
          </Field>
          <ErrorNotice error={decide.error} />
          <div className="row row--end">
            <Button onClick={() => setRejecting(false)}>{t.common.cancel}</Button>
            <Button type="submit" variant="danger" busy={decide.isPending} disabled={!reason.trim()}>
              {t.admin.reject}
            </Button>
          </div>
        </form>
      </Dialog>
    </li>
  );
}

export function AdminReportsPage() {
  const { t } = useI18n();
  const reports = useQuery({ queryKey: keys.adminReports, queryFn: adminApi.openReports });
  return (
    <div className="page">
      <AdminNav />
      <PageHeader title={t.admin.tabs.reports} />
      <QueryState query={reports} empty={(list) => list.length === 0 && <Empty>{t.admin.reportsEmpty}</Empty>}>
        {(list) => (
          <ul className="list">
            {list.map((r) => (
              <ReportItem key={r.id} report={r} />
            ))}
          </ul>
        )}
      </QueryState>
    </div>
  );
}

function ReportTarget({ report }: { report: Report }) {
  const { t } = useI18n();
  const label = t.enums.reportTarget[report.targetType];
  if (report.targetType === "Listing")
    return (
      <Link to={`/listings/${report.targetId}`}>
        {label} #{report.targetId}
      </Link>
    );
  if (report.targetType === "User")
    return (
      <span>
        {label} <Person userId={report.targetId} />
      </span>
    );
  return (
    <span>
      {label} #<bdi>{report.targetId}</bdi>
    </span>
  );
}

function ReportItem({ report }: { report: Report }) {
  const { t, ago } = useI18n();
  const queryClient = useQueryClient();
  const toast = useToast();
  const errorToast = useErrorToast();
  const decide = useMutation({
    mutationFn: (uphold: boolean) => adminApi.decideReport(report.id, uphold),
    onSuccess: () => {
      toast(t.admin.decided);
      queryClient.invalidateQueries({ queryKey: keys.adminReports });
    },
    onError: errorToast,
  });
  return (
    <li className="card stack stack--tight">
      <div className="row row--between">
        <span>
          {t.admin.target}: <ReportTarget report={report} />
        </span>
        <span className="meta">{ago(report.createdAt)}</span>
      </div>
      <p className="quote" dir="auto">
        {report.reason}
      </p>
      <p className="meta">
        {t.admin.reporter}: <Person userId={report.reporterId} />
      </p>
      <div className="row">
        <Button busy={decide.isPending && decide.variables === true} onClick={() => decide.mutate(true)}>
          {t.admin.uphold}
        </Button>
        <Button
          variant="quiet"
          busy={decide.isPending && decide.variables === false}
          onClick={() => decide.mutate(false)}
        >
          {t.admin.dismiss}
        </Button>
      </div>
    </li>
  );
}

const ACCOUNT_STATUSES: AccountStatus[] = ["Active", "Warned", "Suspended", "Blocked"];
const STATUS_TONE = { Active: "default", Warned: "default", Suspended: "alert", Blocked: "alert" } as const;

export function AdminUsersPage() {
  const { t } = useI18n();
  const [text, setText] = useState("");
  const [search, setSearch] = useState("");
  const users = useQuery({ queryKey: keys.adminUsers(search), queryFn: () => adminApi.users(search || undefined) });
  return (
    <div className="page">
      <AdminNav />
      <PageHeader title={t.admin.tabs.users} />
      <form
        className="filters"
        role="search"
        onSubmit={(e) => {
          e.preventDefault();
          setSearch(text.trim());
        }}
      >
        <div className="filters__search">
          <Field label={t.admin.usersSearch}>
            <Input type="search" value={text} onChange={(e) => setText(e.target.value)} />
          </Field>
          <Button type="submit" icon={<MagnifyingGlass size={20} aria-hidden="true" />}>
            {t.common.search}
          </Button>
        </div>
      </form>
      <QueryState query={users} empty={(list) => list.length === 0 && <Empty>{t.admin.usersEmpty}</Empty>}>
        {(list) => (
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th scope="col">{t.admin.user}</th>
                  <th scope="col">{t.admin.trust}</th>
                  <th scope="col">{t.admin.status}</th>
                  <th scope="col">{t.admin.setStatus}</th>
                </tr>
              </thead>
              <tbody>
                {list.map((u) => (
                  <UserRow key={u.id} user={u} />
                ))}
              </tbody>
            </table>
          </div>
        )}
      </QueryState>
    </div>
  );
}

function UserRow({ user }: { user: UserSummary }) {
  const { t } = useI18n();
  const queryClient = useQueryClient();
  const errorToast = useErrorToast();
  const set = useMutation({
    mutationFn: (status: AccountStatus) => adminApi.setStatus(user.id, status),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["admin", "users"] }),
    onError: errorToast,
  });
  return (
    <tr>
      <td>
        <strong>
          <bdi>{user.fullName ?? t.common.unknown}</bdi>
        </strong>
        <span className="meta table__sub" dir="ltr">
          {user.email}
        </span>
      </td>
      <td>
        <bdi>{user.trustScore.toFixed(1)}</bdi>
      </td>
      <td>
        <Chip tone={STATUS_TONE[user.status]}>{t.enums.accountStatus[user.status]}</Chip>
      </td>
      <td>
        <Select
          aria-label={`${t.admin.setStatus}: ${user.fullName ?? user.email ?? user.id}`}
          value={user.status}
          disabled={set.isPending}
          onChange={(e) => set.mutate(e.target.value as AccountStatus)}
        >
          {ACCOUNT_STATUSES.map((s) => (
            <option key={s} value={s}>
              {t.enums.accountStatus[s]}
            </option>
          ))}
        </Select>
      </td>
    </tr>
  );
}

export function AdminAuditPage() {
  const { t, dateTime } = useI18n();
  const logs = useQuery({ queryKey: keys.adminAudit, queryFn: () => adminApi.auditLogs(200) });
  return (
    <div className="page">
      <AdminNav />
      <PageHeader title={t.admin.tabs.audit} />
      <QueryState query={logs} empty={(list) => list.length === 0 && <Empty>{t.admin.auditEmpty}</Empty>}>
        {(list) => (
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th scope="col">{t.admin.when}</th>
                  <th scope="col">{t.admin.action}</th>
                  <th scope="col">{t.admin.entity}</th>
                  <th scope="col">{t.admin.user}</th>
                </tr>
              </thead>
              <tbody>
                {list.map((l) => (
                  <tr key={l.id}>
                    <td>{dateTime(l.timestamp)}</td>
                    <td dir="ltr">
                      <bdi>{l.action}</bdi>
                    </td>
                    <td dir="ltr">
                      <bdi>
                        {l.entityType} #{l.entityId}
                      </bdi>
                    </td>
                    <td>
                      <Person userId={l.userId} />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </QueryState>
    </div>
  );
}
