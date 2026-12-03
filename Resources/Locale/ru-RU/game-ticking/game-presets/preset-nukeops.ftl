nukeops-cond-nukeactiveinstation = Ядерная бомба была оставлена взведённой на станции.

nukeops-cond-nukedisknotoncentcom = Экипаж оставил диск ядерной аутентификации на станции.

nukeops-cond-nukediskoncentcom = Экипаж улетел с диском ядерной аутентификации.

nukeops-cond-nukeexplodedonincorrectlocation = Ядерная бомба взорвалась вне станции.

nukeops-crewmajor = [color=green]Разгромная победа экипажа![/color]

nukeops-crewminor = [color=green]Малая победа экипажа![/color]

nukeops-disk-carried-by = { " " }у [color=White]{ $name }[/color], [color=orange]{ $job }[/color], { $location } { $user ->
    [unknown] { "" }
    *[other] ([color=gray]{ $user }[/color])
}

nukeops-disk-location-title = Конечное местоположение диска:

nukeops-list-name = - [color=White]{ $name }[/color]

nukeops-list-name-user = - [color=White]{ $name }[/color] ([color=gray]{ $user }[/color])

nukeops-neutral = [color=yellow]Ничейный исход![/color]

nukeops-no-one-ready = Нет готовых игроков! Нельзя запустить пресет Ядерные оперативники.

nukeops-not-enough-ready-players = Недостаточно игроков готовы к игре! { $readyPlayersCount } игроков из необходимых { $minimumPlayers } готовы. Нельзя запустить пресет Ядерные оперативники.

nukeops-role-agent = Медик

nukeops-role-commander = Командир

nukeops-role-operator = Оператор

storage-hierarchy-list = { $items-left ->
    [0] { $existing-text } { $item },
    *[other] { $existing-text } { $item }, в
}

nukeops-briefing = Задача проста: доставьте заряд и убедитесь, что он взорвётся. Начинайте операцию.
nukeops-cond-allnukiesalive = Ни один ядерный оперативник не погиб.
nukeops-cond-allnukiesdead = Все ядерные оперативники погибли.
nukeops-cond-nukeactiveatcentcom = Ядерная бомба была взведена и доставлена в Metallistick Group!
nukeops-cond-nukeexplodedoncorrectstation = Ядерным оперативникам удалось взорвать станцию.
nukeops-cond-nukeexplodedonnukieoutpost = Аванпост ядерных оперативников уничтожен ядерным взрывом!
nukeops-cond-nukiesabandoned = Ядерных оперативников бросили.
nukeops-cond-somenukiesalive = Часть ядерных оперативников погибла.
nukeops-description = Ядерные оперативники нацелились на станцию. Не дайте им взвести и взорвать ядерную бомбу — защищайте диск ядерной аутентификации!
nukeops-list-start = Ядерными оперативниками были:
nukeops-opsmajor = [color=crimson]Крупная победа оперативников![/color]
nukeops-opsminor = [color=crimson]Малая победа оперативников![/color]
nukeops-title = Ядерные оперативники
nukeops-welcome =
    Вы — ядерный оперативник. Ваша цель — взорвать {$station} так, чтобы от неё осталась груда обломков. Руководство снабдило вас всем необходимым.
    Операция {$name} начинается!
