# Tasks

Chaque tâche cochée correspond à un commit qui inclut la mise à jour de ce fichier. L'icône donne le statut : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (question écrite sous la tâche, arrêt). Rien n'est poussé.

**Première tâche à lancer : 1.1.** La tâche 2.1 peut partir au même moment, dans un autre worktree.

- « Contrôles » : les deux builds et les sept contrôles d'`AGENTS.md` §5, à 0 erreur et 0 écart.
- « Banc complet » : tous les modes, jugés par `judge_full.py`, sans écart avec la référence en vigueur (`c5`, puis celle adoptée après `restore-original-speed-scale`), empreintes des fichiers du joueur inchangées.
- « Banc interface » : `--smoke-frontend` et `--capture-ui-screens`, sans écart avec la même référence.
- X = `RacingGameCasaEngine/`, P = `RacingGame.Gameplay/`.
- G1 = `restore-original-speed-scale`, G2 = `convert-tracks-to-splines`, E2 = `add-project-plugins`, E3 = `add-viewport-component-handles`, E4 = `add-game-lifecycle-and-full-play`.

## Lots et dépendances

| Lot | Attend | En parallèle avec |
|---|---|---|
| A. Code du jeu vers le plugin | rien | B, G1, G2, E1 à E4 |
| B. Fichiers de données | rien | A, G1, G2, E1 à E4 |
| C. Lecture des données | A, B, G1 ; P2 (tâche de G2) à partir de 3.3 ; G2 pour 3.5 | D |
| D. Lanceur et Play | A, 3.1, P2, E4 (4.0) ; 3.3 à partir de 4.6 | C jusqu'à 4.5 |
| E. Hôte du banc | C, D, conversion en plugin et tâches de G2 sur les validateurs | rien |

```text
1.1 > 1.2 > 1.3 > 1.4 > 1.5 > 1.6
2.1 > 2.2
1.6 + 2.1      > 1.7
1.6 + G1       > 3.1
2.2 + G1       > 3.2
3.1 + 2.2 + 1.7 + P2 > 3.3
3.3 + 3.2      > 3.4
3.3 + G2 3.4   > 3.5
P2 + E4        > 4.0 (P3)
3.1 + 4.0      > 4.1 > {4.2, 4.3, 4.4} > 4.5
4.5 + 3.3      > 4.6 > 4.7
3.4 + 3.5 + 4.7 + G2 (4.2, validateurs) > 5.1 > 5.2 > 5.3 > 5.4
```

P2 est l'avance du sous-module `CasaEngine` sur E2 et E3 complets, la tâche 4.1 « P2 : avancer le sous-module » de G2. P3 est l'avance sur E4, tâche 4.0 d'ici. Aucune autre tâche de ce changement ne déplace le sous-module.

Dans un lot, deux tâches ne vont en parallèle que si c'est écrit. Fichiers communs aux changements (`AssetInfos.json`, `RacingGame.slnx`, `Program.cs` et README du cuiseur, `docs/decisions/README.md`) : ajout court, le second à fusionner se rebase et régénère (design, décision 12).

## 1. Lot A : code du jeu vers le plugin (sans moteur, sans G1)

Tâches en série : toutes touchent `X/Bootstrap/RacingGameCasaEngineGame.cs`. Le lot ne modifie aucun validateur.

- [ ] ⏳ 1.1 Créer dans P l'interface que les écrans utilisent (design, décision 2), y déplacer la liste des résolutions et ses libellés, l'implémenter dans `RacingGameCasaEngineGame`, et faire dépendre d'elle les neuf écrans et leur base.

  Dépend de : rien.
  Fichiers : `X/Screens/*.cs`, `X/Bootstrap/RacingGameCasaEngineGame.cs`, `X/Bootstrap/RaceFrontEndFlow.cs` (constructions), nouveaux fichiers de P. Les membres statiques de résolution restent en renvoi pour les validateurs.
  Validation : aucun écran ne cite plus `RacingGameCasaEngineGame` ; contrôles ; banc interface.
  Commit : `refactor(racing-casa): decouple the screens from the executable's game class`

- [ ] ⏳ 1.2 Déplacer dans `P/Persistence/` la persistance et un service d'options : lecture, application, volumes, enregistrement. Le service reçoit de l'hôte le droit d'écrire et celui de changer l'affichage.

  Dépend de : 1.1.
  Fichiers : `X/Persistence/`, `X/Bootstrap/RacingGameCasaEngineGame.cs`, `X/GlobalUsings.cs`, `X/LegacyNamespaceStubs.cs`, nouveau dossier de P.
  Validation : un programme jetable lit et réécrit une copie des fichiers du joueur, octets identiques ; fichier absent, tronqué et valeur invalide se comportent comme avant ; contrôles ; banc interface.
  Commit : `refactor(racing-casa): move the player options into the gameplay plugin`

