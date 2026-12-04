import type { GovernorateShortageDto } from "@/api/types";
import { useI18n } from "@/i18n/I18nProvider";
import { Chip } from "@/ui/feedback";

/**
 * Governorates ranked by unmet demand. The bar length is the API's intensity (0 to 1); the number beside it is
 * the gap in words, so the bar is never the only carrier of the value. Only the worst governorate gets the alert word.
 */
export function ShortageBars({ rows, compact }: { rows: GovernorateShortageDto[]; compact?: boolean }) {
  const { t, governorate } = useI18n();
  const worst = rows[0]?.intensity > 0 ? rows[0].governorate : null;
  return (
    <ol className={`bars${compact ? " bars--compact" : ""}`}>
      {rows.map((row) => {
        const gap = Math.max(0, row.demand - row.availableListings);
        return (
          <li key={row.governorate} className="bars__row">
            <div className="bars__head">
              <span className="bars__name">{governorate(row.governorate)}</span>
              {row.governorate === worst && <Chip tone="alert">{t.shortages.worst}</Chip>}
              <span className="bars__value">
                {t.shortages.gap}: <bdi>{t.common.count(gap)}</bdi>
              </span>
            </div>
            <span className="bars__track" aria-hidden="true">
              <span className="bars__fill" style={{ transform: `scaleX(${Math.max(row.intensity, 0.02)})` }} />
            </span>
            {!compact && (
              <div className="bars__detail meta">
                <span>
                  {t.shortages.demand}: {t.shortages.needs(row.normalNeeds, row.urgentNeeds, row.criticalNeeds)}
                </span>
                {row.openBloodRequests > 0 && <span>{t.shortages.blood(row.openBloodRequests)}</span>}
                <span>
                  {t.shortages.supply}: <bdi>{t.common.count(row.availableListings)}</bdi>
                </span>
                {row.topMedicines.length > 0 && (
                  <span>
                    {t.shortages.top}: <bdi>{row.topMedicines.join(t.common.sep)}</bdi>
                  </span>
                )}
              </div>
            )}
          </li>
        );
      })}
    </ol>
  );
}
