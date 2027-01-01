# F1 25: 2026 Season Pack - UDP Telemetry Specification

Reference summary of EA's UDP output for the 2026 Season Pack (packet format `2026`, spec version 1.2).

> Provided under licence from EA for reference purposes only. EA make no representations or warranties about the accuracy or reliability of the information for any specific purpose.

## Quick Facts

| | |
|---|---|
| Packet format | `2026` |
| Max cars (`cs_maxNumCarsInUDPData`) | 24 |
| Byte order | Little endian |
| Padding | None, all structs packed |
| Wheel array order | 0 = RL, 1 = RR, 2 = FL, 3 = FR |
| Default port | 20777 |
| Vehicle index | Assigned at session start, never changes |

## Packets

| ID | Packet | Description | Size | Frequency | Ver |
|---|---|---|---|---|---|
| 0 | Motion | Motion data for the player's car, only sent while the player is in control | 1325 | Menu rate | 1 |
| 1 | Session | Data about the session, such as track and time left | 926 | 2/sec | 1 |
| 2 | Lap Data | Lap times of all cars in the session | 1399 | Menu rate | 1 |
| 3 | Event | Notable events that happen during a session | 45 | On occurrence | 1 |
| 4 | Participants | List of participants, mostly relevant for multiplayer | 1470 | 0.2/sec | 1 |
| 5 | Car Setups | Car setups for cars in the race | 1233 | 2/sec | 1 |
| 6 | Car Telemetry | Telemetry data for all cars | 1448 | Menu rate | 1 |
| 7 | Car Status | Status data for all cars | 1445 | Menu rate | 1 |
| 8 | Final Classification | Final classification confirmation at the end of a race | 1134 | Once at race end | 1 |
| 9 | Lobby Info | Information about players in a multiplayer lobby | 1062 | 2/sec in lobby | 1 |
| 10 | Car Damage | Damage status for all cars | 1133 | 10/sec | 1 |
| 11 | Session History | Lap and tyre data for the session | 1460 | 20/sec, cycling cars | 1 |
| 12 | Tyre Sets | Extended tyre set data | 231 | 20/sec, cycling cars | 1 |
| 13 | Motion Ex | Extended motion data for the player car | 273 | Menu rate | 1 |
| 14 | Time Trial | Time trial specific data | 104 | 1/sec, time trial only | 1 |
| 15 | Lap Positions | Lap positions on each lap so a chart can be constructed | 1231 | 1/sec | 1 |
| 16 | Car Telemetry 2 | Additional telemetry for all cars, new in the 2026 Season Pack | 269 | Menu rate | 1 |

EA describe Motion as data for the player's car, but its array (`m_carMotionData[24]`) holds every car.

Packets at menu rate are sent together on the same frame. Frame 1 carries session, participants, car setups, lap data, motion, car telemetry, car status, car damage and motion ex, all at timestamp `0.000`.

## Constants

| Constant | Value |
|---|---|
| `cs_maxNumCarsInUDPData` | 24 |
| `cs_maxParticipantNameLen` | 32 |
| `cs_maxTyreStints` | 8 |
| `cs_maxNumTyreSets` | 20 |
| `cs_maxMarshalZonesPerLap` | 21 |
| `cs_maxWeatherForecastSamples` | 64 |
| `cs_maxSessionsInWeekend` | 12 |
| `cs_maxNumLapsInHistory` | 100 |
| `cs_maxNumLapsInLapPositionsHistoryPacket` | 50 |
| `cs_eventStringCodeLen` | 4 |
| `cs_maxActiveAeroZonesPerLap` | 8 |
| `cs_maxDRSZonesPerLap` | 4 |

## Packet Header

Present on every packet.

| Field | Type | Units | Description |
|---|---|---|---|
| `m_packetFormat` | uint16 | - | 2026 |
| `m_gameYear` | uint8 | - | Last two digits of game year |
| `m_gameMajorVersion` | uint8 | - | Major version |
| `m_gameMinorVersion` | uint8 | - | Minor version |
| `m_packetVersion` | uint8 | - | Version of this packet type, from 1 |
| `m_packetId` | uint8 | - | Packet type, see packet table |
| `m_sessionUID` | uint64 | - | Unique session identifier |
| `m_sessionTime` | float | seconds | Session timestamp |
| `m_frameIdentifier` | uint32 | - | Frame the data was retrieved on |
| `m_overallFrameIdentifier` | uint32 | - | Frame counter that does not rewind after a flashback |
| `m_playerCarIndex` | uint8 | - | Player's index in every per-car array |
| `m_secondaryPlayerCarIndex` | uint8 | - | Splitscreen second player, 255 if none |

---

## Motion (0)

Physics data for all cars.

### CarMotionData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_worldPositionX/Y/Z` | float | metres | World space position |
| `m_worldVelocityX/Y/Z` | float | m/s | World space velocity |
| `m_worldForwardDirX/Y/Z` | int16 | normalised | Divide by 32767.0f |
| `m_worldRightDirX/Y/Z` | int16 | normalised | Divide by 32767.0f |
| `m_gForceLateral` | int16 | G x1000 | Quantised, divide by 1000.0f |
| `m_gForceLongitudinal` | int16 | G x1000 | Quantised, divide by 1000.0f |
| `m_gForceVertical` | int16 | G x1000 | Quantised, divide by 1000.0f |
| `m_yaw` | float | radians | |
| `m_pitch` | float | radians | |
| `m_roll` | float | radians | |

### PacketMotionData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_header` | PacketHeader | - | |
| `m_carMotionData[24]` | CarMotionData | - | All cars |

---

## Session (1)

### MarshalZone

| Field | Type | Units | Description |
|---|---|---|---|
| `m_zoneStart` | float | fraction 0..1 | Point through the lap the zone starts |
| `m_zoneFlag` | int8 | - | -1 invalid, 0 none, 1 green, 2 blue, 3 yellow |

### ActiveAeroZone / DRSZone

| Field | Type | Units | Description |
|---|---|---|---|
| `m_zoneStart` | float | fraction 0..1 | Point through the lap the zone starts |
| `m_zoneEnd` | float | fraction 0..1 | Point through the lap the zone ends |

### WeatherForecastSample

| Field | Type | Units | Description |
|---|---|---|---|
| `m_sessionType` | uint8 | - | See session types |
| `m_timeOffset` | uint8 | minutes | How far ahead the forecast is for |
| `m_weather` | uint8 | - | 0 clear, 1 light cloud, 2 overcast, 3 light rain, 4 heavy rain, 5 storm |
| `m_trackTemperature` | int8 | celsius | |
| `m_trackTemperatureChange` | int8 | - | 0 up, 1 down, 2 no change |
| `m_airTemperature` | int8 | celsius | |
| `m_airTemperatureChange` | int8 | - | 0 up, 1 down, 2 no change |
| `m_rainPercentage` | uint8 | percentage | Chance of rain, 0-100 |

