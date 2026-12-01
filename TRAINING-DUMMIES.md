# Training dummy sessions

EntityRegistry already identifies catalogued `IsDummy` targets and treats them as
boss-style targets for damage selection. The old combat-ending paths ignored that
distinction: zero HP/death ended the encounter, HP refills looked like a wipe,
battle-exit messages ended it, and later hits on HP 0 were discarded as corpse
ticks. This could create one short encounter for each training attack.

For recognised dummies, those target notifications update the observed state but
do not end the training session. Damage and DoT on their reported HP 0 still count;
a newly announced dummy actor can replace the old target without replacing the
encounter id, start time or totals. Training does not produce a kill ETA.

The session still ends on manual reset, normal identity/map/group boundaries,
leaving training to damage an ordinary enemy, or a long outgoing-damage pause
(`BossIdleTimeoutMs`, 30 seconds by default). Final DPS retains the normal
first-to-last-damage time calculation. Other targets keep their death, wipe,
idle and post-mortem DoT rules. Dummy classification uses the existing catalog
flag, not NPC names or an assumption that all one-hit targets are training NPCs.

The session cache can retain a recognised training target with HP 0. Ordinary
dead bosses remain excluded. This does not bypass the existing cached-identity
validation when the server subsequently describes a conflicting entity.

Ten regression cases cover both damage modes, repeated one-hit notifications,
HP regeneration, battle exit, hits and DoT at zero HP, target replacement, idle,
switching back to real enemies, genuine boss death, party damage and healing.
Nine fail on 0.2.18; all pass with the change, alongside the full existing suite.

The local session-status `Training` object provides the encounter id, active/end
state, target code, damage, combat duration and ignored-event counters. A live
check must confirm that the current game's dummy is recognised, that the id stays
stable and total damage increases across attacks. These local diagnostics are
not uploaded or bundled with releases.
