import type { ReactNode } from "react";
import { Navigate, Outlet, useLocation } from "react-router";
import type { Role } from "@/api/types";
import { useAuth } from "@/auth/useSession";
import { useI18n } from "@/i18n/I18nProvider";
import { LinkButton } from "@/ui/controls";
import { Empty } from "@/ui/feedback";

/** Pages behind sign-in. Unsigned visitors go to the login page and come back afterwards. */
export function RequireAuth() {
  const { session } = useAuth();
  const location = useLocation();
  if (!session) {
    const next = encodeURIComponent(location.pathname + location.search);
    return <Navigate to={`/login?next=${next}`} replace />;
  }
  return <Outlet />;
}

/** Pages for one role. A missing role explains how to get it instead of a bare "forbidden". */
export function RequireRole({ role, children, explain }: { role: Role; children: ReactNode; explain: string }) {
  const { hasRole } = useAuth();
  const { t } = useI18n();
  if (!hasRole(role)) {
    return (
      <div className="page page--narrow">
        <Empty action={<LinkButton to="/account">{t.doctor.toAccount}</LinkButton>}>{explain}</Empty>
      </div>
    );
  }
  return <>{children}</>;
}