### PacketSessionData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_header` | PacketHeader | - | |
| `m_weather` | uint8 | - | 0 clear, 1 light cloud, 2 overcast, 3 light rain, 4 heavy rain, 5 storm |
| `m_trackTemperature` | int8 | celsius | |
| `m_airTemperature` | int8 | celsius | |
| `m_totalLaps` | uint8 | laps | Total laps in the race |
| `m_trackLength` | uint16 | metres | |
| `m_sessionType` | uint8 | - | See session types |
| `m_trackId` | int8 | - | -1 unknown, see track IDs |
| `m_formula` | uint8 | - | 0 F1 Modern, 1 F1 Classic, 2 F2, 3 F1 Generic, 4 Beta, 6 Esports, 8 F1 World, 9 F1 Elimination, 13 F1 26 |
| `m_sessionTimeLeft` | uint16 | seconds | |
| `m_sessionDuration` | uint16 | seconds | |
| `m_pitSpeedLimit` | uint8 | km/h | |
| `m_gamePaused` | uint8 | - | Network game only |
| `m_isSpectating` | uint8 | - | |
| `m_spectatorCarIndex` | uint8 | - | |
| `m_sliProNativeSupport` | uint8 | - | 0 inactive, 1 active |
| `m_numMarshalZones` | uint8 | count | Zones populated below |
| `m_marshalZones[21]` | MarshalZone | - | |
| `m_safetyCarStatus` | uint8 | - | 0 none, 1 full, 2 virtual, 3 formation lap |
| `m_networkGame` | uint8 | - | 0 offline, 1 online |
| `m_numWeatherForecastSamples` | uint8 | count | Samples populated below |
| `m_weatherForecastSamples[64]` | WeatherForecastSample | - | |
| `m_forecastAccuracy` | uint8 | - | 0 perfect, 1 approximate |
| `m_aiDifficulty` | uint8 | - | 0-110 |
| `m_seasonLinkIdentifier` | uint32 | - | Persists across saves |
| `m_weekendLinkIdentifier` | uint32 | - | Persists across saves |
| `m_sessionLinkIdentifier` | uint32 | - | Persists across saves |
| `m_pitStopWindowIdealLap` | uint8 | lap number | Player only |
| `m_pitStopWindowLatestLap` | uint8 | lap number | Player only |
| `m_pitStopRejoinPosition` | uint8 | position | Player only |
| `m_steeringAssist` | uint8 | - | 0 off, 1 on |
| `m_brakingAssist` | uint8 | - | 0 off, 1 low, 2 medium, 3 high |
| `m_gearboxAssist` | uint8 | - | 1 manual, 2 manual and suggested, 3 auto |
| `m_pitAssist` | uint8 | - | 0 off, 1 on |
| `m_pitReleaseAssist` | uint8 | - | 0 off, 1 on |
| `m_ERSAssist` | uint8 | - | 0 off, 1 on |
| `m_DRSAssist` | uint8 | - | 0 off, 1 on |
| `m_dynamicRacingLine` | uint8 | - | 0 off, 1 corners only, 2 full |
| `m_dynamicRacingLineType` | uint8 | - | 0 2D, 1 3D |
| `m_gameMode` | uint8 | - | See game mode IDs |
| `m_ruleSet` | uint8 | - | See ruleset IDs |
| `m_timeOfDay` | uint32 | minutes | Since midnight |
| `m_sessionLength` | uint8 | - | 0 none, 2 very short, 3 short, 4 medium, 5 medium long, 6 long, 7 full |
| `m_speedUnitsLeadPlayer` | uint8 | - | 0 MPH, 1 KPH |
| `m_temperatureUnitsLeadPlayer` | uint8 | - | 0 Celsius, 1 Fahrenheit |
| `m_speedUnitsSecondaryPlayer` | uint8 | - | 0 MPH, 1 KPH |
| `m_temperatureUnitsSecondaryPlayer` | uint8 | - | 0 Celsius, 1 Fahrenheit |
| `m_numSafetyCarPeriods` | uint8 | count | |
| `m_numVirtualSafetyCarPeriods` | uint8 | count | |
| `m_numRedFlagPeriods` | uint8 | count | |
| `m_equalCarPerformance` | uint8 | - | 0 off, 1 on |
| `m_recoveryMode` | uint8 | - | 0 none, 1 flashbacks, 2 auto-recovery |
| `m_flashbackLimit` | uint8 | - | 0 low, 1 medium, 2 high, 3 unlimited |
| `m_surfaceType` | uint8 | - | 0 simplified, 1 realistic |
| `m_lowFuelMode` | uint8 | - | 0 easy, 1 hard |
| `m_raceStarts` | uint8 | - | 0 manual, 1 assisted |
| `m_tyreTemperature` | uint8 | - | 0 surface only, 1 surface and carcass |
| `m_pitLaneTyreSim` | uint8 | - | 0 on, 1 off |
| `m_carDamage` | uint8 | - | 0 off, 1 reduced, 2 standard, 3 simulation |
| `m_carDamageRate` | uint8 | - | 0 reduced, 1 standard, 2 simulation |
| `m_collisions` | uint8 | - | 0 off, 1 player-to-player off, 2 on |
| `m_collisionsOffForFirstLapOnly` | uint8 | - | 0 disabled, 1 enabled |
| `m_mpUnsafePitRelease` | uint8 | - | 0 on, 1 off |
| `m_mpOffForGriefing` | uint8 | - | 0 disabled, 1 enabled |
| `m_cornerCuttingStringency` | uint8 | - | 0 regular, 1 strict |
| `m_parcFermeRules` | uint8 | - | 0 off, 1 on |
| `m_pitStopExperience` | uint8 | - | 0 automatic, 1 broadcast, 2 immersive |
| `m_safetyCar` | uint8 | - | 0 off, 1 reduced, 2 standard, 3 increased |
| `m_safetyCarExperience` | uint8 | - | 0 broadcast, 1 immersive |
| `m_formationLap` | uint8 | - | 0 off, 1 on |
| `m_formationLapExperience` | uint8 | - | 0 broadcast, 1 immersive |
| `m_redFlags` | uint8 | - | 0 off, 1 reduced, 2 standard, 3 increased |
| `m_affectsLicenceLevelSolo` | uint8 | - | 0 off, 1 on |
| `m_affectsLicenceLevelMP` | uint8 | - | 0 off, 1 on |
| `m_numSessionsInWeekend` | uint8 | count | |
| `m_weekendStructure[12]` | uint8 | - | Session types, see appendix |
| `m_sector2LapDistanceStart` | float | metres | Point around the lap where sector 2 starts |
| `m_sector3LapDistanceStart` | float | metres | Point around the lap where sector 3 starts |
| `m_activeAeroTrackStatus` | uint8 | - | 0 full, 1 partial |
| `m_numActiveAeroZonesFull` | uint8 | count | |
| `m_activeAeroZonesFull[8]` | ActiveAeroZone | - | |
| `m_numActiveAeroZonesPartial` | uint8 | count | |
| `m_activeAeroZonesPartial[8]` | ActiveAeroZone | - | |
| `m_numDRSZones` | uint8 | count | |
| `m_drsZones[4]` | DRSZone | - | |
| `m_startReactionTime` | float | seconds | 0.0f with assisted starts |
| `m_antiLockBrakesAssist` | uint8 | - | 0 off, 1 on |
| `m_tractionControlAssist` | uint8 | - | 0 off, 1 medium, 2 full |
| `m_dynamicRacingLineHiVis` | uint8 | - | 0 off, 1 on |
| `m_dynamicRacingLineColourBlind` | uint8 | - | 0 off, 1 protanopia, 2 deuteranopia, 3 tritanopia |
| `m_recurringRewindPrompt` | uint8 | - | 0 off, 1 on |

---

## Lap Data (2)

