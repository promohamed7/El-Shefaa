// Form controls and buttons. Every control has a visible label above it, a hint, and an error below it.
import {
  cloneElement,
  forwardRef,
  isValidElement,
  useId,
  type ButtonHTMLAttributes,
  type InputHTMLAttributes,
  type ReactElement,
  type ReactNode,
  type SelectHTMLAttributes,
  type TextareaHTMLAttributes,
} from "react";
import { Link, type LinkProps } from "react-router";
import { Star } from "@phosphor-icons/react";

type Variant = "primary" | "default" | "quiet" | "danger";

function cls(variant: Variant, extra?: string) {
  const v = variant === "default" ? "" : ` btn--${variant}`;
  return `btn${v}${extra ? " " + extra : ""}`;
}

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: Variant;
  busy?: boolean;
  icon?: ReactNode;
}

/** A pill button. Use variant="primary" once per view: the lime signal is the one main action. */
export const Button = forwardRef<HTMLButtonElement, ButtonProps>(function Button(
  { variant = "default", busy, icon, className, children, disabled, type = "button", ...rest },
  ref,
) {
  return (
    <button
      ref={ref}
      type={type}
      className={cls(variant, className)}
      disabled={disabled || busy}
      aria-busy={busy || undefined}
      {...rest}
    >
      {icon}
      <span>{children}</span>
    </button>
  );
});

export function LinkButton({
  variant = "default",
  icon,
  className,
  children,
  ...rest
}: LinkProps & { variant?: Variant; icon?: ReactNode }) {
  return (
    <Link className={cls(variant, className)} {...rest}>
      {icon}
      <span>{children}</span>
    </Link>
  );
}

interface FieldProps {
  label: ReactNode;
  hint?: ReactNode;
  error?: string | null;
  optional?: string;
  /** One control; it receives id, aria-describedby and aria-invalid. */
  children: ReactElement<Record<string, unknown>>;
  className?: string;
}

export function Field({ label, hint, error, optional, children, className }: FieldProps) {
  const id = useId();
  const hintId = hint ? `${id}-hint` : undefined;
  const errorId = error ? `${id}-error` : undefined;
  const describedBy = [hintId, errorId].filter(Boolean).join(" ") || undefined;
  const control = isValidElement(children)
    ? cloneElement(children, { id, "aria-describedby": describedBy, "aria-invalid": error ? true : undefined })
    : children;
  return (
    <div className={`field${className ? " " + className : ""}`}>
      <label htmlFor={id}>
        {label}
        {optional && <span className="field__optional"> ({optional})</span>}
      </label>
      {control}
      {hint && (
        <span className="hint" id={hintId}>
          {hint}
        </span>
      )}
      {error && (
        <span className="error" id={errorId} role="alert">
          {error}
        </span>
      )}
    </div>
  );
}

export const Input = forwardRef<HTMLInputElement, InputHTMLAttributes<HTMLInputElement>>(function Input(
  { className, ...rest },
  ref,
) {
  return <input ref={ref} className={`input${className ? " " + className : ""}`} {...rest} />;
});

export const Textarea = forwardRef<HTMLTextAreaElement, TextareaHTMLAttributes<HTMLTextAreaElement>>(function Textarea(
  { className, ...rest },
  ref,
) {
  return <textarea ref={ref} className={`textarea${className ? " " + className : ""}`} {...rest} />;
});

export function Select({ className, children, ...rest }: SelectHTMLAttributes<HTMLSelectElement>) {
  return (
    <select className={`select${className ? " " + className : ""}`} {...rest}>
      {children}
    </select>
  );
}

/** A checkbox with its label beside it; the whole row is the hit area. */
export function Check({
  label,
  hint,
  ...rest
}: InputHTMLAttributes<HTMLInputElement> & { label: ReactNode; hint?: ReactNode }) {
  const id = useId();
  return (
    <div className="check">
      <input id={id} type="checkbox" {...rest} />
      <label htmlFor={id}>
        {label}
        {hint && <span className="hint">{hint}</span>}
      </label>
    </div>
  );
}

/** A group of pill-shaped choices (radio buttons); used for short enums like urgency or type. */
export function Choice<T extends string>({
  name,
  value,
  options,
  onChange,
  legend,
}: {
  name: string;
  value: T | null;
  options: { value: T; label: ReactNode }[];
  onChange: (value: T) => void;
  legend: ReactNode;
}) {
  return (
    <fieldset className="choice">
      <legend>{legend}</legend>
      <div className="choice__options">
        {options.map((o) => (
          <label key={o.value} className="choice__option">
            <input
              type="radio"
              name={name}
              value={o.value}
              checked={value === o.value}
              onChange={() => onChange(o.value)}
            />
            <span>{o.label}</span>
          </label>
        ))}
      </div>
    </fieldset>
  );
}

/** Rating 1 to 5 as five radio buttons. */
export function Stars({
  value,
  onChange,
  label,
  starLabel,
}: {
  value: number;
  onChange: (v: number) => void;
  label: string;
  starLabel: (s: number) => string;
}) {
  return (
    <fieldset className="stars">
      <legend>{label}</legend>
      <div className="stars__row">
        {[1, 2, 3, 4, 5].map((s) => (
          <label key={s} className="stars__star" data-on={s <= value || undefined} title={starLabel(s)}>
            <input
              type="radio"
              name="stars"
              value={s}
              checked={value === s}
              onChange={() => onChange(s)}
              aria-label={starLabel(s)}
            />
            <Star aria-hidden="true" size={28} weight={s <= value ? "fill" : "regular"} />
          </label>
        ))}
      </div>
    </fieldset>
  );
}
