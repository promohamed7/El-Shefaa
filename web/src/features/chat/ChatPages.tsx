// Chat (BE2-10, BE3-05). History comes over REST; new messages arrive over the chat hub while the thread is open.
// Sending goes through the hub when it is connected and falls back to REST, so a flaky socket never loses a message.
import { useEffect, useLayoutEffect, useRef, useState } from "react";
import { Link, useParams } from "react-router";
import { useInfiniteQuery, useQuery, useQueryClient, type InfiniteData } from "@tanstack/react-query";
import { PaperPlaneRight } from "@phosphor-icons/react";
import { ApiError } from "@/api/client";
import { chatApi } from "@/api/donations";
import { keys } from "@/api/keys";
import type { ChatMessageDto } from "@/api/types";
import { useSession } from "@/auth/useSession";
import { useI18n } from "@/i18n/I18nProvider";
import { chatHub } from "@/realtime/hubs";
import { Button, LinkButton, Textarea } from "@/ui/controls";
import { Empty, ErrorNotice, Notice, QueryState, SkeletonList } from "@/ui/feedback";
import { PageHeader } from "@/ui/layout";
import { RateButton, ReportButton } from "@/features/trust/TrustDialogs";

const PAGE = 50;

export function ChatListPage() {
  const { t, ago } = useI18n();
  const threads = useQuery({ queryKey: keys.threads, queryFn: chatApi.threads });
  return (
    <div className="page page--narrow">
      <PageHeader title={t.chat.title} />
      <QueryState query={threads} empty={(list) => list.length === 0 && <Empty>{t.chat.empty}</Empty>}>
        {(list) => (
          <ul className="rows">
            {list.map((th) => (
              <li key={th.threadId} className="rows__item">
                <Link to={`/chat/${th.threadId}`} className="rows__link">
                  <span className="rows__main">
                    <strong>
                      <bdi>{th.otherPartyName}</bdi>
                    </strong>
                    <span className="meta">{t.chat.about(th.itemName)}</span>
                  </span>
                  <span className="rows__side meta">{ago(th.createdAt)}</span>
                </Link>
              </li>
            ))}
          </ul>
        )}
      </QueryState>
    </div>
  );
}

type Pages = InfiniteData<ChatMessageDto[], number | undefined>;

function useLiveThread(threadId: number) {
  const queryClient = useQueryClient();
  const [live, setLive] = useState(false);

  useEffect(() => {
    let active = true;
    const join = () =>
      chatHub
        .invoke("JoinThread", threadId)
        .then(() => active && setLive(true))
        .catch(() => active && setLive(false));
    const stopListening = chatHub.on("ReceiveMessage", (m: ChatMessageDto) => {
      if (m.threadId !== threadId) return;
      queryClient.setQueryData<Pages>(keys.messages(threadId), (data) => appendMessage(data, m));
    });
    const unsubscribe = chatHub.onStatus((up) => {
      if (!active) return;
      if (!up) {
        setLive(false);
        return;
      }
      // A reconnect is a new connection: join again and reload what arrived while the socket was down.
      void join();
      queryClient.invalidateQueries({ queryKey: keys.messages(threadId) });
    });
    void join();

    return () => {
      active = false;
      stopListening();
      unsubscribe();
      if (chatHub.connected) void chatHub.invoke("LeaveThread", threadId).catch(() => {});
    };
  }, [threadId, queryClient]);

  return live;
}

function appendMessage(data: Pages | undefined, m: ChatMessageDto): Pages | undefined {
  if (!data) return data;
  if (data.pages.some((page) => page.some((x) => x.id === m.id))) return data;
  // pages[0] is the newest page.
  const [newest, ...rest] = data.pages;
  return { ...data, pages: [[...newest, m], ...rest] };
}