### LapData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_lastLapTimeInMS` | uint32 | milliseconds | |
| `m_currentLapTimeInMS` | uint32 | milliseconds | |
| `m_sector1TimeMSPart` | uint16 | milliseconds | Combine with the minutes part |
| `m_sector1TimeMinutesPart` | uint8 | minutes | Whole minutes |
| `m_sector2TimeMSPart` | uint16 | milliseconds | Combine with the minutes part |
| `m_sector2TimeMinutesPart` | uint8 | minutes | Whole minutes |
| `m_deltaToCarInFrontMSPart` | uint16 | milliseconds | Combine with the minutes part |
| `m_deltaToCarInFrontMinutesPart` | uint8 | minutes | Whole minutes |
| `m_deltaToRaceLeaderMSPart` | uint16 | milliseconds | Combine with the minutes part |
| `m_deltaToRaceLeaderMinutesPart` | uint8 | minutes | Whole minutes |
| `m_lapDistance` | float | metres | Around the current lap, negative before the line |
| `m_totalDistance` | float | metres | This session, negative before the line |
| `m_safetyCarDelta` | float | seconds | |
| `m_carPosition` | uint8 | position | Current race position |
| `m_currentLapNum` | uint8 | lap number | |
| `m_pitStatus` | uint8 | - | 0 none, 1 pitting, 2 in pit area |
| `m_numPitStops` | uint8 | count | This race |
| `m_sector` | uint8 | - | 0 sector 1, 1 sector 2, 2 sector 3 |
| `m_currentLapInvalid` | uint8 | - | 0 valid, 1 invalid |
| `m_penalties` | uint8 | seconds | Accumulated time to add |
| `m_totalWarnings` | uint8 | count | |
| `m_cornerCuttingWarnings` | uint8 | count | |
| `m_numUnservedDriveThroughPens` | uint8 | count | |
| `m_numUnservedStopGoPens` | uint8 | count | |
| `m_gridPosition` | uint8 | position | Starting position, see note on field swap |
| `m_driverStatus` | uint8 | - | 0 in garage, 1 flying lap, 2 in lap, 3 out lap, 4 on track |
| `m_resultStatus` | uint8 | - | 0 invalid, 1 inactive, 2 active, 3 finished, 4 DNF, 5 disqualified, 6 not classified, 7 retired |
| `m_pitLaneTimerActive` | uint8 | - | 0 inactive, 1 active |
| `m_pitLaneTimeInLaneInMS` | uint16 | milliseconds | |
| `m_pitStopTimerInMS` | uint16 | milliseconds | |
| `m_pitStopShouldServePen` | uint8 | - | |
| `m_speedTrapFastestSpeed` | float | km/h | |
| `m_speedTrapFastestLap` | uint8 | lap number | 255 if not set |

### PacketLapData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_header` | PacketHeader | - | |
| `m_lapData[24]` | LapData | - | |
| `m_timeTrialPBCarIdx` | uint8 | - | 255 if invalid |
| `m_timeTrialRivalCarIdx` | uint8 | - | 255 if invalid |

---

## Event (3)

### PacketEventData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_header` | PacketHeader | - | |
| `m_eventStringCode[4]` | uint8 | - | Four character code, see below |
| `m_eventDetails` | EventDataDetails | - | Union, interpret by code |

### Event Codes

| Code | Event | Detail Struct |
|---|---|---|
| `SSTA` | Session started | none |
| `SEND` | Session ended | none |
| `FTLP` | Fastest lap | `vehicleIdx` uint8, `lapTime` float (seconds) |
| `RTMT` | Driver retired | `vehicleIdx` uint8, `reason` uint8 |
| `DRSE` | DRS enabled | none |
| `DRSD` | DRS disabled | `reason` uint8 |
| `TMPT` | Team mate in pits | `vehicleIdx` uint8 |
| `CHQF` | Chequered flag | none |
| `RCWN` | Race winner | `vehicleIdx` uint8 |
| `PENA` | Penalty issued | `penaltyType`, `infringementType`, `vehicleIdx`, `otherVehicleIdx`, `time` (seconds), `lapNum`, `placesGained` all uint8 |
| `SPTP` | Speed trap | `vehicleIdx` uint8, `speed` float (km/h), `isOverallFastestInSession` uint8, `isDriverFastestInSession` uint8, `fastestVehicleIdxInSession` uint8, `fastestSpeedInSession` float (km/h) |
| `STLG` | Start lights | `numLights` uint8 |
| `LGOT` | Lights out | none |
| `DTSV` | Drive through served | `vehicleIdx` uint8 |
| `SGSV` | Stop go served | `vehicleIdx` uint8, `stopTime` float (seconds) |
| `FLBK` | Flashback | `flashbackFrameIdentifier` uint32, `flashbackSessionTime` float (seconds) |
| `BUTN` | Button status | `buttonStatus` uint32, see button flags |
| `RDFL` | Red flag | none |
| `OVTK` | Overtake | `overtakingVehicleIdx` uint8, `beingOvertakenVehicleIdx` uint8 |
| `SCAR` | Safety car | `safetyCarType` uint8, `eventType` uint8 |
| `COLL` | Collision | `vehicle1Idx` uint8, `vehicle2Idx` uint8, `severity` uint8 |
| `PMEN` | Partial mode enabled | `reason` uint8 |
| `PMDI` | Partial mode disabled | none |
| `OVEN` | Overtake mode enabled | none |
| `OVDI` | Overtake mode disabled | none |

Retirement reasons: 0 invalid, 1 retired, 2 finished, 3 terminal damage, 4 inactive, 5 not enough laps, 6 black flagged, 7 red flagged, 8 mechanical failure, 9 session skipped, 10 session simulated.

DRS disabled and partial mode reasons: 0 wet track, 1 safety car deployed, 2 red flag, 3 min lap not reached.

Safety car type: 0 none, 1 full, 2 virtual, 3 formation lap. Event type: 0 deployed, 1 returning, 2 returned, 3 resume race.

Collision severity: 0 low, 1 medium, 2 high.

---

## Participants (4)

### LiveryColour

| Field | Type | Units | Description |
|---|---|---|---|
| `red` / `green` / `blue` | uint8 | 0-255 | |

### ParticipantData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_aiControlled` | uint8 | - | 1 AI, 0 human |
| `m_driverId` | uint16 | - | 65535 if network human |
| `m_networkId` | uint16 | - | |
| `m_teamId` | uint16 | - | See team IDs |
| `m_myTeam` | uint8 | - | 1 My Team |
| `m_raceNumber` | uint8 | - | |
| `m_nationality` | uint8 | - | See nationality IDs |
| `m_name[32]` | char | - | UTF-8, null terminated, truncated with U+2026 |
| `m_yourTelemetry` | uint8 | - | 0 restricted, 1 public |
| `m_showOnlineNames` | uint8 | - | 0 off, 1 on |
| `m_techLevel` | uint16 | - | F1 World tech level |
| `m_platform` | uint8 | - | 1 Steam, 3 PlayStation, 4 Xbox, 6 Origin, 255 unknown |
| `m_numColours` | uint8 | count | Valid entries below |
| `m_liveryColours[4]` | LiveryColour | - | |

### PacketParticipantsData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_header` | PacketHeader | - | |
| `m_numActiveCars` | uint8 | count | |
| `m_participants[24]` | ParticipantData | - | Indexed by vehicle index |

---

## Car Setups (5)

Other players' setups are blank in multiplayer regardless of the telemetry setting. Spectators see none.

### CarSetupData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_frontWing` | uint8 | - | Aero setting |
| `m_rearWing` | uint8 | - | Aero setting |
| `m_onThrottle` | uint8 | percentage | Differential on throttle |
| `m_offThrottle` | uint8 | percentage | Differential off throttle |
| `m_frontCamber` | float | degrees | |
| `m_rearCamber` | float | degrees | |
| `m_frontToe` | float | degrees | |
| `m_rearToe` | float | degrees | |
| `m_frontSuspension` | uint8 | - | |
| `m_rearSuspension` | uint8 | - | |
| `m_frontAntiRollBar` | uint8 | - | |
| `m_rearAntiRollBar` | uint8 | - | |
| `m_frontSuspensionHeight` | uint8 | - | Ride height |
| `m_rearSuspensionHeight` | uint8 | - | Ride height |
| `m_brakePressure` | uint8 | percentage | |
| `m_brakeBias` | uint8 | percentage | |
| `m_engineBraking` | uint8 | percentage | |
| `m_rearLeftTyrePressure` | float | PSI | |
| `m_rearRightTyrePressure` | float | PSI | |
| `m_frontLeftTyrePressure` | float | PSI | |
| `m_frontRightTyrePressure` | float | PSI | |
| `m_ballast` | uint8 | - | |
| `m_fuelLoad` | float | kg | |

