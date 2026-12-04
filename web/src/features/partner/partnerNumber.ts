// The API returns the partner number (PartnerProfile.Id) only once, when the profile is created, and has no read
// for it afterwards. The app keeps it on this device so the pharmacy can find it again.
const key = (userId: string) => `wasla.partner.${userId}`;

export const partnerNumber = {
  get(userId: string): number | null {
    const value = localStorage.getItem(key(userId));
    return value ? Number(value) : null;
  },
  set(userId: string, id: number) {
    localStorage.setItem(key(userId), String(id));
  },
};
