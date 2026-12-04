// Shapes of the backend's JSON, one-to-one with the C# records in src/Shefaa.Services/Contracts
// and the entities the API returns directly. Enums arrive as strings. Dates are UTC ISO strings ending in "Z";
// DateOnly values are "yyyy-MM-dd".

export type IsoDateTime = string;
export type IsoDate = string;

// ---- Enums ----
export type ListingType = "Medicine" | "Equipment";
export type HandoverMethod = "InPerson" | "Pickup" | "PartnerPharmacy";
export type ListingStatus =
  "Available" | "Requested" | "Reserved" | "AwaitingVerification" | "Completed" | "Cancelled" | "Expired" | "Paused";
export type ListingImageType = "Pack" | "ExpiryLabel";
export type ListingSort = "Newest" | "Nearest" | "ExpirySoonest";
export type RequestStatus = "Pending" | "Accepted" | "Declined" | "Withdrawn";
export const NEED_URGENCIES = ["Normal", "Urgent", "Critical"] as const;
export type NeedUrgency = (typeof NEED_URGENCIES)[number];
export type NeedStatus = "Active" | "Fulfilled";
export type BloodRequestStatus = "Open" | "Fulfilled" | "Cancelled";
export type ConsultationKind = "Question" | "Session";
export type ConsultationStatus = "Open" | "Answered" | "Closed" | "Booked" | "Completed" | "Cancelled";
export type AccountStatus = "Active" | "Warned" | "Suspended" | "Blocked";
export type VerificationStatus = "Pending" | "Approved" | "Rejected";
export type PartnerType = "Pharmacy" | "Charity" | "Clinic";
export type ReportStatus = "Open" | "Upheld" | "Dismissed";
export type ReportTargetType = "User" | "Listing" | "Question" | "Message";
export type TriageUrgency = "Low" | "Medium" | "High" | "Emergency";
export type NotificationType =
  | "General"
  | "RequestReceived"
  | "RequestAccepted"
  | "RequestDeclined"
  | "ConsultationAnswered"
  | "SessionBooked"
  | "SessionCancelled"
  | "SessionCompleted"
  | "BloodRequestNearby"
  | "BloodResponseReceived"
  | "MedicineAvailable"
  | "ListingExpiring"
  | "ListingExpired"
  | "ReservationReleased";

export type Role = "DonorSeeker" | "Doctor" | "Partner" | "Admin";

// ---- Accounts (BE1) ----
/** How people can sign in: Google (its client id, null when off) and whether email sign-up is open. */
export interface AuthProvidersDto {
  googleClientId: string | null;
  emailSignUp: boolean;
}

export interface AuthResult {
  accessToken: string;
  accessTokenExpiresAt: IsoDateTime;
  refreshToken: string;
}
export interface RegisterRequest {
  email: string;
  password: string;
  fullName: string;
}
export interface LoginRequest {
  email: string;
  password: string;
}
export interface ResetPasswordRequest {
  email: string;
  token: string;
  newPassword: string;
}

export interface HealthProfile {
  id: number;
  userId: string;
  bloodType: string | null;
  chronicConditions: string | null;
  currentMedications: string | null;
  isPrivate: boolean;
}
export interface UpdateHealthProfileRequest {
  bloodType: string | null;
  chronicConditions: string | null;
  currentMedications: string | null;
  isPrivate: boolean;
}
export interface Dependent {
  id: number;
  userId: string;
  name: string;
}
export interface DoctorProfile {
  id: number;
  userId: string;
  specialty: string;
  experienceYears: number | null;
  isVerified: boolean;
}
export interface PartnerProfile {
  id: number;
  userId: string;
  partnerType: PartnerType;
  name: string;
  locationLat: number | null;
  locationLng: number | null;
  isVerified: boolean;
}
export interface PartnerProfileRequest {
  partnerType: PartnerType;
  name: string;
  locationLat: number | null;
  locationLng: number | null;
}
export interface VerificationDocument {
  id: number;
  userId: string;
  fileUrl: string;
  status: VerificationStatus;
  rejectionReason: string | null;
  reviewedAt: IsoDateTime | null;
  createdAt: IsoDateTime;
}
export interface UserSummary {
  id: string;
  email: string | null;
  fullName: string | null;
  status: AccountStatus;
  trustScore: number;
}
export interface Report {
  id: number;
  reporterId: string;
  targetType: ReportTargetType;
  targetId: string;
  reason: string;
  status: ReportStatus;
  createdAt: IsoDateTime;
}
export interface AuditLog {
  id: number;
  userId: string;
  action: string;
  entityType: string;
  entityId: string;
  timestamp: IsoDateTime;
}
export interface ImpactStats {
  donorSeekers: number;
  verifiedDoctors: number;
  verifiedPartners: number;
}

