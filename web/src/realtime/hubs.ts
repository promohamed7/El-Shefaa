// SignalR connections: one per hub for the whole app, started on sign-in and stopped on sign-out. The SignalR
// client is loaded on first use, so visitors who never sign in never download it. Components talk to a Hub, never
// to the connection: handlers and status listeners added here survive reconnects and a rebuilt connection.
import type { HubConnection } from "@microsoft/signalr";
import { API_URL, accessToken } from "@/api/client";

// eslint-disable-next-line @typescript-eslint/no-explicit-any -- SignalR handlers take whatever the server sends
type Handler = (...args: any[]) => void;
type StatusListener = (up: boolean) => void;

class Hub {
  private connection: HubConnection | null = null;
  private building: Promise<HubConnection> | null = null;
  private starting: Promise<void> | null = null;
  private readonly handlers = new Map<string, Set<Handler>>();
  private readonly listeners = new Set<StatusListener>();
  private readonly path: string;

  constructor(path: string) {
    this.path = path;
  }

  private async build(): Promise<HubConnection> {
    const { HubConnectionBuilder, LogLevel } = await import("@microsoft/signalr");
    const connection = new HubConnectionBuilder()
      .withUrl(`${API_URL}${this.path}`, { accessTokenFactory: async () => (await accessToken()) ?? "" })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .configureLogging(LogLevel.Warning)
      .build();
    // SignalR cannot remove these callbacks, so they are registered once and fan out to the current listeners.
    connection.onreconnecting(() => this.listeners.forEach((l) => l(false)));
    connection.onreconnected(() => this.listeners.forEach((l) => l(true)));
    connection.onclose(() => this.listeners.forEach((l) => l(false)));
    for (const [event, set] of this.handlers) for (const h of set) connection.on(event, h);
    return connection;
  }

  private async get(): Promise<HubConnection> {
    if (this.connection) return this.connection;
    this.building ??= this.build().then((c) => (this.connection = c));
    return this.building;
  }

  /** Listens to a server event. Returns the function that stops listening. */
  on<T extends unknown[]>(event: string, handler: (...args: T) => void): () => void {
    const h = handler as unknown as Handler;
    const set = this.handlers.get(event) ?? new Set<Handler>();
    set.add(h);
    this.handlers.set(event, set);
    this.connection?.on(event, h);
    return () => {
      set.delete(h);
      this.connection?.off(event, h);
    };
  }

  /** Called with false when the connection drops and true when it is back. Returns the unsubscribe function. */
  onStatus(listener: StatusListener): () => void {
    this.listeners.add(listener);
    return () => this.listeners.delete(listener);
  }

  get connected(): boolean {
    return this.connection?.state === "Connected";
  }

  /** Starts the connection if it is not running. Safe to call many times. */
  async start(): Promise<void> {
    const connection = await this.get();
    if (connection.state === "Disconnected") {
      this.starting ??= connection.start().finally(() => (this.starting = null));
    }
    if (this.starting) await this.starting;
  }

  async invoke(method: string, ...args: unknown[]): Promise<void> {
    await this.start();
    await this.connection!.invoke(method, ...args);
  }

  async stop(): Promise<void> {
    const connection = this.connection;
    this.connection = null;
    this.building = null;
    if (connection) await connection.stop();
  }
}

export const notificationHub = new Hub("/hubs/notifications");
export const chatHub = new Hub("/hubs/chat");
