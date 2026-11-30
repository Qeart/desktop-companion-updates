# Dungeon energy ownership

The Odyle reader accepts entry 60000001 from the full 0B61 list and 0C61 updates.
Unknown data is represented by a dash, and zero is a valid confirmed value.
There is no recharge prediction or persistent energy cache.

## Display and capacity

The meter footer uses the game's Odyle icon and displays
`basic(+charged)/basic capacity`. Basic and capacity are white; charged energy
is cyan. An unknown balance remains a dash; confirmed zero is displayed as zero.
The capacity is not the sum of both balances and is not decoded by the current
resource reader. The footer's right-click menu sets a manual account preference
(560, 840, or unknown), saved as `DungeonEnergyBasicCap` in settings.json.
The default is unknown, shown as `/—` alongside a known balance. Membership is
not inferred from the charged balance. This display change leaves the resource
reader and ownership rules below unchanged.

## Correct source

`MainWindow` sends raw decoded server events directly to `DungeonEnergyTracker`.
The combat `LocalPlayerResolver` continues to serve DPS and other features, but
its inferred, incomplete and temporary identities do not own the resource pool.
This matches the separation in the reference
[A2Tools implementation](https://github.com/taengu/A2Tools-DPS-Meter/blob/main/src-tauri/src/combat/data_storage.rs),
particularly `own_list` and `set_local_identity_from_game`.

## State rules

- A full resource list replaces the balance, clears ownership and awaits a named
  server self record. An unreadable full list cannot reuse the previous value.
- A delta is a fresh server balance; it can be associated with the known local
  character when no new full list is awaiting confirmation.
- Names identify characters across per-map actor changes. Known server ids must
  agree; a missing server does not revoke a known matching name.
- Unnamed self records cannot bind a new list or revoke an existing owner.
- Map and temporary actor invalidations do not erase the resource ledger.
- Another character or known server hides an unmatched balance. The stored
  balance is kept so a later correct self record can restore it; it is only
  replaced by resource data or cleared by capture reset.
- A network loading pause hides the footer without clearing its state. Stopping
  capture or an error resets it. A new program session starts unknown.

## Verification

Protocol tests cover public reference packets, masks, zeros, malformed records
and unrelated resources. Ownership tests cover map exits, missing and later
confirmed servers, actor changes, same-name characters on different servers,
slow loading, fresh lists, older updates, temporary metadata and separation
from combat inference. Three new ownership regressions fail on 0.2.13.

The required live check is a confirmed reading in a dungeon, an exit back to
the world and a wait after the exit. A packet decode or one in-dungeon reading
alone does not establish that the balance survives a map transition.
