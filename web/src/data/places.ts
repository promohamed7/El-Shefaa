// The 27 governorates of Egypt. The English name is the value sent to the API, in every form, so the heatmap
// groups the same governorate under one name whatever the interface language (docs/BE3-Frontend-Guide.md).
// lat/lng is roughly the capital of the governorate: a starting point when the user does not share their location.

export interface Governorate {
  value: string;
  ar: string;
  en: string;
  lat: number;
  lng: number;
}

export const GOVERNORATES: Governorate[] = [
  { value: "Cairo", ar: "القاهرة", en: "Cairo", lat: 30.0444, lng: 31.2357 },
  { value: "Giza", ar: "الجيزة", en: "Giza", lat: 30.0131, lng: 31.2089 },
  { value: "Alexandria", ar: "الإسكندرية", en: "Alexandria", lat: 31.2001, lng: 29.9187 },
  { value: "Qalyubia", ar: "القليوبية", en: "Qalyubia", lat: 30.4597, lng: 31.1786 },
  { value: "Dakahlia", ar: "الدقهلية", en: "Dakahlia", lat: 31.0409, lng: 31.3785 },
  { value: "Sharqia", ar: "الشرقية", en: "Sharqia", lat: 30.5877, lng: 31.502 },
  { value: "Gharbia", ar: "الغربية", en: "Gharbia", lat: 30.7865, lng: 31.0004 },
  { value: "Monufia", ar: "المنوفية", en: "Monufia", lat: 30.5972, lng: 30.9876 },
  { value: "Beheira", ar: "البحيرة", en: "Beheira", lat: 31.0341, lng: 30.4682 },
  { value: "Kafr El Sheikh", ar: "كفر الشيخ", en: "Kafr El Sheikh", lat: 31.1107, lng: 30.9388 },
  { value: "Damietta", ar: "دمياط", en: "Damietta", lat: 31.4165, lng: 31.8133 },
  { value: "Port Said", ar: "بورسعيد", en: "Port Said", lat: 31.2653, lng: 32.3019 },
  { value: "Ismailia", ar: "الإسماعيلية", en: "Ismailia", lat: 30.5965, lng: 32.2715 },
  { value: "Suez", ar: "السويس", en: "Suez", lat: 29.9668, lng: 32.5498 },
  { value: "North Sinai", ar: "شمال سيناء", en: "North Sinai", lat: 31.1316, lng: 33.7984 },
  { value: "South Sinai", ar: "جنوب سيناء", en: "South Sinai", lat: 28.2366, lng: 33.6254 },
  { value: "Faiyum", ar: "الفيوم", en: "Faiyum", lat: 29.3084, lng: 30.8428 },
  { value: "Beni Suef", ar: "بني سويف", en: "Beni Suef", lat: 29.0661, lng: 31.0994 },
  { value: "Minya", ar: "المنيا", en: "Minya", lat: 28.0871, lng: 30.7618 },
  { value: "Asyut", ar: "أسيوط", en: "Asyut", lat: 27.1809, lng: 31.1837 },
  { value: "Sohag", ar: "سوهاج", en: "Sohag", lat: 26.5591, lng: 31.6957 },
  { value: "Qena", ar: "قنا", en: "Qena", lat: 26.1551, lng: 32.716 },
  { value: "Luxor", ar: "الأقصر", en: "Luxor", lat: 25.6872, lng: 32.6396 },
  { value: "Aswan", ar: "أسوان", en: "Aswan", lat: 24.0889, lng: 32.8998 },
  { value: "Red Sea", ar: "البحر الأحمر", en: "Red Sea", lat: 27.2579, lng: 33.8116 },
  { value: "New Valley", ar: "الوادي الجديد", en: "New Valley", lat: 25.4515, lng: 30.5464 },
  { value: "Matrouh", ar: "مطروح", en: "Matrouh", lat: 31.3543, lng: 27.2373 },
];

const byKey = new Map<string, Governorate>();
for (const g of GOVERNORATES) {
  byKey.set(g.value.toLowerCase(), g);
  byKey.set(g.ar, g);
}

/** The governorate for a stored value, whether it was saved in English or Arabic. */
/** The governorate whose center is closest to a point (rough, good enough to prefill a form). */
export function nearestGovernorate(lat: number, lng: number): Governorate {
  let best = GOVERNORATES[0];
  let bestD = Infinity;
  for (const g of GOVERNORATES) {
    const d = (g.lat - lat) ** 2 + ((g.lng - lng) * Math.cos((lat * Math.PI) / 180)) ** 2;
    if (d < bestD) {
      bestD = d;
      best = g;
    }
  }
  return best;
}

export function findGovernorate(value: string | null | undefined): Governorate | undefined {
  if (!value) return undefined;
  return byKey.get(value.trim().toLowerCase()) ?? byKey.get(value.trim());
}

/** Medical specialties as the API names them (src/Shefaa.Core/Constants/Specialties.cs), with Arabic names. */
export const SPECIALTIES: Record<string, { ar: string; en: string }> = {
  "General Practice": { ar: "ممارس عام", en: "General practice" },
  "Internal Medicine": { ar: "باطنة", en: "Internal medicine" },
  Pediatrics: { ar: "أطفال", en: "Pediatrics" },
  Cardiology: { ar: "قلب", en: "Cardiology" },
  Dermatology: { ar: "جلدية", en: "Dermatology" },
  Gynecology: { ar: "نسا وتوليد", en: "Gynecology" },
  Orthopedics: { ar: "عظام", en: "Orthopedics" },
  ENT: { ar: "أنف وأذن وحنجرة", en: "ENT" },
  Ophthalmology: { ar: "عيون", en: "Ophthalmology" },
  Neurology: { ar: "مخ وأعصاب", en: "Neurology" },
  Psychiatry: { ar: "نفسية", en: "Psychiatry" },
  Dentistry: { ar: "أسنان", en: "Dentistry" },
  Urology: { ar: "مسالك بولية", en: "Urology" },
  Endocrinology: { ar: "غدد صماء", en: "Endocrinology" },
  Gastroenterology: { ar: "جهاز هضمي", en: "Gastroenterology" },
  Pulmonology: { ar: "صدر", en: "Pulmonology" },
};

export const BLOOD_TYPES = ["A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"] as const;
