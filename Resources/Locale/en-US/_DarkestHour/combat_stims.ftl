# Combat stimulants (2026-12-04)
reagent-name-dh-tetraoxygen = O⁴ (tetraoxygen)
reagent-desc-dh-tetraoxygen = A combat stimulant: lungs and legs work as if on pure oxygen. Afterwards — an oxygen pit: breathlessness and suffocation.
reagent-name-dh-fury = "Fury"
reagent-desc-dh-fury = A combat adrenaline cocktail: pain fades, blows hit harder. Afterwards — a faint, arrhythmia, weakness.
reagent-name-dh-focus = "Focus"
reagent-desc-dh-focus = A neurostimulant: steady hands and a clear head. Afterwards — tremor, migraine, slurred speech; a large dose brings seizures.

dh-entity-effect-guidebook-combat-stim = { $chance ->
    [1] Grants
    *[other] grant
  } the effect of the "{ $kind }" combat stimulant; afterwards a crash scaled by the total dose

dh-stim-kind-oxygen4 = O⁴
dh-stim-kind-fury = Fury
dh-stim-kind-focus = Focus

dh-stim-onset-oxygen4 = Your lungs open wide — breathing is easy, your legs carry you.
dh-stim-onset-fury = Blood pounds in your temples. The pain fades, your hands itch to strike.
dh-stim-onset-focus = The world turns sharp and slow. Your hands are steady.

dh-stim-crash-oxygen4 = You can't get enough air! Every breath is like through a rag.
dh-stim-crash-fury = Your heart loses its rhythm, your vision darkens…
dh-stim-crash-focus = Your head is splitting, your hands are shaking.
dh-stim-crash-over = The crash passes. You are yourself again.

dh-stim-crash-tick-oxygen4 = You are gasping for air.
dh-stim-crash-tick-fury = Your heart is pounding out of rhythm.
dh-stim-crash-tick-focus = A migraine shoots through your head.

dh-stim-mixed = Your heart can't take the mix of stimulants!
dh-stim-overdose-oxygen4 = Your chest burns — your lungs can't take it.
dh-stim-overdose-fury = Your heart races too fast, your chest is tight.
dh-stim-seizure = { CAPITALIZE(THE($target)) } is convulsing!

dh-stim-severity-light = light
dh-stim-severity-normal = normal
dh-stim-severity-heavy = heavy
dh-stim-severity-lethal = lethal
dh-stim-analyzer-active = Combat stimulant "{ $stim }" active; expected crash — { $severity }.
dh-stim-analyzer-crash = "{ $stim }" crash: { $severity }, ~{ $seconds } s left.