### PacketCarSetupData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_header` | PacketHeader | - | |
| `m_carSetups[24]` | CarSetupData | - | |
| `m_nextFrontWingValue` | float | - | After next pit stop, player only |

---

## Car Telemetry (6)

### CarTelemetryData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_speed` | uint16 | km/h | |
| `m_throttle` | float | 0.0-1.0 | |
| `m_steer` | float | -1.0 to 1.0 | -1.0 full left, 1.0 full right |
| `m_brake` | float | 0.0-1.0 | |
| `m_clutch` | uint8 | percentage | 0 to 100 |
| `m_gear` | int8 | - | 1-8, N = 0, R = -1 |
| `m_engineRPM` | uint16 | rpm | |
| `m_drs` | uint8 | - | 0 off, 1 on |
| `m_revLightsPercent` | uint8 | percentage | |
| `m_revLightsBitValue` | uint16 | bitfield | Bit 0 leftmost LED, bit 14 rightmost |
| `m_brakesTemperature[4]` | uint16 | celsius | |
| `m_tyresSurfaceTemperature[4]` | uint8 | celsius | |
| `m_tyresInnerTemperature[4]` | uint8 | celsius | |
| `m_engineTemperature` | uint8 | celsius | |
| `m_tyresPressure[4]` | float | PSI | |
| `m_surfaceType[4]` | uint8 | - | See surface types |

### PacketCarTelemetryData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_header` | PacketHeader | - | |
| `m_carTelemetryData[24]` | CarTelemetryData | - | |
| `m_mfdPanelIndex` | uint8 | - | 255 closed. Race: 0 setup, 1 pits, 2 damage, 3 engine, 4 temperatures |
| `m_mfdPanelIndexSecondaryPlayer` | uint8 | - | |
| `m_suggestedGear` | int8 | - | 1-8, 0 if none |

---

## Car Status (7)

### CarStatusData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_tractionControl` | uint8 | - | 0 off, 1 medium, 2 full |
| `m_antiLockBrakes` | uint8 | - | 0 off, 1 on |
| `m_fuelMix` | uint8 | - | 0 lean, 1 standard, 2 rich, 3 max |
| `m_frontBrakeBias` | uint8 | percentage | |
| `m_pitLimiterStatus` | uint8 | - | 0 off, 1 on |
| `m_fuelInTank` | float | kg | Current fuel mass |
| `m_fuelCapacity` | float | kg | |
| `m_fuelRemainingLaps` | float | laps | As shown on the MFD |
| `m_maxRPM` | uint16 | rpm | Rev limiter |
| `m_idleRPM` | uint16 | rpm | |
| `m_maxGears` | uint8 | count | |
| `m_drsAllowed` | uint8 | - | 0 not allowed, 1 allowed |
| `m_drsActivationDistance` | uint16 | metres | 0 unavailable, else available in X metres |
| `m_actualTyreCompound` | uint8 | - | F1: 16 C5, 17 C4, 18 C3, 19 C2, 20 C1, 21 C0, 22 C6, 7 inter, 8 wet. Classic: 9 dry, 10 wet. F2: 11 super soft, 12 soft, 13 medium, 14 hard, 15 wet |
| `m_visualTyreCompound` | uint8 | - | 16 soft, 17 medium, 18 hard, 7 inter, 8 wet |
| `m_tyresAgeLaps` | uint8 | laps | |
| `m_vehicleFIAFlags` | int8 | - | -1 invalid, 0 none, 1 green, 2 blue, 3 yellow |
| `m_enginePowerICE` | float | watts | |
| `m_enginePowerMGUK` | float | watts | |
| `m_ersStoreEnergy` | float | joules | |
| `m_ersDeployMode` | uint8 | - | 0 none, 1 medium, 2 hotlap, 3 boost |
| `m_ersHarvestedThisLapMGUK` | float | joules | |
| `m_ersHarvestedThisLapMGUH` | float | joules | |
| `m_ersHarvestedLimitPerLap` | float | joules | Harvest limit for this lap, see naming note |
| `m_ersDeployedThisLap` | float | joules | |
| `m_networkPaused` | uint8 | - | |

### PacketCarStatusData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_header` | PacketHeader | - | |
| `m_carStatusData[24]` | CarStatusData | - | |

---

## Final Classification (8)

### FinalClassificationData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_position` | uint8 | position | Finishing position |
| `m_numLaps` | uint8 | laps | |
| `m_gridPosition` | uint8 | position | |
| `m_points` | uint8 | points | |
| `m_numPitStops` | uint8 | count | |
| `m_resultStatus` | uint8 | - | 0 invalid, 1 inactive, 2 active, 3 finished, 4 DNF, 5 disqualified, 6 not classified, 7 retired |
| `m_resultReason` | uint8 | - | 0 invalid, 1 retired, 2 finished, 3 terminal damage, 4 inactive, 5 not enough laps, 6 black flagged, 7 red flagged, 8 mechanical failure, 9 session skipped, 10 session simulated |
| `m_bestLapTimeInMS` | uint32 | milliseconds | Best lap of the session |
| `m_totalRaceTime` | double | seconds | Excluding penalties |
| `m_penaltiesTime` | uint8 | seconds | |
| `m_numPenalties` | uint8 | count | |
| `m_numTyreStints` | uint8 | count | |
| `m_tyreStintsActual[8]` | uint8 | - | Compound per stint |
| `m_tyreStintsVisual[8]` | uint8 | - | Compound per stint |
| `m_tyreStintsEndLaps[8]` | uint8 | lap number | |

### PacketFinalClassificationData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_header` | PacketHeader | - | |
| `m_numCars` | uint8 | count | |
| `m_classificationData[24]` | FinalClassificationData | - | |

---

## Lobby Info (9)

### LobbyInfoData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_aiControlled` | uint8 | - | 1 AI, 0 human |
| `m_teamId` | uint16 | - | 65535 if none selected |
| `m_nationality` | uint8 | - | See nationality IDs |
| `m_platform` | uint8 | - | 1 Steam, 3 PlayStation, 4 Xbox, 6 Origin, 255 unknown |
| `m_name[32]` | char | - | UTF-8, null terminated |
| `m_carNumber` | uint8 | - | |
| `m_yourTelemetry` | uint8 | - | 0 restricted, 1 public |
| `m_showOnlineNames` | uint8 | - | 0 off, 1 on |
| `m_techLevel` | uint16 | - | |
| `m_readyStatus` | uint8 | - | 0 not ready, 1 ready, 2 spectating |

### PacketLobbyInfoData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_header` | PacketHeader | - | |
| `m_numPlayers` | uint8 | count | |
| `m_lobbyPlayers[24]` | LobbyInfoData | - | |

---

## Car Damage (10)

### CarDamageData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_tyresWear[4]` | float | percentage | |
| `m_tyresDamage[4]` | uint8 | percentage | |
| `m_brakesDamage[4]` | uint8 | percentage | |
| `m_tyreBlisters[4]` | uint8 | percentage | |
| `m_frontLeftWingDamage` | uint8 | percentage | |
| `m_frontRightWingDamage` | uint8 | percentage | |
| `m_rearWingDamage` | uint8 | percentage | |
| `m_floorDamage` | uint8 | percentage | |
| `m_diffuserDamage` | uint8 | percentage | |
| `m_sidepodDamage` | uint8 | percentage | |
| `m_drsFault` | uint8 | - | 0 OK, 1 fault |
| `m_ersFault` | uint8 | - | 0 OK, 1 fault |
| `m_gearBoxDamage` | uint8 | percentage | |
| `m_engineDamage` | uint8 | percentage | |
| `m_engineMGUHWear` | uint8 | percentage | |
| `m_engineESWear` | uint8 | percentage | |
| `m_engineCEWear` | uint8 | percentage | |
| `m_engineICEWear` | uint8 | percentage | |
| `m_engineMGUKWear` | uint8 | percentage | |
| `m_engineTCWear` | uint8 | percentage | |
| `m_engineBlown` | uint8 | - | 0 OK, 1 fault |
| `m_engineSeized` | uint8 | - | 0 OK, 1 fault |

