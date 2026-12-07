// BE1: accounts, profiles, verification, phone, ratings, reports, admin and the public impact counters.
import { api } from "./client";
import type {
  AccountStatus,
  AuditLog,
  AuthProvidersDto,
  AuthResult,
  Dependent,
  DoctorProfile,
  HealthProfile,
  ImpactStats,
  LoginRequest,
  PartnerProfile,
  PartnerProfileRequest,
  RegisterRequest,
  Report,
  ReportTargetType,
  ResetPasswordRequest,
  UpdateHealthProfileRequest,
  UserSummary,
  VerificationDocument,
} from "./types";

export const authApi = {
  register: (body: RegisterRequest) =>
    api<{ message: string }>("/api/auth/register", { method: "POST", body, anonymous: true }),
  confirmEmail: (userId: string, token: string) =>
    api<void>("/api/auth/confirm-email", { method: "POST", body: { userId, token }, anonymous: true }),
  login: (body: LoginRequest) => api<AuthResult>("/api/auth/login", { method: "POST", body, anonymous: true }),
  providers: () => api<AuthProvidersDto>("/api/auth/providers", { anonymous: true }),
  google: (idToken: string) =>
    api<AuthResult>("/api/auth/google", { method: "POST", body: { idToken }, anonymous: true }),
  forgotPassword: (email: string) =>
    api<void>("/api/auth/forgot-password", { method: "POST", body: { email }, anonymous: true }),
  resetPassword: (body: ResetPasswordRequest) =>
    api<void>("/api/auth/reset-password", { method: "POST", body, anonymous: true }),
};

export const profileApi = {
  // 404 when the user never saved one; the caller treats that as an empty profile.
  health: () => api<HealthProfile>("/api/profile/health"),
  saveHealth: (body: UpdateHealthProfileRequest) => api<HealthProfile>("/api/profile/health", { method: "PUT", body }),
  createDoctor: (specialty: string, experienceYears: number | null) =>
    api<DoctorProfile>("/api/profile/doctor", { method: "POST", body: { specialty, experienceYears } }),
  createPartner: (body: PartnerProfileRequest) => api<PartnerProfile>("/api/profile/partner", { method: "POST", body }),
};

export const dependentsApi = {
  list: () => api<Dependent[]>("/api/dependents"),
  add: (name: string) => api<Dependent>("/api/dependents", { method: "POST", body: { name } }),
  rename: (id: number, name: string) => api<void>(`/api/dependents/${id}`, { method: "PUT", body: { name } }),
  remove: (id: number) => api<void>(`/api/dependents/${id}`, { method: "DELETE" }),
};

export const verificationApi = {
  submit: (fileUrl: string) => api<VerificationDocument>("/api/verification", { method: "POST", body: { fileUrl } }),
};

export const otpApi = {
  send: (phoneNumber: string) => api<{ message: string }>("/api/otp/send", { method: "POST", body: { phoneNumber } }),
  verify: (phoneNumber: string, code: string) =>
    api<void>("/api/otp/verify", { method: "POST", body: { phoneNumber, code } }),
};

export const trustApi = {
  review: (revieweeId: string, rating: number) =>
    api<unknown>("/api/reviews", { method: "POST", body: { revieweeId, rating } }),
  report: (targetType: ReportTargetType, targetId: string, reason: string) =>
    api<Report>("/api/reports", { method: "POST", body: { targetType, targetId, reason } }),
};

export const adminApi = {
  users: (search?: string) => api<UserSummary[]>("/api/admin/users", { query: { search } }),
  user: (userId: string) => api<UserSummary>(`/api/admin/users/${encodeURIComponent(userId)}`),
  setStatus: (userId: string, status: AccountStatus) =>
    api<void>(`/api/admin/users/${encodeURIComponent(userId)}/status`, { method: "PUT", body: { status } }),
  pendingVerifications: () => api<VerificationDocument[]>("/api/admin/verifications/pending"),
  decideVerification: (id: number, approve: boolean, rejectionReason: string | null) =>
    api<void>(`/api/admin/verifications/${id}/decision`, { method: "POST", body: { approve, rejectionReason } }),
  openReports: () => api<Report[]>("/api/admin/reports/open"),
  decideReport: (id: number, uphold: boolean) =>
    api<void>(`/api/admin/reports/${id}/decision`, { method: "POST", body: { uphold } }),
  auditLogs: (take = 100) => api<AuditLog[]>("/api/admin/audit-logs", { query: { take } }),
};

export const impactApi = {
  get: () => api<ImpactStats>("/api/impact", { anonymous: true }),
};
