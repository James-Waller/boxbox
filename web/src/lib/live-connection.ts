import {
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
  type ISubscription,
} from "@microsoft/signalr"

import type { LiveMessage } from "@/lib/live-message"
import { applyMessage, setConnection } from "@/lib/live-store"

const hubPath = "/api/live"
const retryDelayMs = 2_000

function wait(delayMs: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, delayMs))
}

export function connectToBoxBox(): void {
  const connection = new HubConnectionBuilder()
    .withUrl(hubPath)
    .withAutomaticReconnect({
      nextRetryDelayInMilliseconds: () => retryDelayMs,
    })
    .configureLogging(LogLevel.Warning)
    .build()
  let subscription: ISubscription<LiveMessage> | null = null

  function streamLive(): void {
    subscription?.dispose()
    subscription = connection.stream<LiveMessage>("StreamLive").subscribe({
      next: applyMessage,
      complete: () => undefined,
      error: () => {
        setTimeout(() => {
          if (connection.state === HubConnectionState.Connected) {
            streamLive()
          }
        }, retryDelayMs)
      },
    })
  }

  async function start(): Promise<void> {
    for (;;) {
      try {
        await connection.start()
        setConnection("connected")
        streamLive()
        return
      } catch {
        await wait(retryDelayMs)
      }
    }
  }

  connection.onreconnecting(() => {
    setConnection("reconnecting")
  })
  connection.onreconnected(() => {
    setConnection("connected")
    streamLive()
  })
  connection.onclose(() => {
    setConnection("reconnecting")
    void start()
  })

  void start()
}
