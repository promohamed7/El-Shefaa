// Sign in, sign up, email confirmation and password reset (BE1-06). The confirmation and reset links in the
// emails point to /confirm-email and /reset-password on this app (App:BaseUrl in the API settings).
import { useEffect, useRef, useState, type FormEvent, type ReactNode } from "react";
import { Link, Navigate, useNavigate, useSearchParams } from "react-router";
import { useMutation } from "@tanstack/react-query";
import { authApi } from "@/api/account";
import { ApiError } from "@/api/client";
import { useAuth } from "@/auth/useSession";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Field, Input, LinkButton } from "@/ui/controls";
import { ErrorNotice, Notice, fieldError } from "@/ui/feedback";
import { GoogleButton, useAuthProviders } from "./GoogleSignIn";

function AuthCard({
  title,
  lead,
  children,
  foot,
}: {
  title: string;
  lead?: ReactNode;
  children: ReactNode;
  foot?: ReactNode;
}) {
  return (
    <div className="page page--auth">
      <div className="auth">
        <h1>{title}</h1>
        {lead && <p className="lead">{lead}</p>}
        {children}
        {foot && <div className="auth__foot">{foot}</div>}
      </div>
    </div>
  );
}

/**
 * Google first when it is set up, then (when shown) the email form under a quiet divider. Signing in with Google
 * creates the account the first time, so the same button serves sign-in and sign-up.
 */
function GoogleFirst({ next, children }: { next: string; children?: ReactNode }) {
  const { t } = useI18n();
  const { signInWithGoogle } = useAuth();
  const navigate = useNavigate();
  const providers = useAuthProviders();
  const google = useMutation({
    mutationFn: signInWithGoogle,
    onSuccess: () => navigate(next, { replace: true }),
  });
  const clientId = providers.data?.googleClientId;
  if (!clientId) return <>{children}</>;
  return (
    <>
      <div className="stack">
        {google.error && <ErrorNotice error={google.error} />}
        {google.isPending ? (
          <p className="hint" role="status">
            {t.auth.googleSigningIn}
          </p>
        ) : (
          <GoogleButton clientId={clientId} onToken={(token) => google.mutate(token)} />
        )}
      </div>
      {children && (
        <>
          <p className="auth__or">{t.auth.orEmail}</p>
          {children}
        </>
      )}
    </>
  );
}

/** Only same-app paths are accepted as a return address. */
function safeNext(next: string | null): string {
  return next && next.startsWith("/") && !next.startsWith("//") ? next : "/home";
}

export function LoginPage() {
  const { t } = useI18n();
  const { session, signIn } = useAuth();
  const [params] = useSearchParams();
  const navigate = useNavigate();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const login = useMutation({
    mutationFn: () => signIn(email.trim(), password),
    onSuccess: () => navigate(next, { replace: true }),
  });

  const next = safeNext(params.get("next"));
  if (session && !login.isPending) return <Navigate to={next} replace />;

  // 401: wrong email or password. 403: email not confirmed, account locked, or account suspended (AuthService.LoginAsync).
  const error = login.error;
  const detail = error instanceof ApiError ? (error.detail ?? "") : "";
  let message: ReactNode = null;
  if (error instanceof ApiError && error.status === 401)
    message = (
      <Notice tone="alert" role="alert">
        {t.auth.wrong}
      </Notice>
    );
  else if (error instanceof ApiError && error.status === 403 && /confirm/i.test(detail))
    message = (
      <Notice tone="alert" role="alert">
        {t.auth.unconfirmed}
      </Notice>
    );
  else if (error instanceof ApiError && error.status === 403 && /lock/i.test(detail))
    message = (
      <Notice tone="alert" role="alert">
        {t.auth.locked}
      </Notice>
    );
  else if (error) message = <ErrorNotice error={error} />;

  const submit = (e: FormEvent) => {
    e.preventDefault();
    login.mutate();
  };

  return (
    <AuthCard
      title={t.auth.signInTitle}
      foot={
        <>
          <Link to="/forgot-password">{t.auth.forgot}</Link>
          <span>
            {t.auth.noAccount} <Link to="/register">{t.auth.signUp}</Link>
          </span>
        </>
      }
    >
      <GoogleFirst next={next}>
        <form className="stack" onSubmit={submit} noValidate>
          {message}
          <Field label={t.auth.email} error={fieldError(error, "email")}>
            <Input
              type="email"
              autoComplete="email"
              dir="ltr"
              required
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />
          </Field>
          <Field label={t.auth.password} error={fieldError(error, "password")}>
            <Input
              type="password"
              autoComplete="current-password"
              dir="ltr"
              required
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
          </Field>
          <Button type="submit" variant="primary" busy={login.isPending}>
            {t.auth.signIn}
          </Button>
        </form>
      </GoogleFirst>
    </AuthCard>
  );
}

