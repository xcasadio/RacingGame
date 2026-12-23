# Design

## Context

Abréviations : X = `RacingGameCasaEngine/`, P = `RacingGame.Gameplay/`, CE = `CasaEngine/CasaEngine/`. Les numéros de ligne sont ceux du commit `f3a6b6f` du jeu.

| Élément | Aujourd'hui | Source |
|---|---|---|
| Lancement | l'exécutable charge lui-même le catalogue et ne lit pas le JSON du projet | `X/Program.cs:38-47` |
| Réglages d'affichage | lus avant la création du jeu | `X/Program.cs:48-63` |
| Services du jeu | créés par le constructeur du jeu | `X/Bootstrap/RacingGameCasaEngineGame.cs:96-100` |
| Monde chargé | options d'environnement, binder, options, ciel, curseur, visibilité, flow, dans cet ordre | même fichier, :294-303 |
| Image | mise à jour de base, carrousel, raccourcis, coordinateur d'interface | même fichier, :332-338 |
| Ciel | remplace le pipeline et la couleur de fond des vues du monde | même fichier, :340-376 |
| Accès des composants au jeu | `World.Game` converti en `IRaceGameHost` | `ChaseCameraRigComponent.cs:79`, `DebugFreeCameraComponent.cs:39`, `RaceFlowCoordinatorComponent.cs:32`, `VehicleDynamicsComponent.cs:76,235`, `RaceGamepadVibration.cs:44` |

`P` référence déjà le moteur et MGUI, et ouvre ses types internes à l'exécutable et au cuiseur (`RacingGame.Gameplay.csproj`). Le déplacement ne demande donc ni projet ni dépendance de plus.

Points du moteur qui comptent ici :

- `ProjectSettingsHelper.Load` lit les réglages du projet, charge le plugin, **puis** le catalogue. Le point d'entrée du plugin ne peut donc lire aucun asset.
- `TypedDataSchemaRegistry.Register` refuse un schéma déjà inscrit et n'a pas de désinscription. Le gestionnaire de contenu survit à un rechargement des scripts : une seconde inscription échouerait et l'ancien type resterait référencé.
- `CasaEngineGame.ApplyDisplaySettings` écrit les réglages du projet même quand l'éditeur gère les vues.
- `World.PlayerControllers` se lit publiquement (`World.cs:209`) ; seul l'ajout passe par la réflexion.
- Les cinq mondes n'ont ni mode de jeu ni pion par défaut. Le lanceur ne crée donc aucun contrôleur en trop (`World.cs:838`).

## Goals / Non-Goals

**Goals:**

- Un seul code de jeu pour le lanceur, Play et le banc.
- Des données lisibles et modifiables sans recompiler, aux valeurs strictement identiques.
- Les fichiers du joueur intacts.
- Chaque étape prouvée sans écart au banc.

**Non-Goals:** voir le hors-périmètre de `proposal.md`. Pas d'éditeur de données dédié, pas de migration de schéma, pas de nouveau projet.

## Decisions

### 1. Un seul objet de jeu dans le plugin (ADR-0057)

Un objet interne de `P` réunit session, flow, coordinateur, binder, options, sons, police, ciel, carrousel, vibration et raccourcis. Il expose quatre moments : démarrage, monde chargé, après la mise à jour du monde, arrêt. L'exécutable l'appelle d'abord depuis `RacingGameCasaEngineGame`, aux mêmes moments et dans le même ordre qu'aujourd'hui. Ensuite, le cycle de vie du moteur l'appelle pour le lanceur et Play.

*Écarté* : placer ce code dans les scripts des mondes. Le flow et les options doivent survivre au changement de monde.

### 2. Les écrans passent d'abord par une interface

Une interface interne de `P` porte seulement ce que les écrans utilisent : entrées, sons, mesure de texte, session, carrousel, saisie de texte, isolement des entrées, volumes, options, libellés de résolution. L'exécutable l'implémente, puis l'objet de jeu. Les écrans peuvent ainsi changer de projet sans changer de comportement et sans attendre le moteur.

### 3. Les validateurs ne bougent pas pendant les déplacements

Les types déplacés prennent un espace de noms de `P`. Dans `X`, des `global using` et des espaces de noms vides gardent les anciens `using` valides ; `X/LegacyNamespaceStubs.cs` fait déjà cela. Les validateurs, que G1 et G2 modifient, ne sont donc pas touchés. Ces espaces vides partent au lot E.

### 4. Un seul accès des composants au jeu en cours

Une fonction de `P` rend le jeu en cours pour un monde donné. Les cinq conversions de `World.Game` l'appellent. Son corps utilise `IRaceGameHost`, puis en plus l'objet du cycle de vie. En mode édition elle ne rend rien, comme aujourd'hui.

