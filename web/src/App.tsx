// Every route of the app. Links the API puts in notifications and emails must keep working:
// /consultations/:id, /doctor/consultations/:id, /blood/requests/:id, /listings/:id, /listings/:id/requests,
// /requests/:id, /confirm-email and /reset-password.
import type { ComponentType } from "react";
import { createBrowserRouter, Navigate, Outlet } from "react-router";
import { AppShell } from "@/app/AppShell";
import { RequireAuth, RequireRole } from "@/app/guards";
import { NotFoundPage } from "@/app/NotFoundPage";
import { useAuth } from "@/auth/useSession";
import { useI18n } from "@/i18n/I18nProvider";
import { SkeletonList } from "@/ui/feedback";
import {
  ConfirmEmailPage,
  ForgotPasswordPage,
  LoginPage,
  RegisterPage,
  ResetPasswordPage,
} from "@/features/auth/AuthPages";
import { HomePage } from "@/features/home/HomePage";
import { LandingPage } from "@/features/landing/LandingPage";

// Each area is its own chunk, loaded the first time one of its pages opens.
type Module = Record<string, unknown>;
const page = (load: () => Promise<Module>, name: string) => ({
  lazy: async () => ({ Component: (await load())[name] as ComponentType }),
});
const donations = {
  browse: () => import("@/features/donations/BrowseListingsPage"),
  form: () => import("@/features/donations/ListingFormPage"),
  mine: () => import("@/features/donations/MyListingsPage"),
  listing: () => import("@/features/donations/ListingPage"),
  incoming: () => import("@/features/donations/IncomingRequestsPage"),
  requests: () => import("@/features/donations/MyRequestsPage"),
  needs: () => import("@/features/donations/NeedsPages"),
};
const care = {
  triage: () => import("@/features/care/TriagePage"),
  consultations: () => import("@/features/care/ConsultationPages"),
  doctors: () => import("@/features/care/DoctorsPages"),
};
const doctor = () => import("@/features/doctor/DoctorPages");
const blood = () => import("@/features/blood/BloodPages");
const chat = () => import("@/features/chat/ChatPages");
const admin = () => import("@/features/admin/AdminPages");
const adminOverview = () => import("@/features/admin/OverviewPage");
const adminCatalog = () => import("@/features/admin/CatalogPages");

/** "/" is the landing page for visitors; signed-in users go straight to their home. */
function Root() {
  const { session } = useAuth();
  return session ? <Navigate to="/home" replace /> : <LandingPage />;
}

function DoctorArea() {
  const { t } = useI18n();
  return (
    <RequireRole role="Doctor" explain={t.doctor.notDoctor}>
      <Outlet />
    </RequireRole>
  );
}

function PartnerArea() {
  const { t } = useI18n();
  return (
    <RequireRole role="Partner" explain={t.partner.notPartner}>
      <Outlet />
    </RequireRole>
  );
}

function AdminArea() {
  const { t } = useI18n();
  return (
    <RequireRole role="Admin" explain={t.errors[403]}>
      <Outlet />
    </RequireRole>
  );
}

function Loading() {
  return (
    <div className="page">
      <SkeletonList count={3} />
    </div>
  );
}

export const router = createBrowserRouter([
  {
    element: <AppShell />,
    hydrateFallbackElement: <Loading />,
    children: [
      { index: true, element: <Root /> },
      { path: "login", element: <LoginPage /> },
      { path: "register", element: <RegisterPage /> },
      { path: "confirm-email", element: <ConfirmEmailPage /> },
      { path: "forgot-password", element: <ForgotPasswordPage /> },
      { path: "reset-password", element: <ResetPasswordPage /> },
      { path: "shortages", ...page(() => import("@/features/shortages/ShortagesPage"), "ShortagesPage") },
      { path: "doctors", ...page(care.doctors, "DoctorsPage") },
      { path: "doctors/:userId", ...page(care.doctors, "DoctorPage") },
      { path: "slots", ...page(care.doctors, "SlotsPage") },
      { path: "medicines/:id", ...page(donations.needs, "MedicinePage") },
      {
        element: <RequireAuth />,
        children: [
          { path: "home", element: <HomePage /> },

          { path: "listings", ...page(donations.browse, "BrowseListingsPage") },
          { path: "listings/new", ...page(donations.form, "NewListingPage") },
          { path: "listings/mine", ...page(donations.mine, "MyListingsPage") },
          { path: "listings/:id", ...page(donations.listing, "ListingPage") },
          { path: "listings/:id/edit", ...page(donations.form, "EditListingPage") },
          { path: "listings/:id/requests", ...page(donations.incoming, "IncomingRequestsPage") },
          { path: "requests", ...page(donations.requests, "MyRequestsPage") },
          { path: "requests/:id", ...page(donations.requests, "RequestPage") },
          { path: "needs", ...page(donations.needs, "NeedsBoardPage") },
          { path: "needs/mine", ...page(donations.needs, "MyNeedsPage") },

          { path: "chat", ...page(chat, "ChatListPage") },
          { path: "chat/:threadId", ...page(chat, "ChatThreadPage") },

          { path: "care", ...page(care.triage, "TriagePage") },
          { path: "care/ask", ...page(care.consultations, "AskPage") },
          { path: "consultations", ...page(care.consultations, "MyConsultationsPage") },
          { path: "consultations/:id", ...page(care.consultations, "ConsultationPage") },

          { path: "blood", ...page(blood, "NearbyBloodPage") },
          { path: "blood/mine", ...page(blood, "MyBloodRequestsPage") },
          { path: "blood/new", ...page(blood, "NewBloodRequestPage") },
          { path: "blood/donor", ...page(blood, "DonorPage") },
          { path: "blood/requests/:id", ...page(blood, "BloodRequestPage") },

          {
            path: "notifications",
            ...page(() => import("@/features/notifications/NotificationsPage"), "NotificationsPage"),
          },
          { path: "account", ...page(() => import("@/features/account/AccountPage"), "AccountPage") },

          {
            path: "doctor",
            element: <DoctorArea />,
            children: [
              { index: true, ...page(doctor, "DoctorQueuePage") },
              { path: "consultations", ...page(doctor, "DoctorConsultationsPage") },
              { path: "consultations/:id", ...page(doctor, "DoctorConsultationPage") },
              { path: "slots", ...page(doctor, "DoctorSlotsPage") },
            ],
          },
          {
            path: "partner",
            element: <PartnerArea />,
            children: [{ index: true, ...page(() => import("@/features/partner/PartnerPage"), "PartnerPage") }],
          },
          {
            path: "admin",
            element: <AdminArea />,
            children: [
              { index: true, ...page(adminOverview, "AdminOverviewPage") },
              { path: "verifications", ...page(admin, "AdminVerificationsPage") },
              { path: "catalog", ...page(adminCatalog, "AdminCatalogPage") },
              { path: "ingredients", ...page(adminCatalog, "AdminIngredientsPage") },
              { path: "reports", ...page(admin, "AdminReportsPage") },
              { path: "users", ...page(admin, "AdminUsersPage") },
              { path: "audit", ...page(admin, "AdminAuditPage") },
            ],
          },
        ],
      },
      { path: "*", element: <NotFoundPage /> },
    ],
  },
]);
