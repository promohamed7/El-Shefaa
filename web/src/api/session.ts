// The signed-in session: tokens plus what the access token says about the user.
// Kept outside React so the HTTP client and the SignalR hubs can read it; React subscribes through useSession().
import type { AuthResult, Role } from "./types";

const KEY = "wasla.session";
const ROLE_CLAIM = "http://schemas.microsoft.com/ws/2008/06/identity/claims/role";

export interface Session {
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshToken: string;
  userId: string;
  email: string;
  roles: Role[];
}

type Listener = () => void;
const listeners = new Set<Listener>();
let current: Session | null = read();

function read(): Session | null {
  try {
    const raw = localStorage.getItem(KEY);
    return raw ? (JSON.parse(raw) as Session) : null;
  } catch {
    return null;
  }
}

function decodeClaims(token: string): Record<string, unknown> {
  const payload = token.split(".")[1] ?? "";
  const base64 = payload.replace(/-/g, "+").replace(/_/g, "/");
  const json = decodeURIComponent(
    atob(base64)
      .split("")
      .map((c) => "%" + c.charCodeAt(0).toString(16).padStart(2, "0"))
      .join(""),
  );
  return JSON.parse(json) as Record<string, unknown>;
}

/** Builds a session from the login or refresh result. Roles and ids come from the JWT (there is no "me" endpoint). */
export function sessionFrom(result: AuthResult): Session {
  const claims = decodeClaims(result.accessToken);
  const rawRoles = claims[ROLE_CLAIM] ?? claims.role ?? [];
  const roles = (Array.isArray(rawRoles) ? rawRoles : [rawRoles]) as Role[];
  return {
    ...result,
    userId: String(claims.sub ?? ""),
    email: String(claims.email ?? ""),
    roles,
  };
}

export function getSession(): Session | null {
  return current;
}

export function setSession(next: Session | null): void {
  current = next;
  if (next) localStorage.setItem(KEY, JSON.stringify(next));
  else localStorage.removeItem(KEY);
  listeners.forEach((l) => l());
}

export function subscribeSession(listener: Listener): () => void {
  listeners.add(listener);
  return () => listeners.delete(listener);
}

/** True when the access token is expired or about to expire (30 s margin). */
export function isExpiring(session: Session): boolean {
  return new Date(session.accessTokenExpiresAt).getTime() - Date.now() < 30_000;
}

// Another tab signed in or out: follow it.
window.addEventListener("storage", (e) => {
  if (e.key !== KEY) return;
  current = read();
  listeners.forEach((l) => l());
});
