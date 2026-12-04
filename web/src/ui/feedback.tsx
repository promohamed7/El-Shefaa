// Status words, notices, loading, empty and error states, and toasts.
import { createContext, useCallback, useContext, useMemo, useRef, useState, type ReactNode } from "react";
import { WarningCircle, X } from "@phosphor-icons/react";
import { ApiError } from "@/api/client";
import { useI18n } from "@/i18n/I18nProvider";
import { Button } from "./controls";

export type Tone = "default" | "signal" | "alert" | "quiet";

/** A status is always a word; the tone only supports it. "signal" (lime) means the item waits on the person looking
 *  at it (a doctor's reply to read, a question to answer); "alert" is a problem; "quiet" is finished. */
export function Chip({ tone = "default", children }: { tone?: Tone; children: ReactNode }) {
  const modifier = tone === "default" ? "" : tone === "signal" ? " chip--new" : ` chip--${tone}`;
  return <span className={`chip${modifier}`}>{children}</span>;
}

export function Notice({
  tone = "default",
  title,
  children,
  action,
  role,
}: {
  tone?: "default" | "alert" | "signal";
  title?: ReactNode;
  children?: ReactNode;
  action?: ReactNode;
  role?: "alert" | "status";
}) {
  return (
    <div className={`notice${tone === "default" ? "" : " notice--" + tone}`} role={role}>
      <div className="notice__body">
        {title && <strong>{title}</strong>}
        {children}
      </div>
      {action && <div className="notice__action">{action}</div>}
    </div>
  );
}

/** The emergency message comes first, before anything else on the screen. The API's own emergency text says the
 * same as care.emergencyBody, so only the warning signs it found are added. */
export function EmergencyNotice({ signs }: { signs?: string[] }) {
  const { t } = useI18n();
  return (
    <Notice tone="alert" role="alert" title={t.care.emergencyTitle}>
      <p>{t.care.emergencyBody}</p>
      {signs && signs.length > 0 && (
        <p>
          {t.care.warningSigns}: <bdi>{signs.join(t.common.sep)}</bdi>
        </p>
      )}
    </Notice>
  );
}

/** Turns any thrown error into words the user can act on. */
export function useErrorText() {
  const { t } = useI18n();
  return useCallback(
    (error: unknown): { message: string; detail: string | null } => {
      if (error instanceof ApiError) {
        if (error.status === 0) return { message: t.errors.network, detail: null };
        const byStatus = (t.errors as Record<string, unknown>)[String(error.status)];
        const message = typeof byStatus === "string" ? byStatus : error.status >= 500 ? t.errors[500] : t.errors.title;
        // 400/403/404/409 carry a useful sentence from the server (in English): show it as detail.
        const detail = error.status >= 500 ? null : error.detail;
        return { message, detail: detail && detail !== message ? detail : null };
      }
      return { message: t.errors.title, detail: null };
    },
    [t],
  );
}

/** An error shown in place of content or under a form. */
export function ErrorNotice({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  const { t } = useI18n();
  const text = useErrorText()(error);
  if (!error) return null;
  return (
    <Notice tone="alert" role="alert" action={onRetry && <Button onClick={onRetry}>{t.common.retry}</Button>}>
      <p className="notice__line">
        <WarningCircle aria-hidden="true" size={20} />
        {text.message}
      </p>
      {text.detail && (
        <p className="notice__server" lang="en" dir="ltr">
          {text.detail}
        </p>
      )}
    </Notice>
  );
}

/** Field errors from a 400 validation response, by field name. */
export function fieldError(error: unknown, field: string): string | null {
  if (!(error instanceof ApiError)) return null;
  const messages = error.fieldErrors[field];
  return messages?.length ? messages.join(" ") : null;
}

export function Skeleton({ lines = 3, block }: { lines?: number; block?: boolean }) {
  const { t } = useI18n();
  return (
    <div className={`skeleton${block ? " skeleton--block" : ""}`} aria-busy="true" aria-label={t.common.loading}>
      {Array.from({ length: lines }, (_, i) => (
        <span key={i} className="skeleton__line" />
      ))}
    </div>
  );
}

/** A list of skeleton cards shaped like the real list. */
export function SkeletonList({ count = 3 }: { count?: number }) {
  return (
    <div className="list">
      {Array.from({ length: count }, (_, i) => (
        <div key={i} className="card">
          <Skeleton lines={3} />
        </div>
      ))}
    </div>
  );
}

/** An empty screen says what to do next. */
export function Empty({ children, action }: { children: ReactNode; action?: ReactNode }) {
  return (
    <div className="empty">
      <p>{children}</p>
      {action}
    </div>
  );
}

/** Renders loading, error and empty states around a query result. */
export function QueryState<T>({
  query,
  empty,
  skeleton,
  children,
}: {
  query: { data: T | undefined; error: unknown; isPending: boolean; refetch: () => unknown };
  empty?: (data: T) => ReactNode | false;
  skeleton?: ReactNode;
  children: (data: T) => ReactNode;
}) {
  if (query.isPending) return <>{skeleton ?? <SkeletonList />}</>;
  if (query.error || query.data === undefined)
    return <ErrorNotice error={query.error} onRetry={() => query.refetch()} />;
  const emptyView = empty?.(query.data);
  if (emptyView) return <>{emptyView}</>;
  return <>{children(query.data)}</>;
}

// ---- Toasts: short confirmations of an action ("Saved", "Request sent") ----
interface Toast {
  id: number;
  text: string;
  tone: "default" | "alert";
}
const ToastCtx = createContext<(text: string, tone?: Toast["tone"]) => void>(() => {});

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<Toast[]>([]);
  const nextId = useRef(1);
  const { t } = useI18n();

  const dismiss = useCallback((id: number) => setToasts((all) => all.filter((x) => x.id !== id)), []);
  const show = useCallback(
    (text: string, tone: Toast["tone"] = "default") => {
      const id = nextId.current++;
      setToasts((all) => [...all.slice(-2), { id, text, tone }]);
      window.setTimeout(() => dismiss(id), tone === "alert" ? 8000 : 4500);
    },
    [dismiss],
  );

  return (
    <ToastCtx.Provider value={show}>
      {children}
      <div className="toasts" role="status" aria-live="polite">
        {toasts.map((toast) => (
          <div key={toast.id} className={`toast${toast.tone === "alert" ? " toast--alert" : ""}`}>
            <span>{toast.text}</span>
            <button type="button" className="icon-btn" onClick={() => dismiss(toast.id)} aria-label={t.common.close}>
              <X size={18} aria-hidden="true" />
            </button>
          </div>
        ))}
      </div>
    </ToastCtx.Provider>
  );
}

export function useToast() {
  return useContext(ToastCtx);
}

/** Show a toast for an error thrown by an action (not a page load). */
export function useErrorToast() {
  const toast = useToast();
  const text = useErrorText();
  return useMemo(
    () => (error: unknown) => {
      const { message, detail } = text(error);
      toast(detail ? `${message} (${detail})` : message, "alert");
    },
    [toast, text],
  );
}
