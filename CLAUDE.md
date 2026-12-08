# Dungeon Master

Игра, вдохновленная ДнД, в которой игрок - повелитель подземелья, в которое лезут герои в поисках сокровищ. Задача игрока - не допустить героев до сокровищницы. Написан на C#, Unity

## Диздок

Находится в ./docs/DESIGN_DOC.md. При разработке механик сверяйся с ним

## Генплан

Находится в ./docs/GEN_PLAN.md. В нем описан план разработки. Двигайся строго по нему.

## Архитектура

- Unity используется только для визуализации. Вся игровая логика должна быть выделена в отдельные сборки
- Сборки находятся по пути /Assets/Modules/
- Для UI (HUD) используй UI Toolkit. Карта — 3D-доска (`BoardView`) с наклонённой камерой; ввод по карте идёт через прозрачный слой UI Toolkit (`MapInputElement`)
- Анимации (пешки героев и босса на доске) — DOTween, только в Game.Unity (`BoardView`); анимации HUD (числа урона) — планировщик UI Toolkit, чтобы их можно было тестировать в EditMode; модели отображения (`MapViewModel`) остаются без твинов и тестируются в EditMode. DOTween импортирован из Asset Store (на OpenUPM официального пакета нет)
- Подробности и принятые решения по пробелам диздока: ./docs/ARCHITECTURE.md
- Баланс и симулятор: ./docs/BALANCE.md. После изменений правил боя/ловушек/отряда перепроверяй баланс симулятором

## WebGL / GitHub Pages

- Играбельный билд: https://ginoxxp.github.io/dungeon-master/ (ветка `gh-pages`, только содержимое билда + `.nojekyll`)
- Сборка: WebGL, сцена `Assets/Scenes/Game.unity`, вывод в `Builds/WebGL` (в .gitignore). Сжатие Gzip + Decompression Fallback (Pages не отдаёт `Content-Encoding`)
- Деплой: `git worktree add <tmp> gh-pages`, заменить содержимое на `Builds/WebGL/*` + `.nojekyll`, commit, push
- `Assets/Modules/Game.Unity/link.xml` сохраняет коллайдеры от стриппинга (`GameObject.CreatePrimitive` в `BoardView`)

## Тесты

- Разделяй тесты интерфейса и логики. Запускай через UTF только тесты интерфейса, для логики используй NUnit.
- Тесты логики: `dotnet test Tests/DungeonMaster.Logic.slnx` (фильтр: `--filter FullyQualifiedName~<Namespace>`). Код Core/Game пишется на C# 9 без UnityEngine
- Тесты интерфейса: UTF EditMode, сборка `DungeonMaster.Game.Unity.Tests.EditMode` (Assets/Modules/Game.Unity/Tests/EditMode)
- Не запускай все тесты на каждое изменение. Запускай ту группу тестов, которые относятся к задаче

## Правила

- Для новых фич создавай ветку формата feature/feature-name
- Для исправления fix/fix-name
- По завершению задач сливай ПР в мейн
- Изменяй CLAUDE.md по мере разработки и надобности
- Если в ходе разработки ты обнаружил какие-то несостыковки или проблемы в указаниях - сообщи мне

