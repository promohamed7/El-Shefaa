import { Link } from "react-router";
import { CalendarCheck, LockKey, MapPinSimpleArea, Storefront } from "@phosphor-icons/react";
import { useQuery } from "@tanstack/react-query";
import { impactApi } from "@/api/account";
import { shortagesApi } from "@/api/care";
import { keys } from "@/api/keys";
import { useAuth } from "@/auth/useSession";
import { useI18n } from "@/i18n/I18nProvider";
import { LinkButton } from "@/ui/controls";
import { RouteTrack } from "@/ui/RouteTrack";
import { HeroRoute } from "./HeroRoute";
import { ShortageBars } from "@/features/shortages/ShortageBars";

/** In the order of t.landing.safety: expiry checks, handover code, protected address, partner pharmacies. */
const SAFETY_ICONS = [CalendarCheck, LockKey, MapPinSimpleArea, Storefront];

export function LandingPage() {
  const { t } = useI18n();
  const { session } = useAuth();
  const impact = useQuery({ queryKey: keys.impact, queryFn: impactApi.get });
  const heatmap = useQuery({ queryKey: keys.heatmap(), queryFn: () => shortagesApi.heatmap() });
  const routes = t.landing.routes;

  return (
    <div className="landing">
      <section className="hero">
        <div className="hero__text">
          <h1 className="hero__title">{t.landing.title}</h1>
          <p className="hero__lead">{t.landing.lead}</p>
          <div className="row">
            {session ? (
              <LinkButton to="/home" variant="primary">
                {t.landing.goApp}
              </LinkButton>
            ) : (
              <>
                <LinkButton to="/register" variant="primary">
                  {t.landing.start}
                </LinkButton>
                <LinkButton to="/login">{t.landing.haveAccount}</LinkButton>
              </>
            )}
          </div>
        </div>
        <HeroRoute />
      </section>

      <section className="landing__routes" aria-labelledby="routes-title">
        <h2 id="routes-title">{t.landing.routesTitle}</h2>
        <div className="landing__route-list">
          {(["donate", "care", "blood"] as const).map((key) => (
            <div key={key} className="landing__route">
              <h3>{routes[key].title}</h3>
              <RouteTrack stops={routes[key].steps} current={routes[key].steps.length - 1} label={routes[key].title} />
            </div>
          ))}
        </div>
      </section>

      <section className="landing__safety" aria-labelledby="safety-title">
        <h2 id="safety-title">{t.landing.safetyTitle}</h2>
        <dl className="safety">
          {t.landing.safety.map((item, i) => {
            const Icon = SAFETY_ICONS[i];
            return (
              <div key={item.title} className="safety__item">
                <dt>
                  <Icon size={24} aria-hidden="true" />
                  {item.title}
                </dt>
                <dd>{item.body}</dd>
              </div>
            );
          })}
        </dl>
      </section>

      <section className="landing__now" aria-labelledby="now-title">
        <div className="landing__impact">
          <h2 id="now-title">{t.landing.impactTitle}</h2>
          {impact.data && (
            <ul className="impact">
              <li>
                <strong>{t.common.count(impact.data.donorSeekers)}</strong> {t.landing.impact.donors}
              </li>
              <li>
                <strong>{t.common.count(impact.data.verifiedDoctors)}</strong> {t.landing.impact.doctors}
              </li>
              <li>
                <strong>{t.common.count(impact.data.verifiedPartners)}</strong> {t.landing.impact.partners}
              </li>
            </ul>
          )}
        </div>
        <div className="landing__shortage">
          <h2>{t.landing.shortageTitle}</h2>
          {heatmap.data && heatmap.data.governorates.length > 0 ? (
            <ShortageBars rows={heatmap.data.governorates.slice(0, 4)} compact />
          ) : (
            heatmap.data && <p className="meta">{t.shortages.empty}</p>
          )}
          <Link to="/shortages">{t.landing.shortageLink}</Link>
        </div>
      </section>

      <footer className="landing__foot">
        <p className="meta">{t.landing.footer}</p>
      </footer>
    </div>
  );
}
