import { useI18n } from "@/i18n/I18nProvider";
import { SubNav } from "@/ui/layout";

export function AdminNav() {
  const { t } = useI18n();
  return (
    <SubNav
      label={t.nav.admin}
      items={[
        { to: "/admin", label: t.admin.tabs.overview, end: true },
        { to: "/admin/verifications", label: t.admin.tabs.verifications },
        { to: "/admin/reports", label: t.admin.tabs.reports },
        { to: "/admin/users", label: t.admin.tabs.users },
        { to: "/admin/catalog", label: t.admin.tabs.catalog },
        { to: "/admin/ingredients", label: t.admin.tabs.ingredients },
        { to: "/admin/audit", label: t.admin.tabs.audit },
      ]}
    />
  );
}