### PacketCarDamageData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_header` | PacketHeader | - | |
| `m_carDamageData[24]` | CarDamageData | - | |

---

## Session History (11)

One car per packet, cycling through the field. A final bulk update for every car is sent after the final classification packet.

### LapHistoryData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_lapTimeInMS` | uint32 | milliseconds | |
| `m_sector1TimeMSPart` | uint16 | milliseconds | Combine with the minutes part |
| `m_sector1TimeMinutesPart` | uint8 | minutes | |
| `m_sector2TimeMSPart` | uint16 | milliseconds | Combine with the minutes part |
| `m_sector2TimeMinutesPart` | uint8 | minutes | |
| `m_sector3TimeMSPart` | uint16 | milliseconds | Combine with the minutes part |
| `m_sector3TimeMinutesPart` | uint8 | minutes | |
| `m_lapValidBitFlags` | uint8 | bitfield | 0x01 lap, 0x02 sector 1, 0x04 sector 2, 0x08 sector 3 |

### TyreStintHistoryData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_endLap` | uint8 | lap number | 255 if current tyre |
| `m_tyreActualCompound` | uint8 | - | |
| `m_tyreVisualCompound` | uint8 | - | |

### PacketSessionHistoryData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_header` | PacketHeader | - | |
| `m_carIdx` | uint8 | - | Car this packet relates to |
| `m_numLaps` | uint8 | count | Including the current partial lap |
| `m_numTyreStints` | uint8 | count | |
| `m_bestLapTimeLapNum` | uint8 | lap number | Not a time |
| `m_bestSector1LapNum` | uint8 | lap number | Not a time |
| `m_bestSector2LapNum` | uint8 | lap number | Not a time |
| `m_bestSector3LapNum` | uint8 | lap number | Not a time |
| `m_lapHistoryData[100]` | LapHistoryData | - | |
| `m_tyreStintsHistoryData[8]` | TyreStintHistoryData | - | |

---

## Tyre Sets (12)

One car per packet, cycling through the field.

### TyreSetData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_actualTyreCompound` | uint8 | - | |
| `m_visualTyreCompound` | uint8 | - | |
| `m_wear` | uint8 | percentage | |
| `m_available` | uint8 | - | Currently available |
| `m_recommendedSession` | uint8 | - | See session types |
| `m_lifeSpan` | uint8 | laps | Laps left |
| `m_usableLife` | uint8 | laps | Max recommended |
| `m_lapDeltaTime` | int16 | milliseconds | Versus the fitted set |
| `m_fitted` | uint8 | - | |

### PacketTyreSetsData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_header` | PacketHeader | - | |
| `m_carIdx` | uint8 | - | |
| `m_tyreSetData[20]` | TyreSetData | - | 13 dry, 7 wet |
| `m_fittedIdx` | uint8 | - | Index of the fitted set |

---

## Motion Ex (13)

Player car only. All wheel arrays ordered RL, RR, FL, FR.

### PacketMotionExData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_header` | PacketHeader | - | |
| `m_suspensionPosition[4]` | float | - | |
| `m_suspensionVelocity[4]` | float | - | |
| `m_suspensionAcceleration[4]` | float | - | |
| `m_wheelSpeed[4]` | float | m/s | |
| `m_wheelSlipRatio[4]` | float | ratio | |
| `m_wheelSlipAngle[4]` | float | radians | |
| `m_wheelLatForce[4]` | float | newtons | |
| `m_wheelLongForce[4]` | float | newtons | |
| `m_heightOfCOGAboveGround` | float | metres | |
| `m_localVelocityX/Y/Z` | float | m/s | |
| `m_angularVelocityX/Y/Z` | float | radians/s | |
| `m_angularAccelerationX/Y/Z` | float | radians/s/s | |
| `m_frontWheelsAngle` | float | radians | |
| `m_wheelVertForce[4]` | float | newtons | |
| `m_frontAeroHeight` | float | metres | Plank edge above road |
| `m_rearAeroHeight` | float | metres | Plank edge above road |
| `m_frontRollAngle` | float | radians | |
| `m_rearRollAngle` | float | radians | |
| `m_chassisYaw` | float | radians | Relative to direction of motion |
| `m_chassisPitch` | float | radians | Relative to direction of motion |
| `m_wheelCamber[4]` | float | radians | |
| `m_wheelCamberGain[4]` | float | radians | Active versus dynamic camber |

---

## Time Trial (14)

Not sent outside time trial.

### TimeTrialDataSet

| Field | Type | Units | Description |
|---|---|---|---|
| `m_carIdx` | uint8 | - | |
| `m_teamId` | uint16 | - | See team IDs |
| `m_lapTimeInMS` | uint32 | milliseconds | |
| `m_sector1TimeInMS` | uint32 | milliseconds | No minutes part |
| `m_sector2TimeInMS` | uint32 | milliseconds | No minutes part |
| `m_sector3TimeInMS` | uint32 | milliseconds | No minutes part |
| `m_tractionControl` | uint8 | - | 0 off, 1 on |
| `m_gearboxAssist` | uint8 | - | 0 off, 1 on |
| `m_antiLockBrakes` | uint8 | - | 0 off, 1 on |
| `m_equalCarPerformance` | uint8 | - | 0 realistic, 1 equal |
| `m_customSetup` | uint8 | - | 0 no, 1 yes |
| `m_valid` | uint8 | - | 0 invalid, 1 valid |

### PacketTimeTrialData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_header` | PacketHeader | - | |
| `m_playerSessionBestDataSet` | TimeTrialDataSet | - | |
| `m_personalBestDataSet` | TimeTrialDataSet | - | |
| `m_rivalDataSet` | TimeTrialDataSet | - | |

---

## Lap Positions (15)

Position of each car at the start of each lap, for building a position chart. Max 50 laps per packet; past that a second packet arrives with a different `m_lapStart` and the two are merged.

### PacketLapPositionsData

| Field | Type | Units | Description |
|---|---|---|---|
| `m_header` | PacketHeader | - | |
| `m_numLaps` | uint8 | count | Laps in this packet |
| `m_lapStart` | uint8 | lap number | Lap this data starts at, 0 indexed |
| `m_positionForVehicleIdx[50][24]` | uint8 | position | Per lap per car, 0 if no record |

---

## Car Telemetry 2 (16)

2026 regulation systems. Added because the original car telemetry packet was getting too large.

### CarTelemetry2Data

| Field | Type | Units | Description |
|---|---|---|---|
| `m_activeAeroMode` | uint8 | - | 0 corner mode, 1 straight mode |
| `m_activeAeroAvailable` | uint8 | - | 0 no, 1 yes |
| `m_activeAeroActivationDistance` | uint16 | metres | 0 unavailable, else available in X metres |
| `m_overtakeAvailable` | uint8 | - | 0 no, 1 yes |
| `m_overtakeActive` | uint8 | - | 0 no, 1 yes |
| `m_overtakeActivationDistance` | uint16 | metres | 0 unavailable, else available in X metres |
| `m_2026Regulations` | uint8 | - | 0 pre-2026, 1 2026 regulations |
| `m_drivingWrongWay` | uint8 | - | |

### PacketCarTelemetry2Data

| Field | Type | Units | Description |
|---|---|---|---|
| `m_header` | PacketHeader | - | |
| `m_carTelemetry2Data[24]` | CarTelemetry2Data | - | |

---

## Changes from F1 25

