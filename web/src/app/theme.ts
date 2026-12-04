import { useCallback, useSyncExternalStore } from "react";

export type Theme = "light" | "dark";
const KEY = "wasla.theme";
const listeners = new Set<() => void>();

function current(): Theme {
  return document.documentElement.dataset.theme === "dark" ? "dark" : "light";
}

function apply(theme: Theme) {
  document.documentElement.dataset.theme = theme;
  document.querySelector('meta[name="theme-color"]')?.setAttribute("content", theme === "dark" ? "#272b26" : "#f2f0ea");
}

// First visit: follow the system setting. After that, the user's choice (index.html applies it before paint).
if (!localStorage.getItem(KEY) && window.matchMedia("(prefers-color-scheme: dark)").matches) apply("dark");
else apply(current());

export function useTheme() {
  const theme = useSyncExternalStore((l) => {
    listeners.add(l);
    return () => listeners.delete(l);
  }, current);
  const toggle = useCallback(() => {
    const next: Theme = current() === "dark" ? "light" : "dark";
    localStorage.setItem(KEY, next);
    const root = document.documentElement;
    root.classList.add("theme-switching");
    apply(next);
    requestAnimationFrame(() => requestAnimationFrame(() => root.classList.remove("theme-switching")));
    listeners.forEach((l) => l());
  }, []);
  return { theme, toggle };
}