export function RegisterPage() {
  const { t } = useI18n();
  const { session } = useAuth();
  const [form, setForm] = useState({ fullName: "", email: "", password: "" });
  const register = useMutation({ mutationFn: () => authApi.register({ ...form, email: form.email.trim() }) });
  const providers = useAuthProviders();

  if (session) return <Navigate to="/home" replace />;

  if (register.isSuccess) {
    return (
      <AuthCard title={t.auth.checkEmailTitle} lead={t.auth.checkEmail(form.email.trim())}>
        <LinkButton to="/login">{t.auth.signIn}</LinkButton>
      </AuthCard>
    );
  }

  const set = (key: keyof typeof form) => (e: { target: { value: string } }) =>
    setForm((f) => ({ ...f, [key]: e.target.value }));
  const error = register.error;
  // Identity errors (email taken, weak password) come back as a 400 with a detail; field errors come from the validator.
  const hasFieldErrors = error instanceof ApiError && Object.keys(error.fieldErrors).length > 0;

  return (
    <AuthCard
      title={t.auth.signUpTitle}
      foot={
        <span>
          {t.auth.haveAccount} <Link to="/login">{t.auth.signIn}</Link>
        </span>
      }
    >
      {providers.data && !providers.data.emailSignUp && <p className="lead">{t.auth.googleOnly}</p>}
      <GoogleFirst next="/home">
        {(providers.data?.emailSignUp ?? true) && (
          <form
            className="stack"
            noValidate
            onSubmit={(e) => {
              e.preventDefault();
              register.mutate();
            }}
          >
            {error && !hasFieldErrors && <ErrorNotice error={error} />}
            <Field label={t.auth.fullName} error={fieldError(error, "fullName")}>
              <Input autoComplete="name" required value={form.fullName} onChange={set("fullName")} />
            </Field>
            <Field label={t.auth.email} error={fieldError(error, "email")}>
              <Input type="email" autoComplete="email" dir="ltr" required value={form.email} onChange={set("email")} />
            </Field>
            <Field label={t.auth.password} hint={t.auth.passwordHint} error={fieldError(error, "password")}>
              <Input
                type="password"
                autoComplete="new-password"
                dir="ltr"
                required
                value={form.password}
                onChange={set("password")}
              />
            </Field>
            <Button type="submit" variant="primary" busy={register.isPending}>
              {t.auth.signUp}
            </Button>
          </form>
        )}
      </GoogleFirst>
    </AuthCard>
  );
}

export function ConfirmEmailPage() {
  const { t } = useI18n();
  const [params] = useSearchParams();
  const userId = params.get("userId") ?? "";
  const token = params.get("token") ?? "";
  const confirm = useMutation({ mutationFn: () => authApi.confirmEmail(userId, token) });
  const sent = useRef(false);

  useEffect(() => {
    // Once: the token is single-use, and React may run effects twice in development.
    if (sent.current || !userId || !token) return;
    sent.current = true;
    confirm.mutate();
  }, [userId, token, confirm]);

  return (
    <AuthCard title={t.auth.confirmEmailTitle}>
      {(!userId || !token || confirm.isError) && <Notice tone="alert">{t.auth.confirmFailed}</Notice>}
      {confirm.isPending && <p>{t.auth.confirming}</p>}
      {confirm.isSuccess && (
        <>
          <Notice tone="signal" role="status">
            {t.auth.confirmed}
          </Notice>
          <LinkButton to="/login" variant="primary">
            {t.auth.signIn}
          </LinkButton>
        </>
      )}
    </AuthCard>
  );
}

export function ForgotPasswordPage() {
  const { t } = useI18n();
  const [email, setEmail] = useState("");
  const forgot = useMutation({ mutationFn: () => authApi.forgotPassword(email.trim()) });
  return (
    <AuthCard title={t.auth.forgotTitle} lead={t.auth.forgotLead} foot={<Link to="/login">{t.auth.signIn}</Link>}>
      {forgot.isSuccess ? (
        <Notice role="status">{t.auth.forgotSent}</Notice>
      ) : (
        <form
          className="stack"
          noValidate
          onSubmit={(e) => {
            e.preventDefault();
            forgot.mutate();
          }}
        >
          <ErrorNotice error={forgot.error} />
          <Field label={t.auth.email} error={fieldError(forgot.error, "email")}>
            <Input
              type="email"
              autoComplete="email"
              dir="ltr"
              required
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />
          </Field>
          <Button type="submit" variant="primary" busy={forgot.isPending}>
            {t.auth.forgotSend}
          </Button>
        </form>
      )}
    </AuthCard>
  );
}

export function ResetPasswordPage() {
  const { t } = useI18n();
  const [params] = useSearchParams();
  const [password, setPassword] = useState("");
  const reset = useMutation({
    mutationFn: () =>
      authApi.resetPassword({
        email: params.get("email") ?? "",
        token: params.get("token") ?? "",
        newPassword: password,
      }),
  });
  return (
    <AuthCard title={t.auth.resetTitle}>
      {reset.isSuccess ? (
        <>
          <Notice tone="signal" role="status">
            {t.auth.resetDone}
          </Notice>
          <LinkButton to="/login" variant="primary">
            {t.auth.signIn}
          </LinkButton>
        </>
      ) : (
        <form
          className="stack"
          noValidate
          onSubmit={(e) => {
            e.preventDefault();
            reset.mutate();
          }}
        >
          {reset.error && !fieldError(reset.error, "newPassword") && <ErrorNotice error={reset.error} />}
          <Field label={t.auth.newPassword} hint={t.auth.passwordHint} error={fieldError(reset.error, "newPassword")}>
            <Input
              type="password"
              autoComplete="new-password"
              dir="ltr"
              required
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
          </Field>
          <Button type="submit" variant="primary" busy={reset.isPending}>
            {t.auth.reset}
          </Button>
        </form>
      )}
    </AuthCard>
  );
}