// ---- Catalog (BE2-01) ----
export interface CategoryDto {
  id: number;
  name: string;
  requiresPrescription: boolean;
}
export interface EquipmentTypeDto {
  id: number;
  name: string;
}
export interface MedicineIngredientDto {
  activeIngredientId: number;
  name: string;
  strength: string;
}
export interface MedicineDto {
  id: number;
  brandName: string;
  categoryId: number;
  categoryName: string;
  requiresPrescription: boolean;
  isColdChain: boolean;
  ingredients: MedicineIngredientDto[];
}
export interface AlternativeMedicineDto {
  medicine: MedicineDto;
  availableListings: number;
}

// ---- Listings (BE2-02..06) ----
export interface ListingInput {
  quantity: number;
  expiryDate: IsoDate | null;
  condition: string;
  location: string;
  locationLat: number;
  locationLng: number;
  district: string;
  governorate: string;
  handoverMethod: HandoverMethod;
  partnerId: number | null;
}
export interface CreateListingRequest extends ListingInput {
  listingType: ListingType;
  medicineId: number | null;
  equipmentTypeId: number | null;
}
export interface ListingDto extends ListingInput {
  id: number;
  listingType: ListingType;
  medicineId: number | null;
  equipmentTypeId: number | null;
  itemName: string;
  status: ListingStatus;
  isPharmacyVerified: boolean;
  createdAt: IsoDateTime;
  imageUrls: string[];
}
export interface PublicListingDto {
  id: number;
  listingType: ListingType;
  medicineId: number | null;
  equipmentTypeId: number | null;
  itemName: string;
  quantity: number;
  expiryDate: IsoDate | null;
  condition: string;
  district: string;
  governorate: string;
  handoverMethod: HandoverMethod;
  isPharmacyVerified: boolean;
  createdAt: IsoDateTime;
  distanceKm: number | null;
  imageUrls: string[];
  /** The listing's point rounded to about 1 km: enough for a map, never the address (US-004, US-005). */
  areaLat: number;
  areaLng: number;
}
export interface DonorImpactDto {
  completed: number;
  active: number;
  total: number;
}
export interface ListingSearch {
  query?: string;
  categoryId?: number;
  listingType?: ListingType;
  equipmentTypeId?: number;
  lat?: number;
  lng?: number;
  radiusKm?: number;
  sort?: ListingSort;
  page?: number;
  pageSize?: number;
}

// ---- Requests and handover (BE2-08, 09, 12) ----
export interface RequestDto {
  id: number;
  listingId: number;
  itemName: string;
  quantity: number;
  message: string | null;
  dependentId: number | null;
  hasPrescription: boolean;
  status: RequestStatus;
  createdAt: IsoDateTime;
}
export interface IncomingRequestDto {
  id: number;
  seekerName: string;
  seekerTrustScore: number;
  quantity: number;
  message: string | null;
  dependentName: string | null;
  hasPrescription: boolean;
  status: RequestStatus;
  createdAt: IsoDateTime;
}
export interface AcceptedRequestDto {
  requestId: number;
  listingId: number;
  chatThreadId: number;
  declinedOthers: number;
}
export interface RevealedLocationDto {
  description: string;
  lat: number;
  lng: number;
}
export interface HandoverInfoDto {
  requestId: number;
  listingId: number;
  chatThreadId: number;
  method: HandoverMethod;
  location: RevealedLocationDto | null;
  code: string | null;
}
export interface PartnerHandoverDto {
  listingId: number;
  requestId: number;
  itemName: string;
  quantity: number;
  expiryDate: IsoDate | null;
  status: ListingStatus;
  seekerName: string;
}

