import { useCallback, useSyncExternalStore } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { authApi } from "@/api/account";
import { refreshSession } from "@/api/client";
import { getSession, sessionFrom, setSession, subscribeSession, type Session } from "@/api/session";
import type { Role } from "@/api/types";

export function useSession(): Session | null {
  return useSyncExternalStore(subscribeSession, getSession);
}

/** Sign in, sign out and role checks for components. */
export function useAuth() {
  const session = useSession();
  const queryClient = useQueryClient();

  const signIn = useCallback(async (email: string, password: string) => {
    setSession(sessionFrom(await authApi.login({ email, password })));
  }, []);

  const signInWithGoogle = useCallback(async (idToken: string) => {
    setSession(sessionFrom(await authApi.google(idToken)));
  }, []);

  const signOut = useCallback(() => {
    setSession(null);
    queryClient.clear(); // nothing of the previous user stays in the cache
  }, [queryClient]);

  const hasRole = useCallback((role: Role) => session?.roles.includes(role) ?? false, [session]);

  return { session, signIn, signInWithGoogle, signOut, hasRole, refreshRoles: refreshSession };
}
