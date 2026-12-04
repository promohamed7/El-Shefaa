// A native <dialog>: focus is trapped, Escape closes it, and it renders above everything without a portal.
import { useEffect, useRef, useState, type ReactNode } from "react";
import { X } from "@phosphor-icons/react";
import { useI18n } from "@/i18n/I18nProvider";
import { Button } from "./controls";

export function Dialog({
  open,
  onClose,
  title,
  children,
}: {
  open: boolean;
  onClose: () => void;
  title: ReactNode;
  children: ReactNode;
}) {
  const ref = useRef<HTMLDialogElement>(null);
  const { t } = useI18n();

  useEffect(() => {
    const dialog = ref.current;
    if (!dialog) return;
    if (open && !dialog.open) dialog.showModal();
    if (!open && dialog.open) dialog.close();
  }, [open]);

  return (
    <dialog ref={ref} className="dialog" onClose={onClose} onCancel={onClose}>
      <div className="dialog__head">
        <h2>{title}</h2>
        <button type="button" className="icon-btn" onClick={onClose} aria-label={t.common.close}>
          <X size={20} aria-hidden="true" />
        </button>
      </div>
      {open && children}
    </dialog>
  );
}

/** A button that asks before a destructive or irreversible action. */
export function ConfirmButton({
  label,
  question,
  confirmLabel,
  onConfirm,
  busy,
  variant = "default",
  icon,
}: {
  label: string;
  question: string;
  confirmLabel?: string;
  onConfirm: () => Promise<unknown> | void;
  busy?: boolean;
  variant?: "default" | "primary" | "quiet" | "danger";
  icon?: ReactNode;
}) {
  const [open, setOpen] = useState(false);
  const { t } = useI18n();
  return (
    <>
      <Button variant={variant} onClick={() => setOpen(true)} busy={busy} icon={icon}>
        {label}
      </Button>
      <Dialog open={open} onClose={() => setOpen(false)} title={label}>
        <p>{question}</p>
        <div className="row row--end">
          <Button onClick={() => setOpen(false)}>{t.common.cancel}</Button>
          <Button
            variant={variant === "primary" ? "primary" : "danger"}
            busy={busy}
            onClick={async () => {
              await onConfirm();
              setOpen(false);
            }}
          >
            {confirmLabel ?? label}
          </Button>
        </div>
      </Dialog>
    </>
  );
}
