// Page structure: a heading with its lead and actions, sub-navigation between related pages, and a pager.
import type { ReactNode } from "react";
import { NavLink } from "react-router";
import { useI18n } from "@/i18n/I18nProvider";
import { Button } from "./controls";

export function PageHeader({
  title,
  lead,
  actions,
  back,
}: {
  title: ReactNode;
  lead?: ReactNode;
  actions?: ReactNode;
  back?: ReactNode;
}) {
  return (
    <header className="page-head">
      {back}
      <div className="page-head__row">
        <div className="page-head__text">
          <h1>{title}</h1>
          {lead && <p className="lead">{lead}</p>}
        </div>
        {actions && <div className="page-head__actions">{actions}</div>}
      </div>
    </header>
  );
}

/** Sub-navigation between the pages of one area (for example: nearby requests, my requests, my donor details). */
export function SubNav({ items, label }: { items: { to: string; label: string; end?: boolean }[]; label: string }) {
  return (
    <nav className="subnav" aria-label={label}>
      {items.map((item) => (
        <NavLink key={item.to} to={item.to} end={item.end} className="subnav__link">
          {item.label}
        </NavLink>
      ))}
    </nav>
  );
}

export function Section({
  title,
  children,
  actions,
  id,
}: {
  title?: ReactNode;
  children: ReactNode;
  actions?: ReactNode;
  id?: string;
}) {
  return (
    <section className="section" id={id} aria-labelledby={id && title ? `${id}-title` : undefined}>
      {(title || actions) && (
        <div className="section__head">
          {title && <h2 id={id ? `${id}-title` : undefined}>{title}</h2>}
          {actions}
        </div>
      )}
      {children}
    </section>
  );
}

/** Previous and next for paged lists. The API has no totals, so "next" is offered while a page comes back full. */
export function Pager({ page, onPage, hasMore }: { page: number; onPage: (p: number) => void; hasMore: boolean }) {
  const { t } = useI18n();
  if (page === 1 && !hasMore) return null;
  return (
    <nav className="pager" aria-label={t.common.page(page)}>
      <Button variant="quiet" disabled={page === 1} onClick={() => onPage(page - 1)}>
        {t.common.previous}
      </Button>
      <span className="meta">{t.common.page(page)}</span>
      <Button variant="quiet" disabled={!hasMore} onClick={() => onPage(page + 1)}>
        {t.common.next}
      </Button>
    </nav>
  );
}

/** A label and a value, for details such as quantity or expiry. */
export function Facts({ items }: { items: { label: ReactNode; value: ReactNode }[] }) {
  return (
    <dl className="facts">
      {items.map((item, i) => (
        <div key={i} className="facts__item">
          <dt>{item.label}</dt>
          <dd>{item.value}</dd>
        </div>
      ))}
    </dl>
  );
}
