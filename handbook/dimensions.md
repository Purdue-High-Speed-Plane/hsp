# Plane 3 key dimensions

Source: "MASTER - Wings" doc (posted 2026-11-27), which supersedes the PDR slides. **Verify against the
master doc before using; this page can go stale. Update by pull request.** Units mm unless noted.

## Main wing
Root chord 236, tip chord 142, span 664, LE offset 93, area 0.25 m^2, LE x 240.
Aileron cf/c 0.2, spanwise 396.9 to 595.3.

## Horizontal tail (each half 236 span)
Root chord 137, tip 96, tip LE offset 41, area 0.054 m^2, LE x 890. Elevator cf/c 0.3, 23.2 to 220.7.
HT root offset = Fuselage_W_Tail / 2 (50).

## Vertical tail
Root chord 165, tip 82, fin height 175, tip LE offset 83, area 0.022 m^2, LE x 870.
Rudder cf/c 0.3, 17.3 to 164.7.

## Servos (safety factor 1.4)
Aileron: 2x 12 g metal, 2.04 kg*cm. Elevator: 2x 12 g micro plastic, 1.65 kg*cm (one per half, differential).
Rudder: 1x 12 g metal, 1.87 kg*cm.

## Skins and gaps
Skin 0.3 mm, hinge gap 0.5 mm. HT/VT skins hollow; elevator and rudder solid.

## Launch (MATLAB model, 2026-12-05)
Target 70 mph ground-relative, post-release path 15 deg, plane 5 kg, cart 1 kg, rail about 3 m,
two parallel 28 mm UAV bungee cords. Design wind 10 mph (5-20). Stall speed about 55 mph.