- [ ] ⏳ 1.3 Déplacer dans P la police, les sons de menu, les images d'interface et le ciel (chargement, caches, pipeline), avec la libération des tampons du ciel.

  Dépend de : 1.2.
  Fichiers : `X/UI/MenuSounds.cs`, `X/UI/UiImageResources.cs`, `X/UI/OpaqueGeometryAlphaViewPipeline.cs`, `X/Bootstrap/LegacySkyCubeViewPipeline.cs`, `X/Bootstrap/RacingGameCasaEngineGame.cs`, espaces de noms de X, P.
  Validation : contrôles ; banc complet.
  Commit : `refactor(racing-casa): move the sky, the font and the menu sounds into the gameplay plugin`

- [ ] ⏳ 1.4 Déplacer les écrans dans `P/Screens/` et le carrousel dans `P/UI/`.

  Dépend de : 1.3.
  Fichiers : `X/Screens/`, `X/UI/CarSelectionCarousel.cs`, espaces de noms de X, P.
  Validation : contrôles, dont les noms de types et d'éléments ; banc interface.
  Commit : `refactor(racing-casa): move the screens into the gameplay plugin`

- [ ] ⏳ 1.5 Déplacer dans `P/Flow/` le flow, le coordinateur d'interface, le binder et `RaceWorldFactory`. Le flow demande la sortie par l'interface de l'hôte. `RaceWorldFactory` sait dire quelle piste correspond à un monde de course.

  Dépend de : 1.4.
  Fichiers : `X/Bootstrap/RaceFrontEndFlow.cs`, `RaceRuntimeUiCoordinator.cs`, `RuntimeRaceWorldBinder.cs`, `X/Worlds/`, `X/Bootstrap/RacingGameCasaEngineGame.cs`, espaces de noms de X, P.
  Validation : contrôles ; banc complet.
  Commit : `refactor(racing-casa): move the game flow and the race binding into the gameplay plugin`

- [ ] ⏳ 1.6 Réunir ces services dans l'objet de jeu de P (design, décision 1), raccourcis et visibilité compris. L'exécutable l'appelle aux mêmes moments, dans le même ordre, et garde fenêtre, automatisation, `Draw` et captures. Écrire l'ADR-0057 et sa ligne d'index.

  Dépend de : 1.5.
  Fichiers : `X/Bootstrap/RacingGameCasaEngineGame.cs`, objet de jeu dans P, `docs/decisions/0057-*.md`, index des ADR.
  Validation : contrôles ; banc complet, deux passes identiques ; essai de F1, F2, F3 et F5.
  Commit : `refactor(racing-casa): gather the game services in one object of the plugin`

- [ ] ⏳ 1.7 Faire appeler directement par l'exécutable la fonction d'inscription des schémas de 2.1, après l'inscription des loaders du moteur et avant le premier monde. Le jeu ne lit encore aucun document.

  Dépend de : 1.6, 2.1.
  Fichiers : `X/Bootstrap/RacingGameCasaEngineGame.cs`.
  Validation : une lecture temporaire des quatre documents dans l'exécutable réussit, puis est retirée ; contrôles ; banc interface.
  Commit : `feat(racing-casa): register the game data schemas in the executable`

## 2. Lot B : fichiers de données (sans moteur, sans G1, parallèle au lot A)

Le jeu ne lit pas encore ces fichiers. Aucun fichier du lot A n'est touché.

- [ ] ⏳ 2.1 Ajouter dans P les types de lecture, la fonction unique d'inscription des schémas (design, décision 5) et le chargeur des pistes, règles, couleurs, aides et temps, puis les quatre documents `X/Content/Data/*.typeddata` et leurs entrées au catalogue. Écrire l'ADR-0056 et sa ligne d'index.

  Dépend de : rien.
  Fichiers : nouveau dossier de données de P, `X/Content/Data/`, `X/Content/AssetInfos.json`, `scripts/generate_rgce_content_assets.py`, `docs/decisions/0056-*.md`, index des ADR.
  Validation : un programme jetable charge les documents par le moteur et compare toutes les valeurs à `RaceFrontEndCatalog` et `RaceGameMode`, 0 écart ; une seconde inscription échoue avec l'erreur du moteur ; les textes de temps affichés sont identiques ; seconde exécution du générateur sans changement ; contrôles.
  Commit : `feat(racing-casa): describe tracks, rules, colours, help and times as typed data`

