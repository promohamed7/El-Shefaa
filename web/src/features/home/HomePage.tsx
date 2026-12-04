// /home after sign-in: the four things people come to do, the donor's impact, the latest notifications, and a line
// for each extra role.
import { Link } from "react-router";
import { useQuery } from "@tanstack/react-query";
import { Drop, HandHeart, MagnifyingGlass, Stethoscope } from "@phosphor-icons/react";
import { listingsApi } from "@/api/donations";
import { notificationsApi } from "@/api/care";
import { keys } from "@/api/keys";
import { useAuth } from "@/auth/useSession";
import { useI18n } from "@/i18n/I18nProvider";
import { LinkButton } from "@/ui/controls";
import { QueryState, Skeleton } from "@/ui/feedback";
import { PageHeader, Section } from "@/ui/layout";
import { NotificationRow } from "@/features/notifications/NotificationRow";

export function HomePage() {
  const { t } = useI18n();
  const { hasRole } = useAuth();
  const impact = useQuery({ queryKey: keys.donorImpact, queryFn: listingsApi.impact });
  const latest = useQuery({
    queryKey: keys.notificationList(false, 1),
    queryFn: () => notificationsApi.list(false, 1, 20),
  });

  const actions = [
    { to: "/listings/new", key: "donate", icon: HandHeart },
    { to: "/listings", key: "find", icon: MagnifyingGlass },
    { to: "/care", key: "ask", icon: Stethoscope },
    { to: "/blood", key: "blood", icon: Drop },
  ] as const;
  const roleLinks = [
    hasRole("Doctor") && { to: "/doctor", label: t.home.roleDoctor },
    hasRole("Partner") && { to: "/partner", label: t.home.rolePartner },
    hasRole("Admin") && { to: "/admin", label: t.home.roleAdmin },
  ].filter((x): x is { to: string; label: string } => Boolean(x));

  return (
    <div className="page">
      <PageHeader title={t.home.greeting} lead={t.home.lead} />
      <nav className="actions" aria-label={t.home.lead}>
        {actions.map(({ to, key, icon: Icon }) => (
          <Link key={to} to={to} className="action">
            <span className="action__icon">
              <Icon size={24} aria-hidden="true" />
            </span>
            <span className="action__text">
              <strong>{t.home.actions[key]}</strong>
              <span className="meta">{t.home.actionHints[key]}</span>
            </span>
          </Link>
        ))}
      </nav>
      {roleLinks.length > 0 && (
        <ul className="role-links">
          {roleLinks.map((r) => (
            <li key={r.to}>
              <Link to={r.to}>{r.label}</Link>
            </li>
          ))}
        </ul>
      )}
      <div className="split split--even">
        <Section
          title={t.home.latest}
          actions={
            <LinkButton variant="quiet" to="/notifications">
              {t.home.seeAll}
            </LinkButton>
          }
        >
          <QueryState
            query={latest}
            skeleton={<Skeleton lines={3} />}
            empty={(items) => items.length === 0 && <p className="meta">{t.home.noNotifications}</p>}
          >
            {(items) => (
              <ul className="rows notifications">
                {items.slice(0, 5).map((n) => (
                  <NotificationRow key={n.id} notification={n} />
                ))}
              </ul>
            )}
          </QueryState>
        </Section>
        <Section
          title={t.home.impactTitle}
          actions={
            <LinkButton variant="quiet" to="/listings/mine">
              {t.listings.mineTitle}
            </LinkButton>
          }
        >
          {impact.data ? (
            impact.data.total > 0 ? (
              <p className="impact-line">
                <span className="impact-line__number">{t.common.count(impact.data.completed)}</span>
                <span>{t.home.impact(impact.data.completed, impact.data.active)}</span>
              </p>
            ) : (
              <p className="meta">{t.listings.mineEmpty}</p>
            )
          ) : (
            <Skeleton lines={2} />
          )}
        </Section>
      </div>
    </div>
  );
}
