// BE3: consultations, doctors, slots and sessions, triage, blood, notifications and the shortage heatmap.
import { api } from "./client";
import type {
  AnswerDto,
  AttachmentDto,
  AvailableSlotDto,
  BloodDonorDto,
  BloodRequestDto,
  BloodResponderDto,
  BookSessionRequest,
  BookSessionResult,
  ConsultationDto,
  ConsultationStatus,
  CreateBloodRequest,
  CreateConsultationRequest,
  CreateConsultationResult,
  DisclaimerDto,
  DoctorConsultationDto,
  DoctorProfileDto,
  DoctorQueueItemDto,
  NearbyBloodRequestDto,
  NotificationDto,
  RegisterDonorRequest,
  SharedHealthProfileDto,
  ShortageHeatmapDto,
  SlotDto,
  TriageRequest,
  TriageResult,
} from "./types";

export const consultationsApi = {
  disclaimer: () => api<DisclaimerDto>("/api/consultations/disclaimer", { anonymous: true }),
  specialties: () => api<string[]>("/api/consultations/specialties", { anonymous: true }),
  create: (body: CreateConsultationRequest) =>
    api<CreateConsultationResult>("/api/consultations", { method: "POST", body }),
  mine: (status?: ConsultationStatus) => api<ConsultationDto[]>("/api/consultations/mine", { query: { status } }),
  get: (id: number) => api<ConsultationDto>(`/api/consultations/mine/${id}`),
  close: (id: number) => api<void>(`/api/consultations/${id}/close`, { method: "PUT" }),
  attach: (id: number, file: File) => {
    const form = new FormData();
    form.append("file", file);
    return api<AttachmentDto>(`/api/consultations/${id}/attachments`, { method: "POST", body: form });
  },
  rate: (id: number, rating: number) =>
    api<void>(`/api/consultations/${id}/rating`, { method: "POST", body: { rating } }),
  shareHealthProfile: (id: number, share: boolean) =>
    api<void>(`/api/consultations/${id}/health-profile-sharing`, { method: "PUT", body: { share } }),
  cancelSession: (id: number) => api<void>(`/api/sessions/${id}/cancel`, { method: "PUT" }),
};

export const doctorsApi = {
  list: (specialty?: string) => api<DoctorProfileDto[]>("/api/doctors", { query: { specialty }, anonymous: true }),
  profile: (userId: string) => api<DoctorProfileDto>(`/api/doctors/${encodeURIComponent(userId)}`, { anonymous: true }),
  // The doctor's own workspace. 403 means the doctor profile is not verified yet.
  queue: (page = 1, pageSize = 20) => api<DoctorQueueItemDto[]>("/api/doctor/queue", { query: { page, pageSize } }),
  mine: (status?: ConsultationStatus) =>
    api<DoctorConsultationDto[]>("/api/doctor/consultations", { query: { status } }),
  get: (id: number) => api<DoctorConsultationDto>(`/api/doctor/consultations/${id}`),
  answer: (id: number, content: string) =>
    api<AnswerDto>(`/api/doctor/consultations/${id}/answers`, { method: "POST", body: { content } }),
  healthProfile: (id: number) => api<SharedHealthProfileDto>(`/api/doctor/consultations/${id}/health-profile`),
  complete: (id: number, summary: string) =>
    api<void>(`/api/doctor/consultations/${id}/complete`, { method: "PUT", body: { summary } }),
};

export const slotsApi = {
  available: (f: { doctorId?: string; specialty?: string }) =>
    api<AvailableSlotDto[]>("/api/slots", { query: { ...f } }),
  book: (id: number, body: BookSessionRequest) =>
    api<BookSessionResult>(`/api/slots/${id}/book`, { method: "POST", body }),
  mine: (from?: string) => api<SlotDto[]>("/api/doctor/slots", { query: { from } }),
  create: (startsAt: string, durationMinutes: number) =>
    api<SlotDto>("/api/doctor/slots", { method: "POST", body: { startsAt, durationMinutes } }),
  remove: (id: number) => api<void>(`/api/doctor/slots/${id}`, { method: "DELETE" }),
};

export const triageApi = {
  assess: (body: TriageRequest) => api<TriageResult>("/api/triage", { method: "POST", body }),
};

export const bloodApi = {
  myDonor: () => api<BloodDonorDto>("/api/blood/donor"),
  saveDonor: (body: RegisterDonorRequest) => api<BloodDonorDto>("/api/blood/donor", { method: "PUT", body }),
  create: (body: CreateBloodRequest) => api<BloodRequestDto>("/api/blood/requests", { method: "POST", body }),
  mine: () => api<BloodRequestDto[]>("/api/blood/requests/mine"),
  nearby: () => api<NearbyBloodRequestDto[]>("/api/blood/requests/nearby"),
  respond: (id: number, message: string | null) =>
    api<void>(`/api/blood/requests/${id}/responses`, { method: "POST", body: { message } }),
  responders: (id: number) => api<BloodResponderDto[]>(`/api/blood/requests/${id}/responses`),
  close: (id: number, fulfilled: boolean) =>
    api<void>(`/api/blood/requests/${id}/close`, { method: "PUT", body: { fulfilled } }),
};

export const notificationsApi = {
  list: (unreadOnly = false, page = 1, pageSize = 20) =>
    api<NotificationDto[]>("/api/notifications", { query: { unreadOnly, page, pageSize } }),
  unreadCount: () => api<{ count: number }>("/api/notifications/unread-count"),
  markRead: (id: number) => api<void>(`/api/notifications/${id}/read`, { method: "PUT" }),
  markAllRead: () => api<{ count: number }>("/api/notifications/read-all", { method: "PUT" }),
};

export const shortagesApi = {
  heatmap: (medicineId?: number) =>
    api<ShortageHeatmapDto>("/api/shortages/heatmap", { query: { medicineId }, anonymous: true }),
};
