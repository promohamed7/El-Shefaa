// React Query keys in one place, so a mutation invalidates exactly the lists it changed.
export const keys = {
  impact: ["impact"] as const,
  heatmap: (medicineId?: number) => ["heatmap", medicineId ?? null] as const,

  categories: ["catalog", "categories"] as const,
  equipmentTypes: ["catalog", "equipment-types"] as const,
  medicines: (query: string) => ["catalog", "medicines", query] as const,
  medicine: (id: number) => ["catalog", "medicine", id] as const,
  alternatives: (id: number) => ["catalog", "alternatives", id] as const,

  listings: ["listings"] as const,
  listingSearch: (params: object) => ["listings", "search", params] as const,
  listing: (id: number) => ["listings", "public", id] as const,
  myListings: ["listings", "mine"] as const,
  myListing: (id: number) => ["listings", "mine", id] as const,
  donorImpact: ["listings", "mine", "impact"] as const,
  incoming: (listingId: number) => ["listings", "incoming", listingId] as const,

  myRequests: ["requests", "mine"] as const,
  handover: (requestId: number) => ["requests", "handover", requestId] as const,
  partnerHandovers: ["partner", "handovers"] as const,

  needsBoard: (params: object) => ["needs", "board", params] as const,
  myNeeds: ["needs", "mine"] as const,

  threads: ["chat", "threads"] as const,
  messages: (threadId: number) => ["chat", "messages", threadId] as const,

  disclaimer: ["care", "disclaimer"] as const,
  myConsultations: ["care", "mine"] as const,
  consultation: (id: number) => ["care", "mine", id] as const,
  doctors: (specialty?: string) => ["care", "doctors", specialty ?? null] as const,
  doctor: (userId: string) => ["care", "doctor", userId] as const,
  slots: (params: object) => ["care", "slots", params] as const,

  doctorQueue: (page: number) => ["doctor", "queue", page] as const,
  doctorConsultations: ["doctor", "consultations"] as const,
  doctorConsultation: (id: number) => ["doctor", "consultations", id] as const,
  doctorHealth: (id: number) => ["doctor", "health", id] as const,
  mySlots: ["doctor", "slots"] as const,

  bloodDonor: ["blood", "donor"] as const,
  myBlood: ["blood", "mine"] as const,
  nearbyBlood: ["blood", "nearby"] as const,
  responders: (id: number) => ["blood", "responders", id] as const,

  notifications: ["notifications"] as const,
  notificationList: (unreadOnly: boolean, page: number) => ["notifications", "list", unreadOnly, page] as const,
  unreadCount: ["notifications", "unread"] as const,

  health: ["account", "health"] as const,
  dependents: ["account", "dependents"] as const,

  adminUsers: (search: string) => ["admin", "users", search] as const,
  adminUser: (userId: string) => ["admin", "user", userId] as const,
  adminVerifications: ["admin", "verifications"] as const,
  adminReports: ["admin", "reports"] as const,
  adminAudit: ["admin", "audit"] as const,
  adminIngredients: (query: string, banned?: boolean) => ["admin", "ingredients", query, banned ?? null] as const,
};