export function ChatThreadPage() {
  const threadId = Number(useParams().threadId);
  const { t, dateTime } = useI18n();
  const session = useSession();
  const queryClient = useQueryClient();
  const live = useLiveThread(threadId);
  const threads = useQuery({ queryKey: keys.threads, queryFn: chatApi.threads });
  const thread = threads.data?.find((th) => th.threadId === threadId);

  const messages = useInfiniteQuery({
    queryKey: keys.messages(threadId),
    queryFn: ({ pageParam }) => chatApi.messages(threadId, pageParam, PAGE),
    initialPageParam: undefined as number | undefined,
    getNextPageParam: (last) => (last.length === PAGE ? last[0].id : undefined),
  });

  const [text, setText] = useState("");
  const [sending, setSending] = useState(false);
  const [sendError, setSendError] = useState<unknown>(null);
  const [readOnly, setReadOnly] = useState(false);
  const bottom = useRef<HTMLDivElement>(null);

  const ordered = messages.data ? [...messages.data.pages].reverse().flat() : [];
  const lastId = ordered.at(-1)?.id;
  useLayoutEffect(() => {
    bottom.current?.scrollIntoView({ block: "end" });
  }, [lastId]);

  const other = ordered.find((m) => m.senderId !== session?.userId);

  const send = async () => {
    const content = text.trim();
    if (!content) return;
    setSending(true);
    setSendError(null);
    try {
      if (live && chatHub.connected) {
        await chatHub.invoke("SendMessage", threadId, content);
      } else {
        const message = await chatApi.send(threadId, content);
        queryClient.setQueryData<Pages>(keys.messages(threadId), (data) => appendMessage(data, message));
      }
      setText("");
    } catch (e) {
      const message = e instanceof Error ? e.message : "";
      if (/read-only/i.test(message) || (e instanceof ApiError && /read-only/i.test(e.detail ?? ""))) setReadOnly(true);
      else setSendError(e instanceof ApiError ? e : new ApiError(0, message, null));
    } finally {
      setSending(false);
    }
  };

  return (
    <div className="page page--narrow chat">
      <PageHeader
        back={
          <LinkButton variant="quiet" to="/chat">
            {t.common.back}
          </LinkButton>
        }
        title={thread ? <bdi>{thread.otherPartyName}</bdi> : t.chat.title}
        lead={
          <span className="row row--tight">
            {thread && <Link to={`/listings/${thread.listingId}`}>{t.chat.about(thread.itemName)}</Link>}
            <span className={`live${live ? " live--on" : ""}`}>{live ? t.chat.live : t.chat.offline}</span>
          </span>
        }
        actions={
          other && (
            <>
              <RateButton userId={other.senderId} name={other.senderName} />
              <ReportButton targetType="User" targetId={other.senderId} />
            </>
          )
        }
      />

      <div className="chat__log" aria-live="polite" aria-busy={messages.isPending || undefined}>
        {messages.hasNextPage && (
          <Button variant="quiet" busy={messages.isFetchingNextPage} onClick={() => messages.fetchNextPage()}>
            {t.chat.older}
          </Button>
        )}
        {messages.isPending ? (
          <SkeletonList count={2} />
        ) : messages.error ? (
          <ErrorNotice error={messages.error} onRetry={() => messages.refetch()} />
        ) : ordered.length === 0 ? (
          <p className="meta chat__empty">{t.chat.noMessages}</p>
        ) : (
          <ol className="chat__messages">
            {ordered.map((m) => {
              const mine = m.senderId === session?.userId;
              return (
                <li key={m.id} className={`bubble${mine ? " bubble--mine" : ""}`}>
                  {!mine && (
                    <span className="bubble__name">
                      <bdi>{m.senderName}</bdi>
                    </span>
                  )}
                  <p dir="auto">{m.content}</p>
                  <time className="bubble__time" dateTime={m.sentAt}>
                    {dateTime(m.sentAt)}
                  </time>
                </li>
              );
            })}
          </ol>
        )}
        <div ref={bottom} />
      </div>

      {readOnly ? (
        <Notice>{t.chat.readOnly}</Notice>
      ) : (
        <form
          className="chat__composer"
          onSubmit={(e) => {
            e.preventDefault();
            void send();
          }}
        >
          <label className="visually-hidden" htmlFor="chat-input">
            {t.chat.placeholder}
          </label>
          <Textarea
            id="chat-input"
            rows={2}
            maxLength={2000}
            dir="auto"
            placeholder={t.chat.placeholder}
            value={text}
            onChange={(e) => setText(e.target.value)}
            onKeyDown={(e) => {
              if (e.key === "Enter" && !e.shiftKey && !e.nativeEvent.isComposing) {
                e.preventDefault();
                void send();
              }
            }}
          />
          <Button
            type="submit"
            variant="primary"
            busy={sending}
            disabled={!text.trim()}
            icon={<PaperPlaneRight size={20} aria-hidden="true" className="flip-rtl" />}
          >
            {t.common.send}
          </Button>
        </form>
      )}
      {sendError != null && <ErrorNotice error={sendError} />}
    </div>
  );
}
