// The frame around every page: top bar with the logo, the main areas, the bell, and the account menu.
import { useEffect, useRef, useState } from "react";
import { Link, NavLink, Outlet, useLocation, useNavigate } from "react-router";
import { useQuery } from "@tanstack/react-query";
import { Bell, List, Moon, SignOut, Sun, Translate, X } from "@phosphor-icons/react";
import { notificationsApi } from "@/api/care";
import { keys } from "@/api/keys";
import { useAuth } from "@/auth/useSession";
import { useI18n } from "@/i18n/I18nProvider";
import { Logo } from "@/ui/brand";
import { useTheme } from "./theme";

function useNavItems() {
  const { t } = useI18n();
  const { session, hasRole } = useAuth();
  if (!session) {
    return [
      { to: "/shortages", label: t.nav.shortages },
      { to: "/doctors", label: t.care.tabs.doctors },
    ];
  }
  const items = [
    { to: "/home", label: t.nav.home },
    { to: "/listings", label: t.nav.donations },
    { to: "/care", label: t.nav.care },
    { to: "/blood", label: t.nav.blood },
    { to: "/chat", label: t.nav.messages },
  ];
  if (hasRole("Doctor")) items.push({ to: "/doctor", label: t.nav.doctor });
  if (hasRole("Partner")) items.push({ to: "/partner", label: t.nav.partner });
  if (hasRole("Admin")) items.push({ to: "/admin", label: t.nav.admin });
  return items;
}

function NotificationBell() {
  const { t } = useI18n();
  const unread = useQuery({
    queryKey: keys.unreadCount,
    queryFn: notificationsApi.unreadCount,
    refetchInterval: 120_000,
  });
  const count = unread.data?.count ?? 0;
  return (
    <Link
      to="/notifications"
      className="icon-btn bell"
      aria-label={count ? `${t.nav.notifications}: ${t.notifications.unread(count)}` : t.nav.notifications}
    >
      <Bell size={22} aria-hidden="true" />
      {count > 0 && (
        <span className="bell__count" aria-hidden="true">
          {count > 99 ? "99+" : count}
        </span>
      )}
    </Link>
  );
}

function Preferences() {
  const { t, lang, setLang } = useI18n();
  const { theme, toggle } = useTheme();
  return (
    <>
      <button
        type="button"
        className="icon-btn"
        onClick={() => setLang(lang === "ar" ? "en" : "ar")}
        aria-label={t.nav.language}
        title={t.nav.language}
      >
        <Translate size={22} aria-hidden="true" />
      </button>
      <button
        type="button"
        className="icon-btn"
        onClick={toggle}
        aria-label={theme === "dark" ? t.nav.themeLight : t.nav.theme}
        title={theme === "dark" ? t.nav.themeLight : t.nav.theme}
      >
        {theme === "dark" ? <Sun size={22} aria-hidden="true" /> : <Moon size={22} aria-hidden="true" />}
      </button>
    </>
  );
}

export function AppShell() {
  const { t } = useI18n();
  const { session, signOut } = useAuth();
  const items = useNavItems();
  const location = useLocation();
  // The menu is open for the page it was opened on, so moving to another page closes it.
  const [menuPath, setMenuPath] = useState<string | null>(null);
  const menuOpen = menuPath === location.pathname;
  const navigate = useNavigate();
  const mainRef = useRef<HTMLElement>(null);

  // A new page: move focus to the content for screen readers and keyboards.
  useEffect(() => {
    mainRef.current?.focus({ preventScroll: true });
    window.scrollTo(0, 0);
  }, [location.pathname]);

  return (
    <div className="shell">
      <a className="skip" href="#main">
        {t.nav.skip}
      </a>
      <header className="topbar">
        <div className="topbar__inner">
          <Link to={session ? "/home" : "/"} className="topbar__logo" aria-label={t.meta.name}>
            <Logo />
          </Link>
          <nav className="topbar__nav" aria-label={t.nav.menu}>
            {items.map((item) => (
              <NavLink key={item.to} to={item.to} className="topbar__link">
                {item.label}
              </NavLink>
            ))}
          </nav>
          <div className="topbar__tools">
            <Preferences />
            {session ? (
              <>
                <NotificationBell />
                <NavLink to="/account" className="topbar__link topbar__account">
                  {t.nav.account}
                </NavLink>
              </>
            ) : (
              <>
                <Link to="/login" className="btn btn--quiet topbar__signin">
                  <span>{t.nav.signIn}</span>
                </Link>
              </>
            )}
            <button
              type="button"
              className="icon-btn topbar__menu"
              aria-expanded={menuOpen}
              aria-controls="mobile-menu"
              aria-label={t.nav.menu}
              onClick={() => setMenuPath(menuOpen ? null : location.pathname)}
            >
              {menuOpen ? <X size={24} aria-hidden="true" /> : <List size={24} aria-hidden="true" />}
            </button>
          </div>
        </div>
        <nav id="mobile-menu" className="mobile-menu" hidden={!menuOpen} aria-label={t.nav.menu}>
          {items.map((item) => (
            <NavLink key={item.to} to={item.to} className="mobile-menu__link">
              {item.label}
            </NavLink>
          ))}
          {session ? (
            <>
              <NavLink to="/account" className="mobile-menu__link">
                {t.nav.account}
              </NavLink>
              <button
                type="button"
                className="mobile-menu__link"
                onClick={() => {
                  signOut();
                  navigate("/");
                }}
              >
                <SignOut size={20} aria-hidden="true" /> {t.nav.signOut}
              </button>
            </>
          ) : (
            <>
              <NavLink to="/login" className="mobile-menu__link">
                {t.nav.signIn}
              </NavLink>
              <NavLink to="/register" className="mobile-menu__link">
                {t.nav.signUp}
              </NavLink>
            </>
          )}
        </nav>
      </header>
      <main id="main" ref={mainRef} tabIndex={-1} className="main">
        <Outlet />
      </main>
      <footer className="footer">
        <p className="meta">{t.landing.emergencyNote}</p>
      </footer>
    </div>
  );
}
