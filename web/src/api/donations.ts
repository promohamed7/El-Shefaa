// BE2: catalog, listings, requests, handover, needs, pack scan and chat.
import { api } from "./client";
import type {
  AcceptedRequestDto,
  AlternativeMedicineDto,
  BanResultDto,
  CategoryDto,
  ChatMessageDto,
  ChatThreadDto,
  CreateListingRequest,
  CreateNeedRequest,
  DonorImpactDto,
  EquipmentTypeDto,
  HandoverInfoDto,
  IncomingRequestDto,
  IngredientDto,
  ListingDto,
  ListingImageType,
  ListingInput,
  ListingSearch,
  ListingStatus,
  MedicineDto,
  NeedDto,
  NeedStatus,
  NeedUrgency,
  PackScanDto,
  PartnerHandoverDto,
  PublicListingDto,
  PublicNeedDto,
  RequestDto,
  SaveCategoryRequest,
  SaveMedicineRequest,
  RequestStatus,
} from "./types";

export const catalogApi = {
  categories: () => api<CategoryDto[]>("/api/catalog/categories", { anonymous: true }),
  equipmentTypes: () => api<EquipmentTypeDto[]>("/api/catalog/equipment-types", { anonymous: true }),
  medicines: (query?: string, categoryId?: number, page = 1, pageSize = 20) =>
    api<MedicineDto[]>("/api/catalog/medicines", { query: { query, categoryId, page, pageSize }, anonymous: true }),
  medicine: (id: number) => api<MedicineDto>(`/api/catalog/medicines/${id}`, { anonymous: true }),
  alternatives: (id: number) =>
    api<AlternativeMedicineDto[]>(`/api/catalog/medicines/${id}/alternatives`, { anonymous: true }),
};

/** Admin only (BE2-16). Every change is audited; a ban cancels open listings of medicines with the ingredient. */
export const catalogAdminApi = {
  ingredients: (query?: string, banned?: boolean) =>
    api<IngredientDto[]>("/api/admin/catalog/ingredients", { query: { query, banned } }),
  addIngredient: (name: string) =>
    api<IngredientDto>("/api/admin/catalog/ingredients", { method: "POST", body: { name } }),
  ban: (id: number) => api<BanResultDto>(`/api/admin/catalog/ingredients/${id}/ban`, { method: "POST" }),
  unban: (id: number) => api<void>(`/api/admin/catalog/ingredients/${id}/ban`, { method: "DELETE" }),
  addCategory: (body: SaveCategoryRequest) =>
    api<CategoryDto>("/api/admin/catalog/categories", { method: "POST", body }),
  updateCategory: (id: number, body: SaveCategoryRequest) =>
    api<CategoryDto>(`/api/admin/catalog/categories/${id}`, { method: "PUT", body }),
  addMedicine: (body: SaveMedicineRequest) =>
    api<MedicineDto>("/api/admin/catalog/medicines", { method: "POST", body }),
  updateMedicine: (id: number, body: SaveMedicineRequest) =>
    api<MedicineDto>(`/api/admin/catalog/medicines/${id}`, { method: "PUT", body }),
};

export const listingsApi = {
  search: (s: ListingSearch) => api<PublicListingDto[]>("/api/listings", { query: { ...s } }),
  get: (id: number, lat?: number, lng?: number) =>
    api<PublicListingDto>(`/api/listings/${id}`, { query: { lat, lng } }),
  mine: (status?: ListingStatus) => api<ListingDto[]>("/api/listings/mine", { query: { status } }),
  getMine: (id: number) => api<ListingDto>(`/api/listings/mine/${id}`),
  impact: () => api<DonorImpactDto>("/api/listings/mine/impact"),
  create: (body: CreateListingRequest) => api<ListingDto>("/api/listings", { method: "POST", body }),
  update: (id: number, body: ListingInput) => api<ListingDto>(`/api/listings/${id}`, { method: "PUT", body }),
  cancel: (id: number) => api<void>(`/api/listings/${id}`, { method: "DELETE" }),
  pause: (id: number) => api<ListingDto>(`/api/listings/${id}/pause`, { method: "PUT" }),
  resume: (id: number) => api<ListingDto>(`/api/listings/${id}/resume`, { method: "PUT" }),
  addImage: (id: number, file: File, imageType: ListingImageType) => {
    const form = new FormData();
    form.append("file", file);
    form.append("imageType", imageType);
    return api<ListingDto>(`/api/listings/${id}/images`, { method: "POST", body: form });
  },
};

export const requestsApi = {
  create: (
    listingId: number,
    input: { quantity: number; message: string; dependentId: number | null; prescription: File | null },
  ) => {
    const form = new FormData();
    form.append("quantity", String(input.quantity));
    if (input.message) form.append("message", input.message);
    if (input.dependentId) form.append("dependentId", String(input.dependentId));
    if (input.prescription) form.append("prescription", input.prescription);
    return api<RequestDto>(`/api/listings/${listingId}/requests`, { method: "POST", body: form });
  },
  mine: (status?: RequestStatus) => api<RequestDto[]>("/api/requests/mine", { query: { status } }),
  withdraw: (id: number) => api<void>(`/api/requests/${id}/withdraw`, { method: "PUT" }),
  forListing: (listingId: number) => api<IncomingRequestDto[]>(`/api/listings/${listingId}/requests`),
  accept: (id: number) => api<AcceptedRequestDto>(`/api/requests/${id}/accept`, { method: "PUT" }),
  decline: (id: number) => api<void>(`/api/requests/${id}/decline`, { method: "PUT" }),
  handover: (id: number) => api<HandoverInfoDto>(`/api/requests/${id}/handover`),
  prescriptionPath: (id: number) => `/api/requests/${id}/prescription`,
  confirmHandover: (id: number, code: string) =>
    api<void>(`/api/requests/${id}/confirm-handover`, { method: "POST", body: { code } }),
};

export const partnerApi = {
  handovers: () => api<PartnerHandoverDto[]>("/api/partner/handovers"),
  received: (listingId: number) => api<void>(`/api/partner/handovers/${listingId}/received`, { method: "PUT" }),
};

export const needsApi = {
  board: (f: { medicineId?: number; governorate?: string; urgency?: NeedUrgency; page?: number; pageSize?: number }) =>
    api<PublicNeedDto[]>("/api/needs", { query: { ...f } }),
  mine: (status?: NeedStatus) => api<NeedDto[]>("/api/needs/mine", { query: { status } }),
  create: (body: CreateNeedRequest) => api<NeedDto>("/api/needs", { method: "POST", body }),
  fulfill: (id: number) => api<void>(`/api/needs/${id}/fulfill`, { method: "PUT" }),
};

export const ocrApi = {
  scanPack: (image: File) => {
    const form = new FormData();
    form.append("image", image);
    return api<PackScanDto>("/api/ocr/pack", { method: "POST", body: form });
  },
};

export const chatApi = {
  threads: () => api<ChatThreadDto[]>("/api/chat/threads"),
  messages: (threadId: number, beforeId?: number, take = 50) =>
    api<ChatMessageDto[]>(`/api/chat/threads/${threadId}/messages`, { query: { beforeId, take } }),
  send: (threadId: number, content: string) =>
    api<ChatMessageDto>(`/api/chat/threads/${threadId}/messages`, { method: "POST", body: { content } }),
};
