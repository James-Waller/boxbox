import { useSyncExternalStore } from "react"

import type {
  CarTiming,
  DriverList,
  ListenerStatus,
  LiveMessage,
} from "@/lib/live-message"

export type ConnectionState = "connecting" | "connected" | "reconnecting"

export interface LiveState {
  connection: ConnectionState
  cars: readonly CarTiming[]
  drivers: DriverList
  listenerStatus: ListenerStatus | null
}

type Listener = () => void

const listeners = new Set<Listener>()

let drawn: LiveState = {
  connection: "connecting",
  cars: [],
  drivers: { playerCarIndex: null, cars: [] },
  listenerStatus: null,
}
let pending: LiveState = drawn
let isDrawScheduled = false

function draw(): void {
  isDrawScheduled = false
  drawn = pending
  listeners.forEach((listener) => {
    listener()
  })
}

function update(change: Partial<LiveState>): void {
  pending = { ...pending, ...change }

  if (!isDrawScheduled) {
    isDrawScheduled = true
    requestAnimationFrame(draw)
  }
}

export function applyMessage(message: LiveMessage): void {
  update({
    cars: message.snapshot.cars,
    drivers: message.drivers ?? pending.drivers,
    listenerStatus: message.listenerStatus ?? pending.listenerStatus,
  })
}

export function setConnection(connection: ConnectionState): void {
  update({ connection })
}

function subscribe(listener: Listener): () => void {
  listeners.add(listener)

  return (): void => {
    listeners.delete(listener)
  }
}

export function useLive<T>(select: (state: LiveState) => T): T {
  return useSyncExternalStore(subscribe, () => select(drawn))
}
