// The admin's start page (US-020): what waits on them first, then what the platform is doing.
import { Link } from "react-router";
import { useQuery } from "@tanstack/react-query";
import { adminApi, impactApi } from "@/api/account";
import { shortagesApi } from "@/api/care";
import { keys } from "@/api/keys";
import { useI18n } from "@/i18n/I18nProvider";
import { LinkButton } from "@/ui/controls";
import { Chip, Empty, QueryState, Skeleton } from "@/ui/feedback";
import { PageHeader, Section } from "@/ui/layout";
import { NextStep } from "@/ui/NextStep";
import { ShortageBars } from "@/features/shortages/ShortageBars";
import { AdminNav } from "./AdminNav";

const TOP_GOVERNORATES = 5;

export function AdminOverviewPage() {
  const { t, ago } = useI18n();
  const verifications = useQuery({ queryKey: keys.adminVerifications, queryFn: adminApi.pendingVerifications });
  const reports = useQuery({ queryKey: keys.adminReports, queryFn: adminApi.openReports });
  const impact = useQuery({ queryKey: keys.impact, queryFn: impactApi.get });
  const heatmap = useQuery({ queryKey: keys.heatmap(undefined), queryFn: () => shortagesApi.heatmap() });

  const queue = [
    { to: "/admin/verifications", label: t.admin.overview.verifications, count: verifications.data?.length },
    { to: "/admin/reports", label: t.admin.overview.reports, count: reports.data?.length },
  ];
  const first = queue.find((q) => (q.count ?? 0) > 0);
  const loaded = verifications.isSuccess && reports.isSuccess;

  return (
    <div className="page">
      <AdminNav />
      <PageHeader title={t.admin.tabs.overview} />

      {/* Verifications come first: a doctor or pharmacy cannot start until they are verified. */}
      {loaded &&
        (first ? (
          <NextStep
            title={first.label(first.count ?? 0)}
            actions={
              <LinkButton to={first.to} variant="primary">
                {t.admin.overview.open}
              </LinkButton>
            }
          >
            <p>
              {first.to === "/admin/verifications" ? t.admin.overview.verificationsWhy : t.admin.overview.reportsWhy}
            </p>
          </NextStep>
        ) : (
          <NextStep title={t.admin.overview.clearTitle}>
            <p>{t.admin.overview.clearBody}</p>
          </NextStep>
        ))}

      <div className="split">
        <Section title={t.admin.overview.waiting}>
          <ul className="rows">
            {queue.map((q) => {
              const count = q.count ?? 0;
              return (
                <li key={q.to} className={`rows__item${count > 0 ? " rows__item--turn" : ""}`}>
                  <Link to={q.to} className="rows__link">
                    <span className="rows__main">
                      <strong>{q.label(count)}</strong>
                    </span>
                    <span className="rows__side">
                      <Chip tone={count > 0 ? "signal" : "quiet"}>
                        {count > 0 ? t.admin.overview.yourTurn : t.admin.overview.none}
                      </Chip>
                    </span>
                  </Link>
                </li>
              );
            })}
          </ul>
        </Section>

        <Section title={t.admin.overview.platform}>
          <QueryState query={impact} skeleton={<Skeleton lines={3} />}>
            {(d) => (
              <dl className="facts">
                <div className="facts__item">
                  <dt>{t.landing.impact.donors}</dt>
                  <dd>{t.common.count(d.donorSeekers)}</dd>
                </div>
                <div className="facts__item">
                  <dt>{t.landing.impact.doctors}</dt>
                  <dd>{t.common.count(d.verifiedDoctors)}</dd>
                </div>
                <div className="facts__item">
                  <dt>{t.landing.impact.partners}</dt>
                  <dd>{t.common.count(d.verifiedPartners)}</dd>
                </div>
              </dl>
            )}
          </QueryState>
        </Section>
      </div>

      <Section
        title={t.admin.overview.shortages}
        actions={<LinkButton to="/shortages">{t.admin.overview.allGovernorates}</LinkButton>}
      >
        <QueryState
          query={heatmap}
          skeleton={<Skeleton lines={5} />}
          empty={(d) => d.governorates.length === 0 && <Empty>{t.shortages.empty}</Empty>}
        >
          {(d) => (
            <>
              <ShortageBars rows={d.governorates.slice(0, TOP_GOVERNORATES)} compact />
              <p className="meta">{t.shortages.updated(ago(d.generatedAt))}</p>
            </>
          )}
        </QueryState>
      </Section>
    </div>
  );
}
