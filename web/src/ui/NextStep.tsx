// The one panel that says what this person should do now. It sits on the opposite ground (olive on the light page,
// beige on the dark one) so it is the first thing read, and it holds the lime action of the page.
import { useId, type ReactNode } from "react";

export function NextStep({
  title,
  when,
  children,
  actions,
}: {
  title: ReactNode;
  /** A time that matters for this step, such as when a session starts. */
  when?: ReactNode;
  children?: ReactNode;
  actions?: ReactNode;
}) {
  const id = useId();
  return (
    <section className="next ground" aria-labelledby={id}>
      <h2 id={id}>{title}</h2>
      {when && <p className="next__when">{when}</p>}
      {children}
      {actions && <div className="next__actions">{actions}</div>}
    </section>
  );
}
