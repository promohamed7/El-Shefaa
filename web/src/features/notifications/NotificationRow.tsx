// One notification in a list: opening it marks it read and follows its link. Used by the notifications page and the
// home page, so it lives apart from the (lazily loaded) page.
import { useNavigate } from "react-router";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { notificationsApi } from "@/api/care";
import { keys } from "@/api/keys";
import type { NotificationDto } from "@/api/types";
import { isolateOtherScript } from "@/i18n/bilingual";
import { useI18n } from "@/i18n/I18nProvider";

export function NotificationRow({ notification: n }: { notification: NotificationDto }) {
  const { t, ago, lang } = useI18n();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const read = useMutation({
    mutationFn: () => notificationsApi.markRead(n.id),
    onSettled: () => queryClient.invalidateQueries({ queryKey: keys.notifications }),
  });
  const open = () => {
    if (!n.isRead) read.mutate();
    if (n.link?.startsWith("/")) navigate(n.link);
  };
  return (
    <li className={`rows__item notification${n.isRead ? "" : " notification--unread"}`}>
      <button type="button" className="rows__link" onClick={open}>
        <span className="rows__main">
          <strong>{t.notificationTitle[n.type] ?? n.title}</strong>
          <span className="meta" dir="auto">
            {isolateOtherScript(n.body, lang)}
          </span>
        </span>
        <span className="rows__side">
          {!n.isRead && <span className="dot" aria-label={t.notifications.newBadge} />}
          <span className="meta">{ago(n.createdAt)}</span>
        </span>
      </button>
    </li>
  );
}