- [ ] ⏳ 2.2 Ajouter au cuiseur le contrôle des données du jeu : lecture, nombres d'éléments, mondes cités présents au catalogue. Le cuiseur appelle directement la fonction d'inscription de 2.1. L'ajouter aux contrôles d'`AGENTS.md` §5 et au README du cuiseur.

  Dépend de : 2.1.
  Fichiers : nouveau fichier de contrôle et `Program.cs` dans `scripts/RgceAssetCooker/`, son README, `AGENTS.md`.
  Validation : 0 erreur sur le contenu ; sur une copie, une couleur retirée, un monde inconnu et un fichier tronqué donnent chacun une erreur qui nomme le document ; contrôles.
  Commit : `feat(asset-cooker): check the typed game data`

## 3. Lot C : lecture des données (après G1)

- [ ] ⏳ 3.1 Remplacer les cinq conversions de `World.Game` par un seul accès au jeu en cours (design, décision 4).

  Dépend de : 1.6, G1 fusionné.
  Fichiers : `ChaseCameraRigComponent.cs`, `DebugFreeCameraComponent.cs`, `RaceFlowCoordinatorComponent.cs`, `VehicleDynamicsComponent.cs`, `RaceGamepadVibration.cs`, nouveau fichier de P.
  Validation : une seule conversion restante dans P ; contrôles ; banc complet.
  Commit : `refactor(racing-casa): reach the running game through one function`

- [ ] ⏳ 3.2 Ajouter le document des voitures, avec les valeurs fixées par G1 (catalogue et fichiers de réglage de sa tâche 1.3), et son contrôle dans le cuiseur. Peut aller en parallèle de 3.1 et du lot A.

  Dépend de : 2.2, G1 fusionné.
  Fichiers : dossier de données de P, `X/Content/Data/`, `AssetInfos.json`, `scripts/generate_rgce_content_assets.py`, fichier de contrôle du cuiseur.
  Validation : programme jetable, toutes les valeurs de profil et de barres identiques bit à bit au code ; contrôles.
  Commit : `feat(racing-casa): describe the cars as typed data`

