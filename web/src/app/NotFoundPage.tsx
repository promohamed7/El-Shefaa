import { useI18n } from "@/i18n/I18nProvider";
import { LinkButton } from "@/ui/controls";
import { Empty } from "@/ui/feedback";

export function NotFoundPage() {
  const { t } = useI18n();
  return (
    <div className="page page--narrow">
      <Empty action={<LinkButton to="/">{t.errors.goHome}</LinkButton>}>{t.errors.notFoundPage}</Empty>
    </div>
  );
}
