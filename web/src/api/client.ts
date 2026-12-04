// One HTTP client for the whole app: base URL, bearer token, silent refresh and ProblemDetails errors.
import { getSession, isExpiring, sessionFrom, setSession } from "./session";
import type { AuthResult } from "./types";

export const API_URL = (import.meta.env.VITE_API_URL as string | undefined)?.replace(/\/$/, "") ?? "";

/** An error the API returned as ProblemDetails (or a network failure, status 0). */
export class ApiError extends Error {
  readonly status: number;
  readonly title: string;
  readonly detail: string | null;
  /** Field errors from a validation failure, keyed by the backend's property name in camelCase. */
  readonly fieldErrors: Record<string, string[]>;

  constructor(status: number, title: string, detail: string | null, fieldErrors: Record<string, string[]> = {}) {
    super(detail ?? title);
    this.status = status;
    this.title = title;
    this.detail = detail;
    this.fieldErrors = fieldErrors;
  }
}

type Query = Record<string, string | number | boolean | null | undefined>;

interface RequestOptions {
  method?: "GET" | "POST" | "PUT" | "DELETE";
  query?: Query;
  /** A plain object is sent as JSON; FormData is sent as multipart. */
  body?: unknown;
  /** Skip the bearer token (anonymous endpoints such as login). */
  anonymous?: boolean;
  signal?: AbortSignal;
}

function buildUrl(path: string, query?: Query): string {
  const url = `${API_URL}${path}`;
  if (!query) return url;
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query)) {
    if (value === undefined || value === null || value === "") continue;
    params.set(key, String(value));
  }
  const qs = params.toString();
  return qs ? `${url}?${qs}` : url;
}

function camel(key: string): string {
  // "Answers[0].Question" -> "answers[0].question"
  return key
    .split(".")
    .map((part) => part.charAt(0).toLowerCase() + part.slice(1))
    .join(".");
}

async function toApiError(response: Response): Promise<ApiError> {
  let body: { title?: string; detail?: string; errors?: Record<string, string[]> } = {};
  try {
    body = await response.json();
  } catch {
    // Not JSON (for example a 429 from the rate limiter or a proxy page).
  }
  const fieldErrors: Record<string, string[]> = {};
  for (const [key, messages] of Object.entries(body.errors ?? {})) fieldErrors[camel(key)] = messages;
  return new ApiError(response.status, body.title ?? response.statusText, body.detail ?? null, fieldErrors);
}

// Refresh once, even when several requests notice the expired token at the same time.
let refreshing: Promise<boolean> | null = null;

export function refreshSession(): Promise<boolean> {
  const session = getSession();
  if (!session) return Promise.resolve(false);
  refreshing ??= (async () => {
    try {
      const response = await fetch(buildUrl("/api/auth/refresh"), {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ userId: session.userId, refreshToken: session.refreshToken }),
      });
      if (!response.ok) {
        setSession(null);
        return false;
      }
      setSession(sessionFrom((await response.json()) as AuthResult));
      return true;
    } catch {
      return false; // offline: keep the session, the next call will try again
    } finally {
      refreshing = null;
    }
  })();
  return refreshing;
}

/** A valid access token, refreshed first when it is about to expire. Used by REST calls and the SignalR hubs. */
export async function accessToken(): Promise<string | null> {
  const session = getSession();
  if (!session) return null;
  if (isExpiring(session)) await refreshSession();
  return getSession()?.accessToken ?? null;
}

async function send(path: string, options: RequestOptions, retried = false): Promise<Response> {
  const headers: Record<string, string> = { Accept: "application/json" };
  let body: BodyInit | undefined;
  if (options.body instanceof FormData) body = options.body;
  else if (options.body !== undefined) {
    headers["Content-Type"] = "application/json";
    body = JSON.stringify(options.body);
  }
  if (!options.anonymous) {
    const token = await accessToken();
    if (token) headers.Authorization = `Bearer ${token}`;
  }

  let response: Response;
  try {
    response = await fetch(buildUrl(path, options.query), {
      method: options.method ?? "GET",
      headers,
      body,
      signal: options.signal,
    });
  } catch (e) {
    if ((e as Error).name === "AbortError") throw e;
    throw new ApiError(0, "Network error", null);
  }

  if (response.status === 401 && !options.anonymous && !retried && getSession()) {
    if (await refreshSession()) return send(path, options, true);
  }
  if (!response.ok) throw await toApiError(response);
  return response;
}

/** Calls the API and returns the parsed JSON body (undefined for 202/204 without a body). */
export async function api<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const response = await send(path, options);
  const text = await response.text();
  return (text ? JSON.parse(text) : undefined) as T;
}

/** Downloads a private file (attachment, prescription) with the token and returns an object URL. */
export async function apiBlobUrl(path: string): Promise<string> {
  const response = await send(path, {});
  return URL.createObjectURL(await response.blob());
}

/** Public images under /api/files are served anonymously; this makes their URL absolute. */
export function fileUrl(path: string): string {
  return path.startsWith("http") ? path : `${API_URL}${path.startsWith("/") ? "" : "/"}${path}`;
}