| Area | Change |
|---|---|
| All packets | `cs_maxNumCarsInUDPData` 22 to 24, so most packet sizes changed |
| Header | `m_packetFormat` now 2026 |
| New packet | Car Telemetry 2 (ID 16): active aero, overtake mode, wrong way, 2026 regulation flag |
| Motion | G-forces `float` to `int16`, divide by 1000.0f |
| Car Telemetry | `m_engineTemperature` `uint16` to `uint8` |
| Participants | `m_driverId`, `m_networkId`, `m_teamId` `uint8` to `uint16`; network human sentinel 255 to 65535 |
| Lobby Info | `m_teamId` `uint8` to `uint16`; no-team sentinel 255 to 65535 |
| Time Trial | `m_teamId` `uint8` to `uint16` |
| Session | Active aero zones, DRS zones, `m_activeAeroTrackStatus`, `m_startReactionTime`, ABS, TC, hi-vis racing line, colourblind and rewind prompt options added |
| Session | New `m_formula` value 13 for F1 26 |
| Car Status | `m_ersHarvestedLimitPerLap` added; ERS deploy mode 3 renamed overtake to boost |
| Event | `Collision` gains `severity`; new codes `PMEN`, `PMDI`, `OVEN`, `OVDI` |
| Appendices | Madrid (42), Audi and Cadillac teams, new drivers |

---

## Implementation Notes

### Packets and Values

**Array counts.** Arrays are fixed size regardless of content. Use the paired count field (`m_numLaps`, `m_numMarshalZones`, `m_numActiveCars`, `m_numTyreStints` and so on) rather than reading the whole array.

**255 as a null.** EA use 255 for not-set in several places: `m_speedTrapFastestLap`, `m_endLap`, `m_secondaryPlayerCarIndex`, `m_mfdPanelIndex`, `m_timeTrialPBCarIdx`, `m_timeTrialRivalCarIdx`. Widened ID fields use 65535 instead.

**Fixed units.** Values always arrive in the units in the field tables, whatever units the player chose in the game. The session packet reports the lead player's choices (`m_speedUnitsLeadPlayer`, `m_temperatureUnitsLeadPlayer`), which can seed display preferences. Convert at display time only.

**Non-finite floats.** Nothing guarantees a float field is finite. System.Text.Json throws on NaN and infinity by default, so one bad value fails the whole SignalR message it is in. Check floats before they reach serialisation.

**Cycling packets.** Session history and tyre sets send one car per packet at 20/sec, so each car updates roughly once a second in a full field. Hold the latest per car rather than expecting a full-field frame. Comparing cars, such as finding the session's best sectors, means comparing values of slightly different ages.

**Flashbacks.** `m_frameIdentifier` rewinds on a flashback, `m_overallFrameIdentifier` does not. A divergence between them signals one. The `FLBK` event gives the target frame and session time.

**Backwards compatibility.** The game supports formats `2025` and `2024` via the UDP options menu.

**UDP Action buttons.** The `BUTN` event reports the controller's buttons, including twelve UDP Action buttons (see [button flags](#button-flags)) that the player can assign to controls in the game, such as wheel buttons.

### Cars and Participants

**Corner order.** Every per-wheel array runs rear left, rear right, front left, front right, including temperatures, pressures, wear and damage. Map indices to physical corners explicitly and test the mapping: a wrong mapping still looks plausible on screen.

**Detecting active cars.** Check `m_numActiveCars` in participants, and `m_resultStatus` per car in lap data. Anything other than invalid or inactive has valid data.

**Participant timing.** Participants arrives every five seconds, so at session start, or when joining a session already under way, a car can have telemetry before it has a name. Show a placeholder such as "CAR 3" rather than a blank row.