// ---- Needs (BE2-13) ----
export interface CreateNeedRequest {
  medicineId: number;
  urgency: NeedUrgency;
  governorate: string;
  lat: number | null;
  lng: number | null;
  radiusKm: number | null;
}
export interface NeedDto {
  id: number;
  medicineId: number;
  medicineName: string;
  urgency: NeedUrgency;
  governorate: string;
  lat: number | null;
  lng: number | null;
  radiusKm: number | null;
  status: NeedStatus;
  createdAt: IsoDateTime;
}
export interface PublicNeedDto {
  id: number;
  medicineId: number;
  medicineName: string;
  urgency: NeedUrgency;
  governorate: string;
  createdAt: IsoDateTime;
}

// ---- OCR (BE2-14) ----
export interface PackScanDto {
  medicineId: number | null;
  medicineName: string | null;
  matchedBy: string | null;
  strengths: string[];
  expiryDate: IsoDate | null;
  candidates: { id: number; brandName: string }[];
  confidence: number;
  rawText: string;
}

// ---- Chat (BE2-10, BE3-05) ----
export interface ChatMessageDto {
  id: number;
  threadId: number;
  senderId: string;
  senderName: string;
  content: string;
  sentAt: IsoDateTime;
}
export interface ChatThreadDto {
  threadId: number;
  requestId: number;
  listingId: number;
  itemName: string;
  otherPartyName: string;
  createdAt: IsoDateTime;
}

// ---- Consultations (BE3-01, 03, 04, 05) ----
export interface AttachmentDto {
  id: number;
  contentType: string;
  url: string;
  uploadedAt: IsoDateTime;
}
export interface AnswerDto {
  id: number;
  doctorId: string;
  doctorName: string;
  content: string;
  createdAt: IsoDateTime;
}
export interface ConsultationDto {
  id: number;
  kind: ConsultationKind;
  specialty: string;
  title: string;
  symptoms: string;
  isAnonymous: boolean;
  isEmergency: boolean;
  dependentId: number | null;
  status: ConsultationStatus;
  createdAt: IsoDateTime;
  scheduledAt: IsoDateTime | null;
  doctorId: string | null;
  doctorName: string | null;
  shareHealthProfile: boolean;
  summary: string | null;
  threadId: number | null;
  attachments: AttachmentDto[];
  answers: AnswerDto[];
}
export interface CreateConsultationRequest {
  specialty: string;
  title: string;
  symptoms: string;
  isAnonymous: boolean;
  dependentId: number | null;
  acceptDisclaimer: boolean;
}
export interface CreateConsultationResult {
  consultation: ConsultationDto;
  isEmergency: boolean;
  emergencyMessage: string | null;
  warningSigns: string[];
}
export interface DisclaimerDto {
  text: string;
  emergencyNumber: string;
}
export interface DoctorQueueItemDto {
  id: number;
  specialty: string;
  title: string;
  symptoms: string;
  patientName: string;
  isEmergency: boolean;
  attachmentCount: number;
  createdAt: IsoDateTime;
}
export interface DoctorConsultationDto {
  id: number;
  kind: ConsultationKind;
  specialty: string;
  title: string;
  symptoms: string;
  patientName: string;
  isEmergency: boolean;
  status: ConsultationStatus;
  createdAt: IsoDateTime;
  scheduledAt: IsoDateTime | null;
  healthProfileShared: boolean;
  summary: string | null;
  threadId: number | null;
  attachments: AttachmentDto[];
  answers: AnswerDto[];
}
export interface DoctorProfileDto {
  userId: string;
  name: string;
  specialty: string;
  experienceYears: number | null;
  isVerified: boolean;
  averageRating: number | null;
  ratingsCount: number;
  answeredCount: number;
}
export interface SharedHealthProfileDto {
  bloodType: string | null;
  chronicConditions: string | null;
  currentMedications: string | null;
}
export interface SlotDto {
  id: number;
  startsAt: IsoDateTime;
  endsAt: IsoDateTime;
  isBooked: boolean;
  consultationId: number | null;
}
export interface AvailableSlotDto {
  id: number;
  doctorId: string;
  doctorName: string;
  specialty: string;
  startsAt: IsoDateTime;
  endsAt: IsoDateTime;
}
export interface BookSessionRequest {
  title: string;
  symptoms: string;
  dependentId: number | null;
  acceptDisclaimer: boolean;
}
export interface BookSessionResult {
  consultationId: number;
  slotId: number;
  startsAt: IsoDateTime;
  endsAt: IsoDateTime;
  isEmergency: boolean;
  emergencyMessage: string | null;
}

