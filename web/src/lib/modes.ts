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
  summary:
    "New information and tactics for the driver, as notifications. Coming last, once the Pit wall has it.",
  icon: SteeringWheelIcon,
}

export const pitWall: Mode = {
  path: "/pit-wall",
  title: "Pit Wall",
  summary:
    "For a race engineer making quick decisions without watching the game.",
  icon: HeadsetIcon,
}

export const factory: Mode = {
  path: "/factory",
  title: "Factory",
  summary: "Full analysis of past races, for finding time.",
  icon: FactoryIcon,
}

export const modes: readonly Mode[] = [driving, pitWall, factory]