### 5. Données typées (ADR-0056)

Cinq documents sous `Content/Data/` :

| Document | Contenu |
|---|---|
| pistes | ordre, nom, nombre de tours entier, monde, temps de référence (joueur, millisecondes) |
| règles | durée du compte à rebours (3 s), durée du panneau de départ (0,85 s) |
| couleurs | les 11 couleurs, dans l'ordre |
| aide | les 4 sections de 2 lignes |
| voitures | profils complets, réglages des deux modes (fichiers que G1 crée à sa tâche 1.3) et entrées des barres de sélection |

- Les types de lecture n'emploient que des scalaires, des chaînes et des tableaux.
- Une seule fonction de `P` inscrit tous les schémas du jeu, créée par la tâche 2.1. Elle reçoit une petite interface interne d'inscription, car E2 n'existe pas encore à ce moment. Les hôtes à plugins l'appellent par `PluginContext.Assets` (E2) ; l'exécutable, le cuiseur et les bancs l'appellent directement. G2 y ajoute ses schémas. Chaque hôte l'appelle une fois ; un doublon reste une erreur.
- Les identifiants sont déduits du nom, comme ceux des autres assets générés.
- Les textes jamais affichés (résumé et surface de piste, résumé et couleur d'accent de voiture) ne sont pas repris. « 2 laps » devient `2`.
- La formule des barres de sélection reste du code.
- Un document absent, illisible ou d'un nombre d'éléments différent de celui des écrans (3 pistes, 11 couleurs, 4 sections de 2 lignes) donne une erreur qui nomme le fichier. Il n'y a pas de valeur de secours cachée.
- La preuve compare chaque valeur au code, flottants bit à bit, **avant** le retrait des tables.

`RaceFrontEndCatalog` reste le seul point de lecture, avec les mêmes membres utiles, mais lit les documents. Ses dix-huit autres lecteurs, dont six validateurs, gardent ainsi leurs appels, sauf s'ils lisent un membre retiré ou dont le type change.

*Écarté* : un JSON lu par le jeu. Ce serait un second format à côté de celui du moteur.
*Écarté* : basculer sans attendre `add-project-plugins`. Un rechargement des scripts échouerait, et tolérer un doublon dans le jeu est contraire à `openspec/config.yaml`.

### 6. Fichiers du joueur

Le dossier reste `%LOCALAPPDATA%/CasaEngine/RacingGameCasaEngine`. Le nom du projet est déjà `RacingGameCasaEngine` et ne doit pas changer. Le code de lecture et d'écriture est déplacé tel quel, lecture protégée comprise.

| Hôte | Lit | Écrit | Affichage |
|---|---|---|---|
| Lanceur | les deux fichiers | à la sortie d'Options | appliqué avant le premier monde |
| Play | les deux fichiers | jamais | taille, plein écran et VSync ignorés ; réglages du projet intacts |
| Banc | comme aujourd'hui | jamais | comme aujourd'hui |

Play n'écrit pas : un essai dans l'éditeur ne doit pas changer les réglages du joueur. Les volumes (`SoundEffect.MasterVolume`, `MediaPlayer.Volume`) sont globaux au processus ; E4 les rend à l'arrêt. E4 propose de passer aux bus de volume du moteur : ce n'est pas fait ici, car ce serait un changement de son que le banc ne mesure pas.

### 7. Le monde ouvert décide de la course

- Monde de course chargé sans demande du flow : la piste sélectionnée devient celle de ce monde, puis `RaceHud` s'ouvre.
- Monde du front-end sans demande : écran titre.
- Autre monde, comme `Editor.world` : ni écran, ni voiture, ni erreur.
- Monde de course absent des données : erreur au journal, pas de course.

Quand le flow a demandé le monde, rien ne change. « Back to main menu » charge le front-end dans Play aussi. « Exit » arrête la session de Play et jamais l'éditeur.

Une partie ne laisse rien dans la suivante. L'état vit dans l'objet de jeu ou dans le monde. Les champs statiques ne gardent que des caches de données immuables ; ceux de `LegacyCarVisualFactory.cs` (:43-49, 183, 398) sont revus à la tâche 4.6, ceux de `P/Track/` restent à G2.

### 8. Raccourcis selon l'hôte

F1, F2, F3 et F5 restent actifs dans le lanceur. Dans Play, F1 et F3 restent actifs. F5 appartient à l'éditeur, où il lance Play. F2 est inactif, car la capture lit l'image finale de la fenêtre, qui est ici celle de l'éditeur.

### 9. Projet et lanceur (ADR-0058)

`FirstWorldLoaded` passe de `Worlds/Editor.world` à `Worlds/FrontEnd.world`. Le lanceur et le jeu complet partent alors du front-end. L'éditeur l'ouvrira aussi à l'ouverture du projet (`GameEditor.cs:1580`) ; `Editor.world` reste disponible. `FirstScreenName` reste vide : le flow ouvre les écrans. Le titre de fenêtre, le redimensionnement, le curseur et le pas de temps fixe, écrits aujourd'hui par `RacingGameCasaEngineGame.Initialize` (:218-226), sont déjà dans le projet avec les mêmes valeurs.

Le lanceur prend `CasaEngine.Launcher <projet.json>`. `LegacySkyCube.fx` et `tahoma.ttf` font partie du contenu du moteur et devraient être dans sa sortie. **Non vérifié** : le lanceur n'a pas été construit ; la tâche 4.5 le contrôle en premier.

### 10. L'exécutable devient l'hôte du banc

Il démarre par le même fichier de projet et le même point d'entrée que le lanceur. Il garde les options d'automatisation, l'isolement des entrées, les règles de fenêtre, `--color-pipeline`, la capture en fin de `Draw` et les validateurs. Il référence déjà l'assembly du plugin : il doit utiliser cette copie et non en charger une seconde, sinon les types seraient en double. Le jeu est alors un plugin (la tâche 4.2 « Convertir RacingGame en plugin » de G2), et E2 prend la copie de l'hôte quand un exécutable référence déjà le module (son design, décision 5). Il reste jusqu'au bout le témoin de l'absence d'écart.

### 11. Besoins adressés au moteur

Le propriétaire de chaque contrat en choisit les noms. Leurs plans ont été lus pendant leur rédaction, le 2026-12-23. « Écart » marque un besoin que je n'y ai pas trouvé ; les autres y figurent.

**`add-game-lifecycle-and-full-play` :**

1. un objet de jeu créé par le plugin, conservé d'un monde à l'autre, démarré avant le premier monde, quand catalogue, contenu, carte graphique, entrées et son sont prêts ;
2. un moment entre la lecture des réglages du projet et le réglage de la fenêtre, hors éditeur seulement. **Écart**, non bloquant : sinon le jeu applique les réglages du joueur à son démarrage, avant le premier monde, et la fenêtre change de taille une fois ;
3. un appel à chaque monde chargé, au moment de l'actuel `WorldLoaded` : après `BeginPlay`, avant la première mise à jour du monde ;
4. un appel par image après la mise à jour du monde et avant le dessin ;
5. un appel d'arrêt, à la fermeture et à l'arrêt de Play ;
6. l'accès à cet objet depuis le monde d'un composant ;
7. le type d'hôte : autonome, Play du monde ouvert, Play du jeu complet ;
8. l'ajout ou le remplacement public d'un contrôleur de joueur ;
9. un pipeline et une couleur de fond pour les vues de jeu d'un monde, vues créées ensuite comprises, rendus au changement de monde et à l'arrêt, sans toucher aux vues de l'éditeur ;
10. la vue qui porte l'interface du jeu dans Play, et une vue hors écran sans interface pour le carrousel, qui a son propre monde (`CarSelectionCarousel.cs`) ;
11. une demande de sortie que l'hôte interprète ;
12. la remise à zéro des écrans à l'arrêt de Play ;
13. des demandes de taille et de plein écran sans effet dans Play, réglages du projet intacts ;
14. le partage du clavier entre l'éditeur et le jeu, dont F5 ;
15. un hôte qui référence déjà l'assembly du plugin suit le même chemin.

**`add-project-plugins` :**

1. inscription et retrait des schémas de données, documents en cache compris, hors de Play aussi, car l'éditeur lit déjà les couleurs en édition (`LegacyCarVisualFactory.cs:58`). Couvert par ses tâches 1.6, 1.7, 3.3 et 4.3 ;
2. aucun ancien contexte de scripts retenu par ces données ; l'effet du cache de `System.Text.Json` n'est **pas vérifié**, la tâche 1.6 d'E2 le mesure ;
3. un projet qui n'a que `GameplayDllName` se charge comme avant ;
4. un seul exemplaire de chaque type entre la partie jeu et la partie éditeur de RacingGame ;
5. un hôte peut fournir une assembly déjà chargée.

### 12. Partage des fichiers avec G1 et G2

| Propriétaire | Fichiers |
|---|---|
| `restore-original-speed-scale`, jusqu'à sa fusion | `RaceFrontEndCatalog.cs`, `CarPerformanceProfile.cs`, fichiers de réglage des voitures, `scripts/RgceDrivingBench/`, solveurs, `VehicleDynamicsComponent.cs`, `ChaseCameraRigComponent.cs`, `CarProfileAuditValidator.cs`, `CarTopSpeedAuditValidator.cs`, `ChaseViewCaptureValidator.cs` |
| `convert-tracks-to-splines` | `P/Track/`, composants de piste, de physique et de checkpoints, `RaceWorldTemplates.cs`, `RaceBootstrapAssets.cs`, `WorldWriter.cs`, `WorldVerifier.cs`, `TrackRuntimeSceneExporter.cs`, validateurs de piste et de vues de référence, `.world`, plugin d'éditeur |
| ce changement | `X/Program.cs`, `X/Screens`, `X/UI`, `X/Persistence`, `X/Worlds`, flow, coordinateur, binder, ciel, `RacingGameCasaEngineGame.cs`, `Plugin.cs`, `RaceGameMode.cs`, `RuntimeRaceSession.cs`, `Content/Data/`, `FirstWorldLoaded` |

- Après G1, ce changement prend `RaceFrontEndCatalog.cs`, les fichiers de réglage, les deux composants et le banc de conduite, qui lit les voitures et les tours et doit alors charger les documents.
- Les références aux `.Track` restent à G2. Après la tâche 3.4 « Retirer les `.Track` du contenu » de G2, ce changement reprend `RaceBootstrapAssets.cs` et désigne une piste par l'identifiant de sa donnée (tâche 3.5), comme G2 le demande.
- Fonction d'inscription des schémas : créée ici en 2.1 ; G2 y ajoute ses lignes, sans modifier les autres.
- Dans le JSON du projet, G2 possède la déclaration des plugins, ce changement `FirstWorldLoaded` et la déclaration de l'objet de jeu. La conversion du jeu en plugin est une seule tâche de G2, la tâche 4.2 « Convertir RacingGame en plugin » : manifeste, `GameplayDllName` vidé, sortie, exclusions de `RacingGameCasaEngine.csproj`. La tâche 5.1 l'attend ; les autres marchent avant comme après.
- Fichiers communs (`AssetInfos.json`, `RacingGame.slnx`, `Program.cs` et README du cuiseur, `generate_rgce_content_assets.py`, index des ADR, `HANDOVER.md`) : ajouts courts ; le second à fusionner se rebase et régénère.
- Le sous-module `CasaEngine` n'avance que dans trois tâches : P1 (E1 et tâche 1.6 d'E2) et P2 (E2 et E3 complets) à G2, P3 (E4) ici, tâche 4.0. P3 suit P2, car le même moteur contient les trois.

