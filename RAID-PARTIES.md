# Party membership and raid layout

The earlier meter columns were chunks of the damage ranking, not raid subgroups.
From 0.2.17, validated separate party rosters can provide the column membership.
The compact-width improvement remains, but does not establish membership.

## Evidence and limits

The existing 02 97 reader now retains the documented party key, capacity,
instance id and each member's one-based slot. The field positions are consistent
with the already credited A2Tools-DPS-Meter stream_processor.rs at commit
a9c18e035f7258f91d9f63e86b76ba532f203387. A slot in a flat force roster does not
prove a subgroup: no slot/5 formula is used.

Grouping requires a confirmed own-party key and a complete, validated separate
party roster of at most five slots. Other party records must belong to the same
instance. Conflicting records, ambiguous serverless names, malformed slots and
incomplete lists do not manufacture a party assignment. A flat 10/12-member list
does not identify the subgroups and remains an explicit ranking fallback.
This evidence is display-only and does not authorize additional DPS participants.

Party numbering is local to Aurum: the own party is displayed first. The number
does not claim to be a decoded subgroup index. DPS/HPS sorts players within their
party; it never chooses their party. Unassigned players are explicitly labelled.

## History and diagnostics

Fight-record version 2 saves instance id, confirmed own-party key and relevant
rosters with the encounter. Finished fights do not consult the current party.
Version 1 history still loads, but has no recoverable subgroup membership; its
columns are labelled Ranking. No old results are rewritten or inferred from DPS.

The local `raid-rosters.jsonl` captures only validated roster records, including
those nested in bundles, with a bounded raw prefix for protocol verification.
It uses a background writer, a bounded queue and two rotating files of about 1 MiB
each. It lives in DesktopCompanionData and is not included in releases or uploaded.
`session-status.json` reports observed rosters, saved rosters and confirmed parties.

The interpretation of the current client's raid packets still requires a live
two-party comparison. Separate party rosters may be sufficient; a unified roster
without verified subgroup evidence cannot be displayed as confirmed Party 1/2.
