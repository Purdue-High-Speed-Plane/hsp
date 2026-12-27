# 0001: Two elevator servos (one per half)

- Date: 2026-11-29
- Decided by: Johnathan
- Affects: 015146 P3_WNG_HT_Elevator
- Status: accepted

## Context
The elevator could be driven by one servo with a shared torque rod or by one servo per half.

## Decision and reason
Two servos, one per elevator half, so the halves can deflect differentially for roll control. No
shared torque rod or bellcrank.

## Consequences
Two 1.65 kg*cm 12 g micro servos (SF 1.4); wiring to each HT half; matching servo bays in each half.
