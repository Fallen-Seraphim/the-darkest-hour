## Z-уровни

dh-zlevel-name-ground = ground level
dh-zlevel-name-up = level +{ $level }
dh-zlevel-name-down = level -{ $level }
dh-zlevel-map-up = Level +{ $level }
dh-zlevel-map-down = Underground level -{ $level }
dh-zlevel-fell = You fall { $levels ->
    [one] a floor down!
   *[other] { $levels } floors down!
}
dh-zlevel-look-nothing = There are no other levels here.
dh-zlevel-look-nothing-up = There is nothing above.
dh-zlevel-look-nothing-down = There is nothing below.
dh-zlevel-look-too-far = You can't see that far — a wielded x8 or x16 scope would help.
dh-zlevel-look-covered = There's a ceiling above you — find a ladder or a lift shaft.
dh-zlevel-look-no-edge = Nothing to look down through — get to an edge, a ladder, a hatch or a manhole.
dh-zlevel-look-start = You look at { $level }.
dh-zlevel-look-stop = You stop looking.
dh-lift-choose-floor = Choose a level in the alternative actions.
dh-lift-verb-send-to = Send to { $level }
dh-lift-verb-call-from = Call from { $level }
dh-mortar-covered = There's a roof overhead — the mortar can't fire.
dh-field-gun-status-covered = There's a roof overhead — no indirect fire.

cmd-dhzlevel-desc = Z-levels for mapping: lists the levels of your stack, or creates an empty level in it.
cmd-dhzlevel-help = Usage: dhzlevel [level] (−3..8, not 0)
cmd-dhzlevel-no-map = You are not on a map.
cmd-dhzlevel-no-stack = This map has no Z-levels yet.
cmd-dhzlevel-entry = Level { $level }: map { $map }
cmd-dhzlevel-exists = That level already exists.
cmd-dhzlevel-range = Level must be from -3 to 8 and not 0.
cmd-dhzlevel-created = Created level { $level } as map { $map }. Build the floor there at the same coordinates and save it with savegrid.
dh-zlevel-moved = You move to { $level }.
cmd-dhztp-desc = Z-levels for mapping: move to the same spot on another level.
cmd-dhztp-help = Usage: dhztp <level>
cmd-dhztp-no-level = There is no such level here.
cmd-dhzload-desc = Z-levels for mapping: load a grid file into a level (the level is created if missing).
cmd-dhzload-help = Usage: dhzload <level> <path to grid .yml>
cmd-dhzload-failed = Failed to load the grid.
cmd-dhzload-done = Grid loaded into level { $level } (map { $map }).
cmd-dhzsave-desc = Z-levels for mapping: save every level except the ground (use savemap for it) as folder/level_N.yml.
cmd-dhzsave-help = Usage: dhzsave <folder> (stand on any level of the stack)
cmd-dhzsave-empty = Level { $level }: no grid, skipped.
cmd-dhzsave-many = Level { $level }: { $count } grids — only the first is saved, merge them into one.
cmd-dhzsave-saved = Level { $level } saved to { $path }.
cmd-dhzsave-failed = Level { $level }: failed to save.
cmd-dhzroofs-desc = Z-levels for mapping: mark roofs under the floors of upper levels (no sun or weather there).
cmd-dhzroofs-done = Roof flags set: { $count }.
cmd-dhzcheck-desc = Check a Z-level stack for mapping issues.
cmd-dhzcheck-help = Usage: dhzcheck (stand on a level in the stack to check)
cmd-dhzcheck-no-map = You must be on a map.
cmd-dhzcheck-invalid-level = Error: level { $level } is outside the allowed range.
cmd-dhzcheck-duplicate-level = Error: the stack contains multiple maps for level { $level }.
cmd-dhzcheck-empty-level = Warning: level { $level } has no grids.
cmd-dhzcheck-many-grids = Warning: level { $level } has { $count } grids; dhzsave will only save the first.
cmd-dhzcheck-missing-ground = Error: the stack has no level 0.
cmd-dhzcheck-missing-roof-coverage = Warning: { $count } tile(s) on level { $lower } lack roof coverage beneath floors on level { $upper }; first at ({ $x }, { $y }). Check roof flags with `dhzroofs`.
cmd-dhzcheck-disconnected-ladder = Warning: a ladder at ({ $x }, { $y }) on level { $level } has no connection to an adjacent level.
cmd-dhzcheck-blocked-ladder = Warning: the ladder at ({ $x }, { $y }) on level { $level } connects { $direction }, but there is no floor to land on at the destination.
cmd-dhzcheck-summary = Check complete: { $errors } error(s), { $warnings } warning(s).
dh-lift-ui-title = Lift
dh-lift-ui-busy = The lift is moving...
dh-lift-ui-ready = Choose a floor.
dh-lift-ui-here = { $level } (you are here)
dh-lift-ui-send = Send
dh-lift-ui-call = Call

dh-zladder-verb-up = Climb up
dh-zladder-verb-down = Climb down
dh-zladder-verb-look-up = Look up
dh-zladder-verb-look-down = Look down