### 13. Preuve

Référence : `artifacts/original-race-camera/c5/` (76 images, export, audits des voitures, contrôle des menus). Après G1, la référence devient celle que l'auteur aura adoptée pour G1. Un lot ouvert avant cette fusion se rebase, puis se compare à la nouvelle. Les scripts sont `artifacts/engine-2a872be57/scripts/bench_runs.py` et `judge_full.py`, sous `D:/development/rgce-run.lock`. Le banc ne couvre ni le lanceur ni Play : ils ont des essais propres aux tâches 4.5 à 4.7.

## Risks / Trade-offs

- [Un service créé plus tôt ou plus tard change une image] → garder l'ordre des appels ; banc à chaque tâche qui touche au rendu.
- [Un nom de type déplacé existe déjà dans le moteur, MGUI ou l'éditeur] → `check_gameplay_type_names.py` à chaque tâche ; une recherche sur les noms actuels n'a rien trouvé.
- [L'éditeur garde un ancien plugin après rechargement] → besoin 2 adressé à `add-project-plugins` ; essai de rechargement en 3.3 et 4.6.
- [Les tampons du ciel ne sont pas libérés aujourd'hui (`LegacySkyCubeViewPipeline.cs`)] → l'arrêt de l'objet de jeu les libère, car Play recommence souvent dans un même processus.
- [Un flottant change en passant par le texte] → comparaison bit à bit et audits des voitures.
- [Le moteur livre un contrat différent du besoin] → tâche en ⚠️ et question, sans contournement dans le jeu.
- [Le lot A est séquentiel] → ses tâches touchent toutes `RacingGameCasaEngineGame.cs` ; les découper en parallèle créerait des conflits.

## Migration Plan

Chaque tâche laisse l'exécutable jouable. Le retrait du jeu dans l'exécutable vient en dernier, après l'acceptation du lanceur et de Play par l'auteur. Retour arrière : annuler le commit de la tâche ; aucun fichier du joueur ni monde n'est converti.

## Points ouverts

Aucun point propre à ce changement. G1 demande de décider ici si un tour doit finir à la ligne de départ. La consigne de ce changement le met hors périmètre. Recommandation : garder la règle actuelle et en faire, si l'auteur le veut, un changement séparé, car il modifie les courses et les temps, alors que celui-ci promet zéro écart.

L'ouverture du projet sur `FrontEnd.world` (décision 9) découle de la décision de l'auteur sur le lanceur et Play ; elle se corrige en une ligne si elle gêne.