// ---- Triage (BE3-09) ----
export interface TriageTurn {
  question: string;
  answer: string;
}
export interface TriageRequest {
  symptoms: string;
  age: number | null;
  answers: TriageTurn[];
}
export interface TriageResult {
  isEmergency: boolean;
  warningSigns: string[];
  followUpQuestion: string | null;
  specialty: string | null;
  urgency: TriageUrgency | null;
  advice: string;
  source: "ai" | "rules";
  disclaimer: string;
}

// ---- Blood (BE3-06) ----
export interface RegisterDonorRequest {
  bloodType: string;
  governorate: string;
  lat: number;
  lng: number;
  isAvailable: boolean;
  lastDonationDate: IsoDate | null;
}
export interface BloodDonorDto extends RegisterDonorRequest {
  canDonateFrom: IsoDate | null;
}
export interface CreateBloodRequest {
  bloodType: string;
  units: number;
  hospitalName: string;
  governorate: string;
  lat: number;
  lng: number;
  radiusKm: number | null;
  urgency: NeedUrgency;
  note: string | null;
}
export interface BloodRequestDto {
  id: number;
  bloodType: string;
  units: number;
  hospitalName: string;
  governorate: string;
  radiusKm: number;
  urgency: NeedUrgency;
  note: string | null;
  status: BloodRequestStatus;
  alertedDonors: number;
  responsesCount: number;
  createdAt: IsoDateTime;
}
export interface NearbyBloodRequestDto {
  id: number;
  bloodType: string;
  units: number;
  hospitalName: string;
  governorate: string;
  urgency: NeedUrgency;
  note: string | null;
  distanceKm: number;
  alreadyResponded: boolean;
  createdAt: IsoDateTime;
}
export interface BloodResponderDto {
  responseId: number;
  donorName: string;
  phoneNumber: string | null;
  bloodType: string;
  distanceKm: number;
  message: string | null;
  createdAt: IsoDateTime;
}

// ---- Notifications (BE3-02) ----
export interface NotificationDto {
  id: number;
  type: NotificationType;
  title: string;
  body: string;
  link: string | null;
  isRead: boolean;
  createdAt: IsoDateTime;
}

// ---- Catalog administration (BE2-16) ----
export interface IngredientDto {
  id: number;
  name: string;
  isBanned: boolean;
  medicineCount: number;
}
export interface BanResultDto {
  activeIngredientId: number;
  cancelledListings: number;
}
export interface SaveCategoryRequest {
  name: string;
  requiresPrescription: boolean;
}
export interface SaveMedicineRequest {
  brandName: string;
  categoryId: number;
  isColdChain: boolean;
  ingredients: { activeIngredientId: number; strength: string }[];
}

// ---- Shortages (BE3-10) ----
export interface GovernorateShortageDto {
  governorate: string;
  normalNeeds: number;
  urgentNeeds: number;
  criticalNeeds: number;
  openBloodRequests: number;
  availableListings: number;
  demand: number;
  intensity: number;
  topMedicines: string[];
}
export interface ShortageHeatmapDto {
  generatedAt: IsoDateTime;
  medicineId: number | null;
  governorates: GovernorateShortageDto[];
}
