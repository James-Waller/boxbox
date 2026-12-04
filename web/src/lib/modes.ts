import {
  FactoryIcon,
  HeadsetIcon,
  SteeringWheelIcon,
  type Icon,
} from "@phosphor-icons/react"

export interface Mode {
  path: string
  title: string
  summary: string
  icon: Icon
}

export const driving: Mode = {
  path: "/driving",
  title: "Driving",
  summary: "Glanceable live data for the driver, with alerts.",
  icon: SteeringWheelIcon,
}

export const pitWall: Mode = {
  path: "/pit-wall",
  title: "Pit Wall",
  summary: "Everything live, for whoever sits beside the driver.",
  icon: HeadsetIcon,
}

export const factory: Mode = {
  path: "/factory",
  title: "Factory",
  summary: "History and lap review, after the race.",
  icon: FactoryIcon,
}

export const modes: readonly Mode[] = [driving, pitWall, factory]
