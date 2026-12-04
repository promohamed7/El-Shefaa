// "Continue with Google" (Google Identity Services). Google draws the button itself, in the page's language and theme;
// it hands back an ID token, which the API checks with Google before it signs the person in.
import { useEffect, useRef, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { authApi } from "@/api/account";
import { useTheme } from "@/app/theme";
import { useI18n } from "@/i18n/I18nProvider";

interface GoogleId {
  initialize(options: { client_id: string; callback: (r: { credential: string }) => void; ux_mode: "popup" }): void;
  renderButton(
    element: HTMLElement,
    options: { theme: string; size: string; text: string; shape: string; width: number; locale: string },
  ): void;
}
declare global {
  interface Window {
    google?: { accounts: { id: GoogleId } };
  }
}

let script: Promise<void> | null = null;
function loadGoogle(): Promise<void> {
  script ??= new Promise<void>((resolve, reject) => {
    const tag = document.createElement("script");
    tag.src = "https://accounts.google.com/gsi/client";
    tag.async = true;
    tag.onload = () => resolve();
    tag.onerror = () => {
      script = null;
      reject(new Error("Google sign-in could not load"));
    };
    document.head.append(tag);
  });
  return script;
}

/** Sign-in options from the API; cached for the whole visit. */
export function useAuthProviders() {
  return useQuery({ queryKey: ["auth", "providers"], queryFn: authApi.providers, staleTime: Infinity });
}

export function GoogleButton({ clientId, onToken }: { clientId: string; onToken: (idToken: string) => void }) {
  const { lang, t } = useI18n();
  const { theme } = useTheme();
  const box = useRef<HTMLDivElement>(null);
  const handler = useRef(onToken);
  const [failed, setFailed] = useState(false);
  useEffect(() => {
    handler.current = onToken;
  });

  useEffect(() => {
    let live = true;
    loadGoogle()
      .then(() => {
        const id = window.google?.accounts.id;
        if (!live || !id || !box.current) return;
        id.initialize({ client_id: clientId, callback: (r) => handler.current(r.credential), ux_mode: "popup" });
        box.current.replaceChildren();
        id.renderButton(box.current, {
          theme: theme === "dark" ? "filled_black" : "outline",
          size: "large",
          text: "continue_with",
          shape: "pill",
          width: Math.min(box.current.clientWidth || 320, 400),
          locale: lang,
        });
      })
      .catch(() => live && setFailed(true));
    return () => {
      live = false;
    };
  }, [clientId, lang, theme]);

  if (failed) return <p className="hint">{t.auth.googleUnavailable}</p>;
  return <div ref={box} className="google-button" />;
}