- [ ] ⏳ 3.3 Faire lire à `RaceFrontEndCatalog` les pistes, règles, couleurs, aides et temps dans les documents. `Plugin.cs` appelle la fonction d'inscription par `PluginContext.Assets`, si la tâche 4.2 « Convertir RacingGame en plugin » de G2 ne l'a pas déjà fait ; le banc de conduite l'appelle directement, si la tâche 3.3 de G2 ne l'a pas déjà fait, comme l'exécutable le fait depuis 1.7. Retirer ces tables du code, la lecture du nombre de tours dans un libellé, les deux analyseurs de temps et les textes jamais affichés.

  Dépend de : 1.7, 2.2, 3.1, et tâches 1.6, 1.7, 3.3 et 4.3 d'E2, reçues par la tâche 4.1 « P2 : avancer le sous-module » de G2. La conversion du jeu en plugin n'est pas nécessaire ici : `PluginContext.Assets` marche aussi avec `GameplayDllName` seul (design d'E2, décision 3).
  Fichiers : `P/Plugin.cs`, `RaceFrontEndCatalog.cs`, `RaceGameMode.cs`, `RuntimeRaceSession.cs`, `RaceWorldFactory`, `ChaseCameraRigComponent.cs` (durée du compte à rebours), `LegacyCarVisualFactory.cs`, écrans HUD, highscores, piste et aide, `scripts/RgceDrivingBench/` (chargement des documents) ; un validateur seulement s'il lit un membre retiré, après accord avec G2 sur l'ordre de fusion.
  Validation : contrôles ; banc complet ; tours portés à 1 dans une copie du contenu, la course finit après un tour ; dans l'éditeur, voiture affichée puis deux rechargements des scripts sans erreur, sans doublon de schéma et sans avertissement de contexte retenu.
  Commit : `refactor(racing-casa): read tracks, rules, colours, help and times from the data`

- [ ] ⏳ 3.4 Faire lire les voitures dans leur document et retirer les tables du code.

  Dépend de : 3.2, 3.3.
  Fichiers : `RaceFrontEndCatalog.cs`, fichiers de réglage des voitures, `VehicleDynamicsComponent.cs`, `RacingPlayerController.cs`, écran de sélection de voiture, `scripts/RgceDrivingBench/`.
  Validation : contrôles ; mesures du banc de conduite identiques avant et après ; banc complet, audits de profil et de vitesse maximale identiques à la référence de G1.
  Commit : `refactor(racing-casa): read the cars from the data`

- [ ] ⏳ 3.5 Désigner une piste par l'identifiant de sa donnée, ajouté au document des pistes, et retirer la table de noms de `RaceBootstrapAssets.cs`.

  Dépend de : 3.3, et la tâche 3.4 « Retirer les `.Track` du contenu » de G2, fusionnée. Peut aller en parallèle de 3.4.
  Fichiers : `RaceBootstrapAssets.cs`, document des pistes et son type de lecture, contrôle du cuiseur, appels dans `P/Track/` après accord avec G2 sur l'ordre de fusion.
  Validation : la donnée citée est celle du monde de chaque piste ; empreinte des pistes de G2 inchangée ; contrôles ; banc complet.
  Commit : `refactor(racing-casa): identify a track by the id of its data`

## 4. Lot D : lanceur et Play (après E4)

- [ ] ⏳ 4.0 Avancer le sous-module `CasaEngine` sur la version qui contient E4 complet (P3), sans autre changement.

  Dépend de : la tâche 4.1 « P2 : avancer le sous-module » de G2 (P2) ; E4 terminé, relu, ses contrôles passés, et committé sur la branche d'intégration du moteur `chantier/rgce-editor-project`. `AGENTS.md` §3 demande un changement du moteur archivé : cette condition différente est soumise à l'auteur avec les plans.
  Fichiers : pointeur `CasaEngine` seulement.
  Validation : contrôles ; banc complet ; l'éditeur ouvre le projet. Le commit du moteur est poussé avant tout push du jeu, selon la règle en vigueur.
  Commit : `chore(casaengine): advance the engine to the game lifecycle`

- [ ] ⏳ 4.1 Brancher l'objet de jeu sur le cycle de vie d'E4, le déclarer dans le projet et lui donner le type d'hôte. L'accès de 3.1 trouve aussi cet objet. L'exécutable garde son propre appel.

  Dépend de : 1.6, 3.1, 4.0.
  Fichiers : nouvel adaptateur dans P, objet de jeu, fichier d'accès de 3.1, `X/Content/RacingGameCasaEngine.json`.
  Validation : contrôles ; banc complet ; l'éditeur ouvre le projet et une course en édition sans créer de voiture ni d'écran.
  Commit : `feat(racing-casa): start the game from its plugin`

Les tâches 4.2, 4.3 et 4.4 peuvent aller en parallèle.

- [ ] ⏳ 4.2 Remplacer la réflexion sur les contrôleurs de joueur par l'accès public d'E4.

  Dépend de : 4.1.
  Fichiers : binder.
  Validation : plus aucune réflexion sur `World` dans le jeu ; contrôles ; banc complet.
  Commit : `refactor(racing-casa): set the player controller through the engine's public access`

- [ ] ⏳ 4.3 Fournir le ciel par le point d'entrée d'E4 pour les vues, avec libération au changement de monde et à l'arrêt.

  Dépend de : 4.1.
  Fichiers : service du ciel.
  Validation : contrôles ; banc complet.
  Commit : `refactor(racing-casa): draw the sky through the engine's view pipeline hook`

- [ ] ⏳ 4.4 Appliquer les règles de la décision 6 selon l'hôte : affichage du joueur avant le premier monde dans le lanceur ; dans Play, aucune écriture, affichage ignoré, volumes rendus à l'arrêt.

  Dépend de : 4.1.
  Fichiers : service d'options.
  Validation : un programme jetable parcourt les trois hôtes, écritures seulement pour le lanceur ; contrôles ; banc interface.
  Commit : `feat(racing-casa): apply the player's settings according to the host`

- [ ] ⏳ 4.5 Rendre le projet jouable par le lanceur : contrôler d'abord la présence du shader du ciel et de la police dans sa sortie, passer `FirstWorldLoaded` à `Worlds/FrontEnd.world`, ajouter le lanceur à `RacingGame.slnx`, documenter la commande. Écrire l'ADR-0058 et sa ligne d'index.

  Dépend de : 4.2, 4.3, 4.4.
  Fichiers : `X/Content/RacingGameCasaEngine.json`, `RacingGame.slnx`, `AGENTS.md`, `docs/decisions/0058-*.md`, index des ADR.
  Validation : par le lanceur, avec une sauvegarde des fichiers du joueur, titre, menus, une course sur chaque piste, pause, fin, options et sortie ; taille et plein écran enregistrés en place à l'écran titre ; première sortie sans Options, fichiers inchangés ; sortie d'Options, fichiers relus par l'ancien exécutable ; mêmes vues qu'avec l'ancien exécutable ; contrôles. Essai par l'auteur.
  Commit : `feat(racing-casa): run the game with the standard launcher`

- [ ] ⏳ 4.6 Jouer le monde de course ouvert (design, décisions 7 et 8) et revoir les champs statiques de `LegacyCarVisualFactory.cs`.

  Dépend de : 4.5 ; 3.3 fusionné, qui touche aussi `LegacyCarVisualFactory.cs`.
  Fichiers : flow, objet de jeu, `LegacyCarVisualFactory.cs`.
  Validation : Play sur les trois pistes, bonne piste et bon nombre de tours ; F1 puis arrêt ; retour au menu ; `Editor.world` sans écran ni erreur ; cinq cycles Play et arrêt, puis un rechargement des scripts ; projet, monde et fichiers du joueur inchangés ; contrôles ; banc complet.
  Commit : `feat(racing-casa): play the open race world from the editor`

- [ ] ⏳ 4.7 Jouer le jeu complet depuis l'éditeur, carrousel et sortie compris.

  Dépend de : 4.6.
  Fichiers : flow, objet de jeu, carrousel, écran Options.
  Validation : depuis un monde de course ouvert, titre, menus, deux courses de suite, Options avec changement de résolution et de volume, Exit ; l'éditeur reste ouvert et retrouve monde, vues, curseur et volume ; contrôles ; banc interface. Essai par l'auteur.
  Commit : `feat(racing-casa): play the full game from the editor`

## 5. Lot E : hôte du banc (en dernier)

- [ ] ⏳ 5.1 Faire démarrer l'exécutable par le fichier de projet et le point d'entrée du plugin, avec l'assembly déjà référencée. Copier dans sa sortie le JSON et le manifeste du plugin. Retirer l'appel direct de 1.7 : le plugin inscrit alors les schémas, et une double inscription est refusée.

  Dépend de : 3.4, 3.5, 4.7, la tâche 4.2 « Convertir RacingGame en plugin » de G2, et ses tâches qui touchent des validateurs ou l'export (1.2, 2.1 et 3.4), fusionnées.
  Fichiers : `X/Program.cs`, `X/Bootstrap/RacingGameCasaEngineGame.cs`, `X/RacingGameCasaEngine.csproj`.
  Validation : une seule copie de `RacingGame.Gameplay` chargée ; schémas inscrits une fois ; sortie sans binaire d'éditeur ; contrôles ; banc complet, deux passes identiques.
  Commit : `refactor(racing-casa): start the image bench like the launcher`

- [ ] ⏳ 5.2 Réduire l'exécutable au banc : retirer l'appel direct à l'objet de jeu, les renvois et les espaces de noms vides ; sans mode, sortir en erreur en nommant la commande du lanceur.

  Dépend de : 5.1, acceptation de 4.5 et 4.7 par l'auteur.
  Fichiers : `X/` hors `Content/`, dont les `using` des validateurs.
  Validation : sans mode, code de sortie non nul et aucune fenêtre ; deux modes refusés ; contrôles ; banc complet.
  Commit : `refactor(racing-casa): reduce the executable to the image bench host`

- [ ] ⏳ 5.3 Mettre à jour la documentation : `AGENTS.md`, README de `X`, `ai-agent/HANDOVER.md`, chemins `Source` des specs pour les fichiers déplacés, limites connues (meilleurs temps non enregistrés, fin du tour à environ 80 %).

  Dépend de : 5.2.
  Fichiers : ces documents seulement.
  Validation : chaque chemin cité existe ; `openspec validate --all --strict`.
  Commit : `docs(racing-casa): describe the launcher, Play and the bench host`

- [ ] ⏳ 5.4 Contrôle final : banc complet, essais du lanceur et de Play, revue indépendante par un agent neuf.

  Dépend de : 5.3.
  Fichiers : ce fichier, avec les résultats.
  Validation : contrôles ; banc complet, deux passes ; verdict de la revue rapporté tel quel ; toute correction fait l'objet de sa propre tâche.
  Commit : `docs(openspec): record the final checks of run-the-game-from-the-editor`
