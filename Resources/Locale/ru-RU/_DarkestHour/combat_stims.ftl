# Боевые стимуляторы (2026-12-04)
reagent-name-dh-tetraoxygen = O⁴ (тетракислород)
reagent-desc-dh-tetraoxygen = Боевой стимулятор: лёгкие и ноги работают как на чистом кислороде. После — «кислородная яма»: одышка и удушье.
reagent-name-dh-fury = «Ярость»
reagent-desc-dh-fury = Боевой адреналиновый коктейль: боль притуплена, удары сильнее. После — обморок, аритмия, слабость.
reagent-name-dh-focus = «Фокус»
reagent-desc-dh-focus = Нейростимулятор: твёрдые руки и ясная голова. После — тремор, мигрень, смазанная речь; большая доза — судороги.

dh-entity-effect-guidebook-combat-stim = { $chance ->
    [1] Даёт
    *[other] даёт
  } действие боевого стимулятора «{ $kind }»; после — откат по суммарной дозе

dh-stim-kind-oxygen4 = O⁴
dh-stim-kind-fury = Ярость
dh-stim-kind-focus = Фокус

dh-stim-onset-oxygen4 = Лёгкие будто раскрылись — дышится легко, ноги сами несут.
dh-stim-onset-fury = Кровь стучит в висках. Боль уходит, руки чешутся ударить.
dh-stim-onset-focus = Мир становится резким и медленным. Руки не дрожат.

dh-stim-crash-oxygen4 = Воздуха не хватает! Каждый вдох — как через тряпку.
dh-stim-crash-fury = Сердце сбивается с ритма, в глазах темнеет…
dh-stim-crash-focus = Голову раскалывает, руки трясутся.
dh-stim-crash-over = Откат проходит. Вы снова в своём теле.

dh-stim-crash-tick-oxygen4 = Вы задыхаетесь.
dh-stim-crash-tick-fury = Сердце колотится невпопад.
dh-stim-crash-tick-focus = Голову простреливает мигрень.

dh-stim-mixed = Сердце не выдерживает смеси стимуляторов!
dh-stim-overdose-oxygen4 = В груди жжёт — лёгкие не выдерживают.
dh-stim-overdose-fury = Сердце бьётся слишком часто, в груди давит.
dh-stim-seizure = { CAPITALIZE(THE($target)) } бьётся в судорогах!

dh-stim-severity-light = лёгкий
dh-stim-severity-normal = обычный
dh-stim-severity-heavy = тяжёлый
dh-stim-severity-lethal = смертельный
dh-stim-analyzer-active = Боевой стимулятор «{ $stim }» действует; ожидаемый откат — { $severity }.
dh-stim-analyzer-crash = Откат «{ $stim }»: { $severity }, ещё ~{ $seconds } с.
