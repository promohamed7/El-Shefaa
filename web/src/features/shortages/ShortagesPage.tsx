import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { shortagesApi } from "@/api/care";
import { keys } from "@/api/keys";
import type { MedicineDto } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Empty, QueryState, Skeleton } from "@/ui/feedback";
import { PageHeader } from "@/ui/layout";
import { MedicinePicker } from "@/ui/pickers";
import { ShortageBars } from "./ShortageBars";

/** Public: where demand outruns supply, by governorate, optionally for one medicine (BE3-10). */
export function ShortagesPage() {
  const { t, ago } = useI18n();
  const [medicine, setMedicine] = useState<MedicineDto | null>(null);
  const heatmap = useQuery({
    queryKey: keys.heatmap(medicine?.id),
    queryFn: () => shortagesApi.heatmap(medicine?.id),
  });

  return (
    <div className="page">
      <PageHeader title={t.shortages.title} lead={t.shortages.lead} />
      <div className="toolbar">
        <MedicinePicker value={medicine} onChange={setMedicine} label={t.shortages.medicine} />
      </div>
      <QueryState
        query={heatmap}
        skeleton={<Skeleton lines={6} />}
        empty={(d) => d.governorates.length === 0 && <Empty>{t.shortages.empty}</Empty>}
      >
        {(d) => (
          <>
            <ShortageBars rows={d.governorates} />
            <p className="meta">
              {t.shortages.updated(ago(d.generatedAt))}. {t.shortages.how}
            </p>
          </>
        )}
      </QueryState>
    </div>
  );
}
