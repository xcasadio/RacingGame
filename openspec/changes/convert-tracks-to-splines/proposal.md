# Proposal

## Why

L'auteur veut modifier une piste dans l'éditeur et voir la route changer. Aujourd'hui, c'est impossible. Faits relevés dans le code (`G` = `RacingGame.Gameplay`) :

- La forme de la route vient de trois fichiers `.Track` du jeu d'origine, lus par `G/Track/LegacyTrackFileReader.cs:19-64`. Aucun outil de l'éditeur ne les ouvre.
- Chaque générateur (route, glissières, colonnes) recalcule toute la piste pour lui seul (`G/Components/RaceTrackGeneratorComponent.cs:127-171`, `G/Track/LegacyTrackSceneFactory.Generators.cs:90-100`).
- Les fichiers lus restent dans des caches statiques que rien ne vide (`G/Track/LegacyTrackSceneFactory.cs:17-19`).
- Les générateurs savent se refaire quand un réglage change (`RaceTrackGeneratorComponent.cs:84-92`), mais pas dans les mondes de course : leurs entités y ont la politique `TickPolicy.Never` (`LegacyTrackSceneFactory.cs:85`), donc leur `Update` n'est pas appelé (`CasaEngine/CasaEngine/Framework/Scene/Entities/EntityPolicyResolver.cs:38`).
- La physique lit la piste une seule fois, à l'entrée dans le monde (`G/Components/RaceTrackPhysicsComponent.cs:60-78`).
- L'origine du monde est le centre des points bruts (`G/Track/RaceTrackLayout.cs:309-319`). Déplacer un point extrême déplacerait donc tout le monde.
- Les décors et les checkpoints sont écrits dans les mondes par le cuiseur, qui remplace le fichier entier (`scripts/RgceAssetCooker/WorldWriter.cs`). Une retouche faite à la main est perdue.

Le calcul de la route doit rester identique au bit près (`RaceTrackLayout.cs:8-15`), et aucun contrôle automatique ne le prouve : les exports existants arrondissent à six décimales et omettent les tangentes (`RacingGameCasaEngine/Bootstrap/TrackRuntimeSceneExporter.cs:426-444`, `:548-551`).

Ce changement est G2 du plan « RacingGame comme projet de l'éditeur ». Décisions de l'auteur du 2026-12-23 : la courbe est un asset du moteur, le calcul de la route reste dans RacingGame, les `.Track` sont convertis une fois puis abandonnés, les trois pistes restent identiques au bit près, l'aperçu est léger pendant le geste et complet au relâchement, et les objets placés ou modifiés à la main sont respectés.

## What Changes

- **Filet de sécurité** : un outil sans fenêtre calcule l'empreinte exacte de toutes les sorties des trois pistes. La référence est figée et versionnée avant toute modification.
- **Entrée neutre** : le calcul de la route ne connaît plus le format `.Track`. L'origine devient une donnée.
- **Plan partagé** : un seul calcul par révision de la piste, pour la route, les glissières, les colonnes et la physique.
- **Conversion** : points bruts et repères dans une courbe du moteur ; objets neutres et réglages de génération dans une donnée de jeu. Les fichiers `.Track` quittent le contenu du jeu.
- **Reconstruction en direct** : aperçu pendant le geste, reconstruction complète et physique à jour au relâchement. Le contenu de l'aperçu est choisi après mesure.
- **Régénération** : décors, checkpoints et départ sont refaits après une modification, sauf les objets placés, modifiés ou supprimés à la main.
- **RacingGame devient un plugin** : un manifeste remplace `GameplayDllName`.
- **Partie éditeur réduite** : nouveau projet `RacingGame.Editor`, jamais livré, qui lance la régénération à la fin d'un geste.
- **Moteur** : deux avances du sous-module, P1 (E1 et E2 1.6) puis P2 (E2 et E3).

**Hors périmètre :**

- le format, l'évaluation et les notifications de la courbe : `add-spline-asset` (E1) ;
- le chargement des plugins : `add-project-plugins` (E2) ;
- les poignées, y compris celles des marqueurs, le geste et l'annulation : `add-viewport-component-handles` (E3) ;
- la vitesse et les contacts : `restore-original-speed-scale` (G1) ;
- les noms de pistes, les tours et les temps : `run-the-game-from-the-editor` (G3) ;
- une quatrième piste, que l'auteur n'a pas demandée ;
- un éditeur des réglages de génération. Ils sont des données, mais les changer demande de recharger le monde ;
- un panneau de piste et une commande pour lever une protection ;
- toute correction des bizarreries du calcul d'origine.

## Capabilities

### New Capabilities

- `track-data` : ce qui décrit une piste, la preuve d'identité au bit près et la fin de l'usage des `.Track`.
- `track-live-editing` : plan partagé, aperçu, reconstruction, physique, régénération et retouches à la main.

### Modified Capabilities

- `asset-cooking` : `--worlds` ne remplace plus en bloc les trois mondes de course ; il garde les objets retouchés à la main.

## Impact

- **Jeu** : `RacingGame.Gameplay/Track/`, les générateurs et la physique de `Components/`, `Race/RaceWorldTemplates.cs`, `Race/RaceBootstrapAssets.cs`.
- **Nouveau projet** : `RacingGame.Editor/`, ajouté à `RacingGame.slnx`.
- **Outils** : nouveaux `scripts/TrackFingerprint/` et `scripts/LegacyTrackConverter/` ; `scripts/RgceAssetCooker/`.
- **Contenu** : trois courbes, trois données de piste, trois mondes recuits, trois `.Track` retirés de `RacingGameCasaEngine/Content/Tracks/`. Les mêmes fichiers restent dans `RacingGameOriginal/Core/Content/` (octets identiques, vérifié) et servent à la preuve.
- **Exécutable** : `TrackRuntimeSceneExporter.cs`, `ReferenceTrackSpace.cs`.
- **ADR** : 0054 (données de piste, conversion, origine figée, preuve) et 0055 (plan partagé, aperçu, régénération, plugin ; règle la question laissée ouverte par l'ADR-0042).
- **Projet de l'éditeur** : `Content/RacingGameCasaEngine.json`, manifeste `Content/Plugins/RacingGame/`, exclusions de `RacingGameCasaEngine.csproj`.
- **Dépendances** : E1, E2 et E3 avant de basculer le contenu ; G3 pour l'inscription des schémas (ses tâches 1.7, 2.1 et 2.2) et, si elle est prête, pour l'essai final dans Play (4.6) ; G1 avant les tâches qui touchent le calcul de la route et la physique.
