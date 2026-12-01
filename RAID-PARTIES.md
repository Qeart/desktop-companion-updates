# Party membership and raid layout

Columns are based on saved roster identities and positions, independently of
DPS/HPS sorting. The meter's combat-eligibility rules remain unchanged.

## Supported roster variants

The existing 02 97 reader retains the group key, capacity, instance id and each
member's one-based slot. Field positions follow the already credited
A2Tools-DPS-Meter stream_processor.rs at commit
a9c18e035f7258f91d9f63e86b76ba532f203387.

From 0.2.20, a complete ten-position roster belonging to the confirmed own group
and current dungeon is partitioned by its original positions: 1–5 in Party 1,
6–10 in Party 2. Vacancies are retained as gaps, not removed before partitioning.
The second partition retains its number even when the first has no combat rows.
This handles the single-list variant that the former five-person-only validator
rejected. The correspondence of these ranges to the game's displayed subgroups
must still be checked in a raid; positions themselves are received facts.

Separate party rosters of at most five positions remain supported. Other party
keys must belong to the same instance and not overlap the own party. For this
variant numbering is local, with the own party first. Unsupported capacities,
incomplete lists, malformed/duplicate slots and ambiguous identities retain the
explicit Ranking/unassigned fallback. Serverless names match only if unique.

OwnPartyKey is confirmed by GroupMembership independently of combat results.
The owner does not have to deal damage or healing to enable the layout. With no
owner combat row, ten-position partitioning still works, without claiming which
partition is the owner's. Sorting only changes the order inside each partition.
The UI uses membership even with fewer than six active players across parties.

## History and diagnostics

Fight-record version 2 saves instance id, confirmed own-group key and relevant
rosters with the encounter. It can therefore use the supported position rules
when opened again, without rewriting the saved results. Finished fights never
consult the current group. Version 1 history still loads, but has no recoverable
membership evidence; its columns remain Ranking.

The local raid-rosters.jsonl captures validated roster records, including nested
bundles, with a bounded raw prefix for protocol verification. Its background
writer uses a bounded queue and two rotating files of about 1 MiB each. It lives
in DesktopCompanionData and is not included in releases or uploaded.
session-status.json reports observed rosters, saved rosters and layout parties.

Tests cover both roster variants, vacancies at the boundary, absent owner
results, fewer active participants, swapped slots, changed DPS order, duplicate
names across servers, history serialization and invalid/foreign records. A
synthetic wire-to-history scenario exercises the existing decoder without real
player data or captured packets in the repository.
