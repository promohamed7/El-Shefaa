// Notifications (BE3-02). The title comes from the type, in the interface language; the server's sentence (English)
// stays underneath as detail. Opening one marks it read and follows its link.
import { useState } from "react";
import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { notificationsApi } from "@/api/care";
import { keys } from "@/api/keys";
import { useI18n } from "@/i18n/I18nProvider";
import { Button, Check } from "@/ui/controls";
import { Empty, QueryState, useErrorToast } from "@/ui/feedback";
import { PageHeader, Pager } from "@/ui/layout";
import { NotificationRow } from "./NotificationRow";

const PAGE_SIZE = 20;

export function NotificationsPage() {
  const { t } = useI18n();
  const queryClient = useQueryClient();
  const errorToast = useErrorToast();
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [page, setPage] = useState(1);
  const list = useQuery({
    queryKey: keys.notificationList(unreadOnly, page),
    queryFn: () => notificationsApi.list(unreadOnly, page, PAGE_SIZE),
    placeholderData: keepPreviousData,
  });
  const unread = useQuery({ queryKey: keys.unreadCount, queryFn: notificationsApi.unreadCount });
  const markAll = useMutation({
    mutationFn: notificationsApi.markAllRead,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: keys.notifications }),
    onError: errorToast,
  });
  const count = unread.data?.count ?? 0;

  return (
    <div className="page page--narrow">
      <PageHeader
        title={t.notifications.title}
        lead={count > 0 ? t.notifications.unread(count) : undefined}
        actions={
          count > 0 && (
            <Button variant="quiet" busy={markAll.isPending} onClick={() => markAll.mutate()}>
              {t.notifications.markAll}
            </Button>
          )
        }
      />
      <Check
        label={t.notifications.unreadOnly}
        checked={unreadOnly}
        onChange={(e) => {
          setUnreadOnly(e.target.checked);
          setPage(1);
        }}
      />
      <QueryState
        query={list}
        empty={(items) => items.length === 0 && page === 1 && <Empty>{t.notifications.empty}</Empty>}
      >
        {(items) => (
          <>
            <ul className="rows notifications" aria-busy={list.isFetching || undefined}>
              {items.map((n) => (
                <NotificationRow key={n.id} notification={n} />
              ))}
            </ul>
            <Pager page={page} onPage={setPage} hasMore={items.length === PAGE_SIZE} />
          </>
        )}
      </QueryState>
    </div>
  );
}
