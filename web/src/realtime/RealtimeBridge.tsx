// Listens to the notification hub while the user is signed in: refreshes the bell and the lists the event touches,
// and shows a short toast.
import { useEffect } from "react";
import { useQueryClient, type QueryKey } from "@tanstack/react-query";
import { keys } from "@/api/keys";
import type { NotificationDto, NotificationType } from "@/api/types";
import { useSession } from "@/auth/useSession";
import { useI18n } from "@/i18n/I18nProvider";
import { useToast } from "@/ui/feedback";
import { chatHub, notificationHub } from "./hubs";

// Which cached lists an event makes stale.
const AFFECTS: Partial<Record<NotificationType, QueryKey[]>> = {
  RequestReceived: [keys.listings],
  RequestAccepted: [keys.myRequests, keys.threads],
  RequestDeclined: [keys.myRequests],
  ReservationReleased: [keys.myRequests, keys.listings],
  ConsultationAnswered: [keys.myConsultations],
  SessionBooked: [keys.myConsultations, keys.mySlots, keys.doctorConsultations, keys.threads],
  SessionCancelled: [keys.myConsultations, keys.mySlots, keys.doctorConsultations],
  SessionCompleted: [keys.myConsultations],
  BloodRequestNearby: [keys.nearbyBlood],
  BloodResponseReceived: [keys.myBlood, ["blood", "responders"]],
  MedicineAvailable: [keys.myNeeds],
  ListingExpiring: [keys.myListings],
  ListingExpired: [keys.myListings],
};

export function RealtimeBridge() {
  const session = useSession();
  const userId = session?.userId;
  const queryClient = useQueryClient();
  const toast = useToast();
  const { t } = useI18n();

  useEffect(() => {
    if (!userId) return;
    const stopListening = notificationHub.on("ReceiveNotification", (n: NotificationDto) => {
      queryClient.invalidateQueries({ queryKey: keys.notifications });
      for (const key of AFFECTS[n.type] ?? []) queryClient.invalidateQueries({ queryKey: key });
      toast(t.notificationTitle[n.type] ?? n.title);
    });
    // Anything that arrived while the socket was down: refresh the bell.
    const unsubscribe = notificationHub.onStatus(
      (up) => up && queryClient.invalidateQueries({ queryKey: keys.notifications }),
    );
    notificationHub.start().catch(() => {
      // The bell still works over REST; the hub retries on the next page load.
    });
    return () => {
      stopListening();
      unsubscribe();
    };
  }, [userId, queryClient, toast, t]);

  // Signed out: close both hubs so the next user gets fresh connections with their own token.
  useEffect(() => {
    if (userId) return;
    void notificationHub.stop();
    void chatHub.stop();
  }, [userId]);

  return null;
}
