# Dungeon Master

A D&D-inspired game where **you are the dungeon lord**. A party of heroes is crawling into your lair in search of treasure — build the corridors, lay the traps, and keep them away from your treasury.

![Gameplay](.promo/screenshot.png)

## Play

▶ **[Play in the browser](https://ginoxxp.github.io/dungeon-master/)** (WebGL)

## How to play

- The dungeon is a hex board. You start with **7 corridor cards** and **4 trap cards**.
- Corridors connect 2 to 6 hex edges and must form a continuous path leading to you. Traps are placed on top of corridors. Placed cards can't be removed.
- Press **Ready** — the hero party (Barbarian, Fighter, Wizard, Rogue) appears at the farthest point of the dungeon and walks toward you. At forks they pick a random way, at dead ends they turn back.
- Every trap they step on forces a saving throw: arrows, pits, pendulums, spikes, nets, gas, runes and more.
- If the heroes reach you, a fight begins. Win it and you restore HP; lose it and the heroes take your gold.
- Each new round you get 3 more corridors and 2 more traps (hand limit: 7 corridors, 5 traps).

## Tech

- **C# / Unity** — Unity is used only for visualization; all game logic lives in separate assemblies under `Assets/Modules/` (plain C# 9, no `UnityEngine`).
- HUD built with **UI Toolkit**; the map is a 3D board with a tilted camera.
- Pawn animations with **DOTween**.

## Tests

```bash
# Game logic (NUnit)
dotnet test Tests/DungeonMaster.Logic.slnx
```

UI tests run through the Unity Test Framework (EditMode, `DungeonMaster.Game.Unity.Tests.EditMode`).

## Docs

Design documents (in Russian):

- [Design doc](docs/DESIGN_DOC.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Balance & simulator](docs/BALANCE.md)
- [Development plan](docs/GEN_PLAN.md)
