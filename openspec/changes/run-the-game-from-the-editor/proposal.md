# Proposal

## Why

Le jeu ne tourne aujourd'hui que par son propre exécutable. Le lanceur standard du moteur et le Play de l'éditeur chargent le plugin `RacingGame.Gameplay`, dont le point d'entrée est vide (`RacingGame.Gameplay/Plugin.cs`) : ils n'ont donc ni menus, ni voiture, ni ciel, ni options. L'auteur a décidé le 2026-12-23 que le jeu doit se lancer par le lanceur standard et par Play, avec le choix entre le monde ouvert et le jeu complet, et que l'exécutable actuel ne sera plus à la fin qu'un outil du banc.

Faits vérifiés dans le code (aucun build ni lancement n'a été fait pour ce plan) :

- **Tout le déroulement est dans l'exécutable.** `RacingGameCasaEngine/Bootstrap/RacingGameCasaEngineGame.cs` crée le flow, la session, les options, le binder et la vibration (:96-100), puis règle le ciel, les volumes, les raccourcis et la visibilité.
- **Les écrans dépendent de cette classe**, dont ils n'utilisent qu'une dizaine de membres.
- **Un membre privé du moteur est lu par réflexion** : `World._playerControllers` (`RuntimeRaceWorldBinder.cs:18-20, 49`).
- **La course ne vient pas du monde chargé** mais de `SelectedTrackIndex` (`RuntimeRaceWorldBinder.cs:82`) : ouvrir directement un monde de course jouerait la mauvaise piste.
- **Les données sont du code** : couleurs, pistes, aides, temps et voitures sont dans `RaceFrontEndCatalog.cs`. Le nombre de tours est lu dans le libellé « 2 laps » (`RaceGameMode.cs:200-210`). Un temps « 01:11.82 » est relu par deux analyseurs identiques (`RuntimeRaceSession.cs:~233-256`, `RaceHudScreen.cs:266-288`).
- **Le moteur offre déjà des données typées** (ADR-0388 du moteur, `CasaEngine/CasaEngine/Framework/Assets/Data/TypedDataSchemaRegistry.cs`).

## What Changes

- Les pistes, les règles, les couleurs, les textes d'aide, les temps de référence et les voitures deviennent des assets `.typeddata`, aux valeurs identiques à celles du code. Le nombre de tours devient un entier et les temps des millisecondes.
- Les écrans, le flow, les options, les sons de menu, le carrousel, le binder et le ciel passent dans `RacingGame.Gameplay`, derrière un seul objet de jeu.
- Le jeu se lance par `CasaEngine.Launcher` avec `RacingGameCasaEngine.json`.
- Play joue le monde de course ouvert, ou le jeu complet depuis l'écran titre.
- Les fichiers de réglages du joueur gardent leur dossier, leur nom, leurs clés et leur format. Play les lit et ne les écrit jamais.
- **BREAKING** (à la fin seulement) : `RacingGameCasaEngine.exe` sans mode d'automatisation ne lance plus le jeu ; il s'arrête avec un message qui nomme la commande du lanceur.

Hors périmètre, documenté seulement :

- l'enregistrement des meilleurs temps : l'écran montre toujours les temps de référence ;
- la fin du tour au dernier checkpoint, à environ 80 % de la piste (`RaceGameMode.cs:147-170`) ;
- la musique et les sons de moteur ;
- toute nouvelle valeur de voiture : `restore-original-speed-scale` les fixe, ce changement les transporte ;
- la conversion des pistes, les mondes et leur édition : `convert-tracks-to-splines` ;
- les constructeurs de mondes de `RaceWorldTemplates.cs`, qui servent au cuiseur : les mondes sont déjà des assets (ADR-0042, Proposed) ;
- une quatrième piste : l'écran de sélection a trois emplacements fixes ;
- la distribution du jeu et le chargement asynchrone.

## Capabilities

### New Capabilities

- `game-data` : données du jeu en assets typés, leur lecture et leur contrôle.
- `game-hosting` : lanceur standard, Play d'un monde ou du jeu complet, hôte du banc.

### Modified Capabilities

- `screens-and-hud` : réglages selon l'hôte, écran d'ouverture selon l'hôte, modes d'automatisation portés par le seul hôte du banc.
- `race-camera` : F1 selon l'hôte.
- `race-rendering` : `--color-pipeline` devient une option du seul hôte du banc.

## Impact

- **Dépendances moteur** : `add-game-lifecycle-and-full-play` (lots D et E, reçu par la tâche 4.0) et `add-project-plugins` (bascule des données, lot C, reçu par `convert-tracks-to-splines`). Les besoins sont décrits dans `design.md`, sans nom d'API.
- **Dépendances jeu** : `restore-original-speed-scale` avant les données de voiture et les composants qu'il possède ; conversion du jeu en plugin et tâches sur les validateurs de `convert-tracks-to-splines` avant le lot E.
- **Sans attente** : les lots A et B démarrent tout de suite, en parallèle.
- **Code** : `RacingGameCasaEngine/` (Bootstrap, Screens, UI, Persistence, Worlds), `RacingGame.Gameplay/`, `scripts/RgceAssetCooker/`, `scripts/generate_rgce_content_assets.py`, `RacingGame.slnx`.
- **Contenu** : nouveaux fichiers sous `Content/Data/`, leurs entrées dans `AssetInfos.json`, `FirstWorldLoaded` du projet. Les mondes ne changent pas.
- **Banc** : aucun écart attendu, à aucune étape.
- **ADR** : 0056 (données), 0057 (objet de jeu dans le plugin), 0058 (hôtes et exécutable du banc).
