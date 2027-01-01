import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from "@microsoft/signalr"

import type { LiveMessage } from "@/lib/live-message"
import { applyMessage, setConnection } from "@/lib/live-store"

const hubPath = "/api/live"
const retryDelayMs = 2_000

function wait(delayMs: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, delayMs))
}

export function connectToBoxBox(): void {
  const connection: HubConnection = new HubConnectionBuilder()
    .withUrl(hubPath)
    .withAutomaticReconnect({
      nextRetryDelayInMilliseconds: () => retryDelayMs,
    })
    .configureLogging(LogLevel.Warning)
    .build()
  let reading = 0

  async function readLive(): Promise<void> {
    const read = ++reading

    while (
      read === reading &&
      connection.state === HubConnectionState.Connected
    ) {
      try {
        applyMessage(await connection.invoke<LiveMessage>("ReadNext"))
      } catch {
        await wait(retryDelayMs)
      }
    }
  }

  async function start(): Promise<void> {
    for (;;) {
      try {
        await connection.start()
        setConnection("connected")
        void readLive()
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
    void readLive()
  })
  connection.onclose(() => {
    setConnection("reconnecting")
    void start()
  })

  void start()
}