**Team and driver IDs.** Both are wide and sparse: team IDs run from 0 to 499 with large gaps (see [Teams](#teams)). Treat colour, name and abbreviation maps as lookups with a fallback, never as complete tables.

**Restricted telemetry.** When a player's setting is restricted, the fields below read zero for that car. You always see your own car. `m_yourTelemetry` in participants flags restricted cars up front, so treat their zeroed fields as unavailable rather than as an empty tank or an undamaged tyre.

| Packet | Zeroed Fields |
|---|---|
| Car Status | `m_fuelInTank`, `m_fuelCapacity`, `m_fuelMix`, `m_fuelRemainingLaps`, `m_frontBrakeBias`, `m_ersDeployMode`, `m_ersStoreEnergy`, `m_ersDeployedThisLap`, `m_ersHarvestedThisLapMGUK`, `m_ersHarvestedThisLapMGUH`, `m_enginePowerICE`, `m_enginePowerMGUK` |
| Car Damage | All wing, floor, diffuser, sidepod, engine and gearbox damage, `m_tyresWear`, `m_tyresDamage`, `m_brakesDamage`, `m_drsFault`, all engine wear fields |
| Tyre Sets | All data for the player car |

### Laps and Sectors

**Field swap warning.** Community reports suggest `m_gridPosition` and `m_driverStatus` in `LapData` may be swapped in the actual game output versus the spec. Verify empirically before trusting either.

**Split times.** Sector times and both deltas in `LapData`, and all three sector times in `LapHistoryData`, are split into a `uint16` milliseconds part and a `uint8` whole minutes part. Combine as `minutes * 60000 + ms`.

**Negative deltas.** The game wraps a small negative delta in the milliseconds part rather than sending a negative number, so a milliseconds part of 60000 or more is really a negative delta: subtract 65536 from it, so 65486 means -50 ms, and ignore the minutes part. Real deltas keep the milliseconds part under 60000, so it can't simply be read as a signed `int16`. This applies to the gaps to the car ahead and to the leader.

**Best lap times.** Not in `LapData` at all. Session history gives best lap and best sector *lap numbers*, with the times in `m_lapHistoryData`, so every best time is a lookup in that car's history rather than a value to read. Final classification gives `m_bestLapTimeInMS`, once, at race end.

**Sector 3.** Lap data carries sectors 1 and 2 only, so a completed lap's sector 3 comes from session history. Deriving it as the last lap time minus lap data's sectors 1 and 2 is unsafe: those appear to belong to the lap in progress and reset when it starts, which would mix two laps. Not yet confirmed against game output.

**Lap validity.** `m_lapValidBitFlags` in session history packs the lap's validity and each sector's into one byte. Unpack it once, at parsing, so nothing downstream deals in bits.

**Negative distances.** `m_lapDistance` and `m_totalDistance` are negative before the car first crosses the start line.

### Energy

**ERS field naming.** EA's structures text file names the new car status field `m_ersHarvestLimitPerLap`; both PDF specifications name it `m_ersHarvestedLimitPerLap`. This document follows the PDFs.

**ERS limits.** Of the energy limits, only the harvest limit is in the packet, and it can change from frame to frame: under the 2026 regulations it runs roughly 5 MJ to 9 MJ depending on the circuit, drops in qualifying and rises by 0.5 MJ while overtake mode is active. Never hard-code it, and expect it to move mid-lap. The energy store's capacity is not in the packet; the regulations give 4 MJ. The regulations also drop the MGU-H, so `m_ersHarvestedThisLapMGUH` should read zero. All of these figures come from the real regulations and the game may simplify them, so check them against real packets.

### Sessions

**Session types.** The eighteen [session types](#session-types) fall into three behaviours: race-like, ordered by position with gaps (15 to 17); qualifying-like, ordered by lap time (1 to 14, practice included); and time trial, against your own and a rival's benchmark (18). Group by behaviour rather than handling each type. The Elimination ruleset has not been checked against these groups.

**Game mode 78** has been observed in Driver Career 2026 sessions but is not documented by EA.

### Track

**Track outline.** The spec has no track outline, but one can be traced from motion data, which holds every car's world position. A recorded race gives clean laps from the AI cars, in the game's own coordinates. Pair each point with its lap distance by joining motion and lap data on `m_overallFrameIdentifier`, and the sector boundaries (`m_sector2LapDistanceStart`, `m_sector3LapDistanceStart`) find their place on the outline. Motion is only sent while the player is in control, so record while driving. Confirm which world axes form the ground plane before drawing.

**Corners.** Corner positions, numbers and names are not in the spec. Marshal zones are only a rough proxy: they mark where marshals stand, and they are not numbered. BoxBox keeps corners in its own track data instead, as described under Track data in the [architecture](../architecture.md).

---

## Appendices

### Session Types

| ID | Type | ID | Type |
|---|---|---|---|
| 0 | Unknown | 10 | Sprint Shootout 1 |
| 1 | Practice 1 | 11 | Sprint Shootout 2 |
| 2 | Practice 2 | 12 | Sprint Shootout 3 |
| 3 | Practice 3 | 13 | Short Sprint Shootout |
| 4 | Short Practice | 14 | One-Shot Sprint Shootout |
| 5 | Qualifying 1 | 15 | Race |
| 6 | Qualifying 2 | 16 | Race 2 |
| 7 | Qualifying 3 | 17 | Race 3 |
| 8 | Short Qualifying | 18 | Time Trial |
| 9 | One-Shot Qualifying | | |

### Rulesets

| ID | Ruleset |
|---|---|
| 0 | Practice and Qualifying |
| 1 | Race |
| 2 | Time Trial |
| 12 | Elimination |

### Game Modes

| ID | Mode | ID | Mode |
|---|---|---|---|
| 4 | Grand Prix '23 | 29 | Career '25 Online |
| 5 | Time Trial | 30 | Challenge Career '25 |
| 6 | Splitscreen | 75 | Story Mode (APXGP) |
| 7 | Online Custom | 78 | Observed in Driver Career 2026, unconfirmed |
| 15 | Online Weekly Event | 127 | Benchmark |
| 17 | Story Mode (Braking Point) | | |
| 27 | My Team Career '25 | | |
| 28 | Driver Career '25 | | |

### Surface Types

| ID | Surface | ID | Surface |
|---|---|---|---|
| 0 | Tarmac | 6 | Sand |
| 1 | Rumble strip | 7 | Grass |
| 2 | Concrete | 8 | Water |
| 3 | Rock | 9 | Cobblestone |
| 4 | Gravel | 10 | Metal |
| 5 | Mud | 11 | Ridged |

### Tracks

| ID | Track | ID | Track |
|---|---|---|---|
| 0 | Melbourne | 19 | Mexico |
| 2 | Shanghai | 20 | Baku |
| 3 | Sakhir | 26 | Zandvoort |
| 4 | Catalunya | 27 | Imola |
| 5 | Monaco | 29 | Jeddah |
| 6 | Montreal | 30 | Miami |
| 7 | Silverstone | 31 | Las Vegas |
| 9 | Hungaroring | 32 | Losail |
| 10 | Spa | 39 | Silverstone (Reverse) |
| 11 | Monza | 40 | Austria (Reverse) |
| 12 | Singapore | 41 | Zandvoort (Reverse) |
| 13 | Suzuka | 42 | Madrid (new) |
| 14 | Abu Dhabi | | |
| 15 | Texas | | |
| 16 | Brazil | | |
| 17 | Austria | | |

### Teams

Current F1 teams: 0 Mercedes, 1 Ferrari, 2 Red Bull Racing, 3 Williams, 4 Aston Martin, 5 Alpine, 6 RB, 7 Haas, 8 McLaren, 9 Sauber. Also 41 F1 Generic, 104 F1 Custom Team, 129 Konnersport, 142 APXGP '24, 154 APXGP '25, 155 Konnersport '24.

2024 F1 grid: 185 Mercedes, 186 Ferrari, 187 Red Bull Racing, 188 Williams, 189 Aston Martin, 190 Alpine, 191 RB, 192 Haas, 193 McLaren, 194 Sauber.

2026 F1 grid: 476 Mercedes, 477 Ferrari, 478 Red Bull Racing, 479 Williams, 480 Aston Martin, 481 Alpine, 482 RB, 483 Haas, 484 McLaren, 485 Audi, 486 Cadillac.

F2 2024: 158 Art GP, 159 Campos, 160 Rodin Motorsport, 161 AIX Racing, 162 DAMS, 163 Hitech, 164 MP Motorsport, 165 Prema, 166 Trident, 167 Van Amersfoort Racing, 168 Invicta.

F2 2025: 465 Art GP, 466 Campos, 467 Rodin Motorsport, 468 AIX Racing, 469 DAMS, 470 Hitech, 471 MP Motorsport, 472 Prema, 473 Trident, 474 Van Amersfoort Racing, 475 Invicta.

F2 2026: 489 Art GP, 490 Campos, 491 Rodin Motorsport, 492 AIX Racing, 493 DAMS, 494 Hitech, 495 MP Motorsport, 496 Prema, 497 Trident, 498 Van Amersfoort Racing, 499 Invicta.

### Drivers

| ID | Driver | ID | Driver | ID | Driver |
|---|---|---|---|---|---|
| 0 | Carlos Sainz | 94 | Yuki Tsunoda | 175 | Tim Tramnitz |
| 2 | Daniel Ricciardo | 102 | Aidan Jackson | 185 | Luca Cortez |
| 3 | Fernando Alonso | 109 | Jenson Button | 186 | Luke Browning |
| 4 | Felipe Massa | 110 | David Coulthard | 187 | Cian Shields |
| 7 | Lewis Hamilton | 112 | Oscar Piastri | 188 | Arvid Lindblad |
| 9 | Max Verstappen | 113 | Liam Lawson | 189 | Dino Beganovic |
| 10 | Nico Hülkenberg | 116 | Richard Verschoor | 190 | Leonardo Fornaroli |
| 11 | Kevin Magnussen | 123 | Enzo Fittipaldi | 191 | Oliver Goethe |
| 14 | Sergio Pérez | 125 | Mark Webber | 192 | Gabriele Minì |
| 15 | Valtteri Bottas | 126 | Jacques Villeneuve | 193 | Sebastián Montoya |
| 17 | Esteban Ocon | 127 | Callie Mayer | 194 | Alexander Dunne |
| 19 | Lance Stroll | 132 | Logan Sargeant | 195 | Max Esterson |
| 20 | Arron Barnes | 136 | Jack Doohan | 196 | Sami Meguetounif |
| 21 | Martin Giles | 137 | Amaury Cordeel | 197 | John Bennett |
| 22 | Alex Murray | 138 | Dennis Hauger | 198 | Emerson Fittipaldi |
| 23 | Lucas Roth | 145 | Zane Maloney | 199 | Tasanopol Inthraphuvasak |
| 24 | Igor Correia | 146 | Victor Martins | 200 | Noel León |
| 25 | Sophie Levasseur | 147 | Oliver Bearman | 201 | Roman Bilinski |
| 26 | Jonas Schiffer | 148 | Jak Crawford | 202 | Colton Herta |
| 27 | Alain Forest | 149 | Isack Hadjar | 203 | Rafael Câmara |
| 28 | Jay Letourneau | 152 | Roman Stanek | 204 | Mari Boya |
| 29 | Esto Saari | 153 | Kush Maini | 205 | Martinius Stenshorne |
| 30 | Yasar Atiyeh | 156 | Brendon Leigh | 206 | Laurens van Hoepen |
| 31 | Callisto Calabresi | 157 | David Tonizza | 207 | Nico Varrone |
| 32 | Naota Izumi | 158 | Jarno Opmeer | | |
| 33 | Howard Clarke | 159 | Lucas Blakeley | | |
| 34 | Lars Kaufmann | 160 | Paul Aron | | |
| 35 | Marie Laursen | 161 | Gabriel Bortoleto | | |
| 36 | Flavio Nieves | 162 | Franco Colapinto | | |
| 38 | Klimek Michalski | 163 | Taylor Barnard | | |
| 39 | Santiago Moreno | 164 | Joshua Dürksen | | |
| 40 | Benjamin Coppens | 165 | Andrea-Kimi Antonelli | | |
| 41 | Noah Visser | 166 | Ritomo Miyata | | |
| 50 | George Russell | 167 | Rafael Villagómez | | |
| 54 | Lando Norris | 168 | Zak O'Sullivan | | |
| 58 | Charles Leclerc | 169 | Pepe Marti | | |
| 59 | Pierre Gasly | 170 | Sonny Hayes | | |
| 62 | Alexander Albon | 171 | Joshua Pearce | | |
| 70 | Rashid Nair | 172 | Callum Voisin | | |
| 71 | Jack Tremblay | 173 | Matias Zagazeta | | |
| 77 | Ayrton Senna | 174 | Nikola Tsolov | | |
| 80 | Guanyu Zhou | | | | |
| 83 | Juan Manuel Correa | | | | |
| 90 | Michael Schumacher | | | | |

### Nationalities

| ID | Nationality | ID | Nationality | ID | Nationality |
|---|---|---|---|---|---|
| 1 | American | 31 | Greek | 61 | Paraguayan |
| 2 | Argentinean | 32 | Guatemalan | 62 | Peruvian |
| 3 | Australian | 33 | Honduran | 63 | Polish |
| 4 | Austrian | 34 | Hong Konger | 64 | Portuguese |
| 5 | Azerbaijani | 35 | Hungarian | 65 | Qatari |
| 6 | Bahraini | 36 | Icelander | 66 | Romanian |
| 7 | Belgian | 37 | Indian | 68 | Salvadoran |
| 8 | Bolivian | 38 | Indonesian | 69 | Saudi |
| 9 | Brazilian | 39 | Irish | 70 | Scottish |
| 10 | British | 40 | Israeli | 71 | Serbian |
| 11 | Bulgarian | 41 | Italian | 72 | Singaporean |
| 12 | Cameroonian | 42 | Jamaican | 73 | Slovakian |
| 13 | Canadian | 43 | Japanese | 74 | Slovenian |
| 14 | Chilean | 44 | Jordanian | 75 | South Korean |
| 15 | Chinese | 45 | Kuwaiti | 76 | South African |
| 16 | Colombian | 46 | Latvian | 77 | Spanish |
| 17 | Costa Rican | 47 | Lebanese | 78 | Swedish |
| 18 | Croatian | 48 | Lithuanian | 79 | Swiss |
| 19 | Cypriot | 49 | Luxembourger | 80 | Thai |
| 20 | Czech | 50 | Malaysian | 81 | Turkish |
| 21 | Danish | 51 | Maltese | 82 | Uruguayan |
| 22 | Dutch | 52 | Mexican | 83 | Ukrainian |
| 23 | Ecuadorian | 53 | Monegasque | 84 | Venezuelan |
| 24 | English | 54 | New Zealander | 85 | Barbadian |
| 25 | Emirian | 55 | Nicaraguan | 86 | Welsh |
| 26 | Estonian | 56 | Northern Irish | 87 | Vietnamese |
| 27 | Finnish | 57 | Norwegian | 88 | Algerian |
| 28 | French | 58 | Omani | 89 | Bosnian |
| 29 | German | 59 | Pakistani | 90 | Filipino |
| 30 | Ghanaian | 60 | Panamanian | | |

### Penalty Types

| ID | Penalty | ID | Penalty |
|---|---|---|---|
| 0 | Drive through | 9 | Tyre regulations |
| 1 | Stop Go | 10 | This lap invalidated |
| 2 | Grid penalty | 11 | This and next lap invalidated |
| 3 | Penalty reminder | 12 | This lap invalidated without reason |
| 4 | Time penalty | 13 | This and next lap invalidated without reason |
| 5 | Warning | 14 | This and previous lap invalidated |
| 6 | Disqualified | 15 | This and previous lap invalidated without reason |
| 7 | Removed from formation lap | 16 | Retired |
| 8 | Parked too long timer | 17 | Black flag timer |

### Infringement Types

| ID | Infringement | ID | Infringement |
|---|---|---|---|
| 0 | Blocking by slow driving | 28 | Corner cutting ran wide gained time significant |
| 1 | Blocking by wrong way driving | 29 | Corner cutting ran wide gained time extreme |
| 2 | Reversing off the start line | 30 | Lap invalidated wall riding |
| 3 | Big collision | 31 | Lap invalidated flashback used |
| 4 | Small collision | 32 | Lap invalidated reset to track |
| 5 | Collision failed to hand back position single | 33 | Blocking the pitlane |
| 6 | Collision failed to hand back position multiple | 34 | Jump start |
| 7 | Corner cutting gained time | 35 | Safety car to car collision |
| 8 | Corner cutting overtake single | 36 | Safety car illegal overtake |
| 9 | Corner cutting overtake multiple | 37 | Safety car exceeding allowed pace |
| 10 | Crossed pit exit lane | 38 | Virtual safety car exceeding allowed pace |
| 11 | Ignoring blue flags | 39 | Formation lap below allowed speed |
| 12 | Ignoring yellow flags | 40 | Formation lap parking |
| 13 | Ignoring drive through | 41 | Retired mechanical failure |
| 14 | Too many drive throughs | 42 | Retired terminally damaged |
| 15 | Drive through reminder serve within n laps | 43 | Safety car falling too far back |
| 16 | Drive through reminder serve this lap | 44 | Black flag timer |
| 17 | Pit lane speeding | 45 | Unserved stop go penalty |
| 18 | Parked for too long | 46 | Unserved drive through penalty |
| 19 | Ignoring tyre regulations | 47 | Engine component change |
| 20 | Too many penalties | 48 | Gearbox change |
| 21 | Multiple warnings | 49 | Parc Fermé change |
| 22 | Approaching disqualification | 50 | League grid penalty |
| 23 | Tyre regulations select single | 51 | Retry penalty |
| 24 | Tyre regulations select multiple | 52 | Illegal time gain |
| 25 | Lap invalidated corner cutting | 53 | Mandatory pitstop |
| 26 | Lap invalidated running wide | 54 | Attribute assigned |
| 27 | Corner cutting ran wide gained time minor | | |

### Button Flags

Logical AND with `buttonStatus` from the `BUTN` event.

| Flag | Button | Flag | Button |
|---|---|---|---|
| `0x00000001` | Cross / A | `0x00008000` | Right Stick Left |
| `0x00000002` | Triangle / Y | `0x00010000` | Right Stick Right |
| `0x00000004` | Circle / B | `0x00020000` | Right Stick Up |
| `0x00000008` | Square / X | `0x00040000` | Right Stick Down |
| `0x00000010` | D-pad Left | `0x00080000` | Special |
| `0x00000020` | D-pad Right | `0x00100000` | UDP Action 1 |
| `0x00000040` | D-pad Up | `0x00200000` | UDP Action 2 |
| `0x00000080` | D-pad Down | `0x00400000` | UDP Action 3 |
| `0x00000100` | Options / Menu | `0x00800000` | UDP Action 4 |
| `0x00000200` | L1 / LB | `0x01000000` | UDP Action 5 |
| `0x00000400` | R1 / RB | `0x02000000` | UDP Action 6 |
| `0x00000800` | L2 / LT | `0x04000000` | UDP Action 7 |
| `0x00001000` | R2 / RT | `0x08000000` | UDP Action 8 |
| `0x00002000` | Left Stick Click | `0x10000000` | UDP Action 9 |
| `0x00004000` | Right Stick Click | `0x20000000` | UDP Action 10 |
| | | `0x40000000` | UDP Action 11 |
| | | `0x80000000` | UDP Action 12 |
