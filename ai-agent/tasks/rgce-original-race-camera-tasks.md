# Plan agent IA — La caméra de course de l'original

Plan d'exécution : la caméra de course du portage devient celle de l'original (champ de vision, plans de profondeur, caméra de poursuite, descente de départ, orbite d'arrivée), avec une capture nouvelle qui compare une vue de poursuite du portage à la même vue de l'original.
Demande de l'auteur du 2026-11-23 : « Oui, prépare le plan » (pour les plans de profondeur de la caméra de course), puis ses réponses aux questions du relevé (D1 à D4).
Les décisions D1 à D5 ci-dessous viennent de l'auteur : **ce plan les applique, il ne les rediscute pas**.

Ce fichier doit être mis à jour pendant le travail : l'icône au début de chaque tâche indique son statut courant.

## Objectif

En course, le portage voit la piste comme l'original :

1. la caméra de course a le champ vertical de l'original (π/2) et ses plans (0,5 et 1750) ;
2. la poursuite suit les formules de l'original (`RacingGameOriginal/Core/GameLogic/CarPhysics.cs:1164-1214`, `ChaseCamera.cs:232-268, 410-453`) : point visé, distance selon la vitesse, lissage, vecteur haut, distance de vue réglable au clavier, à la manette et à la molette ;
3. la descente de départ de l'original est jouée sur le compte à rebours de 3 s du portage ;
4. l'orbite de fin de course est celle de l'original (`Player.cs:112-118`) ;
5. une capture nouvelle, dans l'original et dans le portage, montre chaque piste par la caméra de poursuite, voiture posée et arrêtée, et mesure l'écart d'image et de pose entre les deux, avant et après le changement.

Ce que le plan ne livre pas est dans « Hors périmètre ».

## État vérifié du dépôt (2026-11-23)

Relevé en lecture seule par sept lecteurs indépendants (deux séries), faits décisifs relus par la session principale.

- **Dépôts.** Ce plan s'exécute dans l'arbre de travail `.claude/worktrees/rgce-original-race-camera`, branche `chantier/rgce-original-race-camera` créée sur `remaster` = `origin/remaster` = `cb078b6`. Le checkout principal est occupé par une autre session lancée par l'auteur (« Skybox seam artifacts », modifications du moteur non committées) : ce plan n'y touche pas. Dans l'arbre de travail, le sous-module du moteur n'est pas encore initialisé ; le pointeur de `cb078b6` est `abcb2942b` (= `origin/main` du moteur).
- **La caméra de course du portage** est le `PerspectiveCameraComponent` de l'entité `BootstrapCamera`, construit par `RaceWorldTemplates.CreateCameraEntity` (`RacingGame.Gameplay/Race/RaceWorldTemplates.cs:278-297`), qui sert aussi au front-end (`:121`, sans poursuite) et à la course (`:136`, avec `ChaseCameraRigComponent` et `DebugFreeCameraComponent`). Elle ne règle ni champ ni plans : les mondes portent `fieldOfView` 0,7853982 (π/4) et `viewport.min_depth`/`max_depth` à 0 (`Content/Worlds/Race/TrackBeginner.world:37-52`, de même `FrontEnd.world`, `TrackAdvanced.world`, `TrackExpert.world`) ; au chargement, le moteur garde le champ et remplace 0 et 0 par 1 et 1000 (`CasaEngine/CasaEngine/Framework/Scene/Entities/Components/CameraComponent.cs:98-122`, ADR-0153 du moteur).
- **L'original** : champ π/2 vertical, plans 0,5 et 1750, constants, une seule projection pour tout le jeu (`RacingGameOriginal/Core/Graphics/BaseGame.cs:46-48, 1213-1220`). Mêmes unités que le portage (`RacingGame.Gameplay/Track/RaceTrackSpace.cs:8`, `WorldScale = 1`, axes `(x, z, -y)`).
- **Ordre des plans** : sur une caméra pas encore dans un monde (0 et 0), `NearPlane = 0.5` d'abord donne 0,0011 (`CameraComponent.cs:56-65`, borne haute `max(0.0011, MaxDepth - 0.001)`) ; `FarPlane = 1750` puis `NearPlane = 0.5` donne 0,5 et 1750. Le champ est borné à [0,1 ; π - 0,1] (`PerspectiveCameraComponent.cs:28-36`).
- **Écriture des mondes** : `RgceAssetCooker --worlds` écrit la caméra dans son état avant initialisation (`scripts/RgceAssetCooker/WorldWriter.cs:255-286`) ; `--worlds --verify` compare `view_distance` et le viewport (plans compris) mais pas `fieldOfView` (`WorldVerifier.cs:363-367, 404-405`).
- **Ce que les plans changent dans le moteur** : le tri par frustum (`World.cs:965-966`) admet les entités jusqu'à 1750 ; la précision du tampon de profondeur (24 bits, projection standard) est environ deux fois plus grossière avec un plan proche de 0,5 (formule, non mesurée) ; les ombres (`ShadowPass.cs`), le SSAO, le ciel (`LegacySkyCubeViewPipeline`, choisi par `RacingGameCasaEngineGame.cs:380-388` quand le cube du ciel existe), FXAA, bloom et tonemap ne lisent pas les plans de la caméra. Le soleil procédural, sensible au plan lointain, n'est pas utilisé quand le cube existe.
- **La poursuite de l'original** (une seule caméra, le joueur) :
  - point visé `L = carPos + carUp * 2` (`CarPhysics.cs:125, 204-210`) ; vecteur haut `carUp`, le haut du repère de la piste sous la voiture, non lissé (`ChaseCamera.cs:426`) ;
  - distance `d = (4,25 + 9,75 * speed / maxSpeed) * viewDistance`, non bornée (`CarPhysics.cs:1176-1177`) ;
  - en course : consigne `P = carPos + carUp * 2 + carDir * d / 1,125 - carUp * 0,8` (`:1210-1214`) ; les deux setters gardent `L - P` et `UpdateViewMatrix` place l'œil en `L + (L - P)` (`ChaseCamera.cs:239, 266, 423`) : **l'œil réel est `carPos + carUp * 2,8 - carDir * d / 1,125`**, derrière la voiture ;
  - lissage du seul vecteur `L - œil`, par image : `0,9 * ancien + 0,1 * consigne` (`ChaseCamera.cs:418-420`) ; la translation de la voiture n'est pas lissée ;
  - `viewDistance` : 1,0 au démarrage du processus, bornée à [0,4 ; 1,8] hors compte à rebours (minimum seul pendant), changée par PageUp / bouton X (diminue) et PageDown / bouton Y (augmente) à 2 par seconde, et par la molette (`-= delta / 500`, delta en unités de `ScrollWheelValue`) (`CarPhysics.cs:593-608`, `Input.cs:916`) ; les frottements de rail la réduisent (`:966-976, 1038-1048`) ;
  - descente de départ (compte à rebours de 5000 ms, `BasePlayer.cs:107, 289-292`) : tant que `Z > 1500`, consigne `P = carPos + carUp * 2 + carDir * (d + 250 f) - carUp * (0,6 + 200 f)` avec `f = max(Z - 3000, 0) / 5000`, posée sans lissage tant que `Z - dt ≥ 3000`, lissée ensuite (`CarPhysics.cs:1178-1196`) ; à `Z = 5000` l'œil est à environ 82,6 m au-dessus et `d + 100` m derrière ;
  - fin de course : `œil = carPos + (0, -5, 20) + RotZ(t / 2593 ms) * (30, 0, 0)` dans le repère de l'original (Z en haut), visant `carPos` avec `carUp` (`Player.cs:112-118`) ; `t` est l'horloge totale du jeu ;
  - secousse de choc et rapprochement sur les rails : `ChaseCamera.cs:428-449`, `CarPhysics.cs:966-1067` (hors périmètre, D4).
- **La poursuite du portage** (`RacingGame.Gameplay/Components/ChaseCameraRigComponent.cs`) : œil `ancre - avant * (8,5 + 6 r) * zoom + haut * (3,2 + 1,1 r + (zoom - 1) * 1,35)`, visée `ancre + avant * (9 + 6,5 r) + haut * 0,45`, `r = CurrentSpeedMph / TargetTopSpeedMph` borné à [0 ; 1], position lissée à 6 par seconde, orientation à 7,5, zoom 0,55 à 1,85 (PageUp, PageDown, X, Y), orbite de fin à 15 m, 5,5 m de haut, un tour en 4,25 s (`:21-49, 124-161, 163-246`) ; ancre `RacingCarAnchorComponent` « ChaseCamera » (`RaceCarEntityExtensions.cs:54-57`) ; vitesse et vitesse cible dans `RaceCarStateComponent` (`:22, 24`) ; elle cède la place à la caméra libre de débogage (F1) et reprend en se recalant (`:85-97`). Compte à rebours de 3 s (`RaceGameMode.cs:29, 90-129`). Aucun test du portage ne couvre la caméra (pas de projet de test hors `CasaEngine/`).
- **Le portage n'utilise pas `RacingGame.Shared`** (`RacingGameCasaEngine.csproj:23-26`) : son `CarPhysics.cs`, qui porte aussi ces formules, n'est lu par rien.
- **Captures** :
  - l'original se construit par `dotnet build RacingGameOriginal/Desktop/RacingGame.csproj` (net10.0) et capture par `RacingGame.exe --capture-track-audit --seed 1 --size 1280x720 --out <dossier>` (`CaptureOptions.cs`) ; ses vues imposent la caméra (`TrackAuditCaptureScreen.cs:122-124`), tiennent le compte à rebours (`:235`, la caméra de l'original reste alors dans la branche de descente) et posent la voiture à chaque image (`:98-103, 396-400`) ; 8 images d'attente par vue (`:49`) ; une passe du 2026-11-17 a reproduit `artifacts/pbr-handover/s1c/ref` à l'octet (`docs/racinggame-3d-capture-bench-local-baseline.md`) ;
  - **aucune image de l'original ne montre la poursuite** : la comparaison demande une capture nouvelle des deux côtés ;
  - dans le portage, les vues de référence (`views-*`, `tunnel-*`) retirent la poursuite et imposent π/2, 0,5 et 1750 à chaque image (`ReferenceViewCaptureValidator.cs:223-228, 523-566`) : elles ne doivent pas changer ; les 27 poses de l'audit (`TrackMigrationCaptureValidator.cs:479-484`) prennent le champ et les plans de la caméra du monde ; `chase-road-only` de l'audit (`:146-157`) et les écrans `race-hud`, `pause`, `race-finished` de la capture d'interface (`UiScreenCaptureValidator.cs:214-262`) gardent la poursuite : tous changeront ; le carrousel a sa propre caméra (π/2, 0,5, 1750), inchangée ;
  - aucun moyen de poser la voiture ailleurs qu'au départ n'a été trouvé dans le portage ;
  - référence actuelle du banc : `artifacts/render-reunion/r5/` (adoptée par l'auteur le 2026-11-22), juge `artifacts/render-on-engine-f1676/judge.py` (images, export, audits de voitures) ; mesure contre l'original : `artifacts/render-reunion/scripts/measure_base.py` (écart moyen par canal contre `-nopost` et `-full`). Les dix écrans de `ui` s'appellent `ui-splash`, `ui-main-menu`, `ui-highscores`, `ui-options`, `ui-help`, `ui-car-selection`, `ui-track-selection`, `ui-race-hud`, `ui-pause`, `ui-race-finished` (`r5/ref/ui-a/`).
  - **Ces scripts et ces références ne vivent que dans le checkout principal** : `parity_runs.py` (`artifacts/engine-simple-cameras/`, lignes 19-24), `runref.sh` (`artifacts/pbr-handover/s22/scripts/`, ligne 5 : `cd D:/development/repo/RacingGame`), `parity.py` (ligne 18) et `judge.py` (lignes 17-19) visent le checkout principal ; l'arbre de travail n'a pas de dossier `artifacts/`.
- **Poser la voiture de l'original ailleurs qu'au départ** (relecture du plan) : `Track.UpdateCarTrackPosition` ne cherche qu'à 100 points du segment courant et sort sans rien écrire au-delà (`RacingGameOriginal/Core/Tracks/Track.cs:1455-1490`) ; `CarPhysics.Update` reconstruit ensuite `carUp` et `carDir` à partir du segment courant (`CarPhysics.cs:777-780, 837-846`) avant d'appeler `UpdateCarMatrixAndCamera` (`:863`). Une voiture posée à 20 % garde donc le repère d'un mauvais segment si le segment n'est pas posé avec elle. Et quand `ZoomInTime <= 0`, `Player.Update` teste la chute et l'arrivée (`Player.cs:108-117, 176-208`) : une voiture posée loin de son plan de sol déclenche la fin de partie et l'orbite, qui remplace la poursuite.
- **ADR du jeu** : la dernière est 0046 ; 0047 est libre sur toutes les branches (`git ls-tree` de chaque référence).

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | **Périmètre : plans, champ et poursuite** (réponse de l'auteur du 2026-11-23) : π/2, 0,5, 1750, la poursuite de l'original, et une capture de poursuite ajoutée des deux côtés pour juger. |
| D2 | **Descente de départ : reprise sur 3 s** : les formules de l'original, son temps `Z` (5000 → 0 ms) rapporté au compte à rebours du portage ; le compte à rebours ne change pas. |
| D3 | **Fin de course : l'orbite de l'original** (30 m, 20 m de haut, un tour en 2593 × 2π ms ≈ 16,3 s). |
| D4 | **Chocs laissés pour plus tard** : ni secousse ni rapprochement sur les rails dans ce plan ; point ouvert O1. |
| D5 | **Mesurer, puis décider** : aucun seuil n'autorise l'agent à admettre un écart d'image ; les images qui changent sont mesurées et montrées, et l'auteur adopte ou non la nouvelle référence du banc (porte de T3.2). |

## Points que l'approbation du plan valide

| Réf | Point |
|---|---|
| P1 | **Arbre de travail** : tout le travail se fait dans `.claude/worktrees/rgce-original-race-camera` (branche `chantier/rgce-original-race-camera`), jamais dans le checkout principal. Le sous-module y est initialisé hors ligne (`git -c protocol.file.allow=always -c url.D:/development/repo/RacingGame/CasaEngine.insteadOf=<url de .gitmodules> submodule update --init`, une règle par sous-module, récursif pour `MGUI` et `NvgSharp`), sans écrire dans `.git/config`. Le dossier de build de l'arbre reçoit, s'ils manquent, les contenus générés copiés du dossier de build du checkout principal (mémoire du 2026-10-15) ; avant chaque série de lancements, les 18 shaders sont comparés à `artifacts/render-reunion/r5/shaders.sha256` et les autres fichiers générés (polices, icônes) à ceux du dossier de build du checkout principal, par empreinte. **Le banc est copié dans l'arbre** : `parity_runs.py`, `runref.sh`, `parity.py` et un juge sont copiés sous `artifacts/original-race-camera/scripts/` de l'arbre, leur racine changée pour l'arbre ; les seuls chemins vers le checkout principal qu'ils gardent sont des entrées lues seulement : `artifacts/render-reunion/r5/`, `artifacts/pbr-handover/s1c/ref/`, `artifacts/pbr-handover/s3/ref-tunnel/`. Rien n'est écrit dans le checkout principal. L'arbre est retiré à la clôture seulement sur demande de l'auteur. |
| P2 | **Champ et plans** posés dans `RaceWorldTemplates.CreateCameraEntity`, donc pour la course **et le front-end** (même constructeur ; le monde du front-end ne dessine rien en 3D) : `FieldOfView = MathHelper.PiOver2`, puis `FarPlane = 1750f`, puis `NearPlane = 0.5f` (cet ordre, voir « État vérifié »). Les quatre mondes sont recuits. |
| P3 | **Lissage par image → par seconde** : l'original lisse de 0,9 par image. Le portage lisse le vecteur `L - œil` avec `k = 60 · ln(1/0,9) ≈ 6,3216` par seconde (`facteur = exp(-k · dt)`), identique à 60 images par seconde et indépendant de la cadence. Même règle pour la phase lissée de la descente. |
| P4 | **Correspondance des grandeurs** : `carPos` et `carUp` de l'original = la position et le haut (`Up`) de la racine de la voiture du portage ; `carDir` = son avant ; `speed / maxSpeed` = `CurrentSpeedMph / TargetTopSpeedMph` de `RaceCarStateComponent`, **avec son signe** (l'original ne borne pas ; si la vitesse du portage n'a pas de signe, c'est noté). La porte numérique de T2.1 ne prouve que les formules, **à repère de voiture donné** (la voiture du portage y est posée sur le repère de l'original). La correspondance des repères est mesurée à part en T0.2 : la racine de la voiture du portage, au repos sur la grille avant toute pose, comparée au repère de départ de l'original ; au-delà de 1 cm ou de 1 mrad, ⚠️ avec le décalage mesuré, et le choix (racine physique ou point de piste) revient à l'auteur. |
| P5 | **Distance de vue** : `viewDistance` remplace le zoom actuel, 1,0 à la création de la poursuite (l'original la garde d'une course à l'autre dans le même processus : le portage la garde dans le composant, qui est recréé à chaque monde ; écart noté), mêmes touches et même vitesse que l'original, bornes [0,4 ; 1,8] hors compte à rebours. La molette n'est reprise que si l'entrée que lisent les composants du jeu expose son delta ; sinon elle est notée en point ouvert, sans modifier le moteur. |
| P6 | **Descente sur 3 s** : `Z = 5000 · R / 3` où `R = CountdownSecondsRemaining` ; mêmes branches que l'original (descente tant que `Z > 1500`, posée sans lissage tant que `Z ≥ 3000`, lissée ensuite, poursuite normale en dessous de 1500). |
| P7 | **Orbite de fin** : formule de l'original convertie par `(x, z, -y)` : `œil = carPos + (0, 20, 5) + rotation autour de l'axe Y du monde de (30, 0, 0)`, visée `carPos`, haut `carUp`. L'angle part de 0 à l'arrivée et avance de `1/2593` radian par milliseconde (l'original prend l'horloge totale du jeu, donc un angle de départ quelconque) ; sous la capture d'interface (`PinScreenAnimations`), l'angle reste 0. |
| P8 | **Caméra libre de débogage** inchangée ; à son relâchement, la poursuite se recale sans lissage, comme aujourd'hui. |
| P9 | **Original modifié pour la capture seulement** : une option `--chase-views`, lue seulement avec `--capture-track-audit` (comme `--tunnel-views`), et un accesseur interne du temps de descente (`ZoomInTime`) et de la distance de vue. Le jeu lancé sans `--capture-track-audit` ne passe par aucun code nouveau ; la capture existante reste identique à l'octet à `artifacts/pbr-handover/s1c/ref` (porte de T0.1). |
| P10 | **Le portage gagne de quoi poser sa voiture** pour la capture : une capacité d'automatisation (dans `RacingGameCasaEngine/Bootstrap/` ou `RacingGame.Gameplay`), qui tient le compte à rebours à une valeur donnée et pose la voiture à une transformation donnée à chaque mise à jour, vitesse nulle. Si la physique du véhicule ne se laisse pas poser sans changer le moteur, T0.2 passe en ⚠️ (R2) avec ce qui a été essayé. |
| P11 | **ADR-0047** (`Proposed`) : la caméra de course du portage suit l'original (D1 à D4, P2 à P7). |
| P12 | **Sorties non versionnées** sous `artifacts/original-race-camera/` de l'arbre de travail (scripts de mesure, captures, rapports), dossier ignoré par git. |
| P13 | **Retour en arrière** : tout est sur la branche de chantier, que rien n'oblige à fusionner ; rien n'est poussé ni avancé (`remaster`, `main` du moteur) sans demande de l'auteur. |

> Note du 2026-12-23 sur P4 : la vitesse du portage n'a pas de signe, ce que l'exécution n'avait pas noté. En marche arrière, la caméra garde désormais sa distance d'arrêt, sur décision de l'auteur (ADR-0052).

## Règles d'exécution pour l'agent

- **Une seule tâche à la fois**, icône `🚧` avant, `✅`/`🧪`/`⚠️` après, note de validation sous la tâche, **un commit par tâche** qui inclut ce fichier. Message en anglais, `type(area): summary`, par fichier et `git commit -F`, commande commençant par `cd D:/development/repo/RacingGame/.claude/worktrees/rgce-original-race-camera`.
- **Ne jamais pousser.** `git add` fichier par fichier ; jamais `.serena/`, `.codegraph/`, `log.txt`. Aucune commande git dans le checkout principal ni dans `CasaEngine/MGUI`, `CasaEngine/NvgSharp` ; aucun commit dans le moteur, sauf celui de T2.3a (décision de l'auteur du 2026-11-30, O6), sur sa branche du sous-module de ce worktree.
- **R1 — Un lancement à la fois.** Jeu, original, éditeur, tests du moteur : sous le verrou `D:/development/rgce-run.lock` (création exclusive, relecture une seconde après, suppression seulement s'il porte encore notre ligne), jamais pendant un build, après un build à jour ; au moins 60 secondes de verrou libre entre deux séries. Le jeu lit son contenu dans le dossier de build : tout lancement suit `dotnet build RacingGame.slnx` fait après le dernier changement du code ou de `Content`. Le verrou d'une autre session n'est ni volé ni supprimé.
- **R2 — Défaut du moteur.** Un comportement du moteur en cause (exception, défaut de la caméra, physique qu'on ne peut poser) : ⚠️ Blocked, constat et reproduction dans « Points ouverts », arrêt. Aucun contournement dans le jeu, aucun commit dans le moteur.
- **R3 — Régression de ce qui ne doit pas changer.** Commande : `python -B artifacts/original-race-camera/scripts/r3_check.py <tranche>` (écrite en T0.0), qui rend `PASS` ou `FAIL` sur exactement ce sous-ensemble, contre `r5` : les PNG de `views-linear`, `views-legacy`, `tunnel-linear`, `tunnel-legacy` (`-a` et `-b` identiques à l'octet entre eux et à `r5/ref/<genre>-a`) ; les sept écrans `ui-splash`, `ui-main-menu`, `ui-highscores`, `ui-options`, `ui-help`, `ui-car-selection`, `ui-track-selection` (même règle) ; les mesures de scène des vues ; l'export de scène (identique à `r5/export/scene.json` hors la ligne `GeneratedAtUtc`) ; les deux audits de voitures (identiques à ceux de `r5` hors la ligne `Generated:`) ; `smoke` et `profile` en `exit 0` ; et, pour toutes les passes, aucune ligne `[Warning]`/`[Error]` absente du journal de référence. Après T1.1, T2.3 et en T2.4, elle doit rendre `PASS`. À partir de T2.3b, la référence de R3 est `r5f` (le même sous-ensemble rendu par T1.1 sur le moteur corrigé de T2.3a, O6) au lieu de `r5`. Une différence là est un défaut de ce plan : ⚠️, pas une image à adopter.
- **R4 — Images qui changent.** `audit` (30 images) et les écrans `ui-race-hud`, `ui-pause`, `ui-race-finished` changent : ils sont mesurés contre `r5/ref`, montrés à l'auteur, et ne deviennent la référence qu'après sa décision (D5, T3.2). **Ils doivent rester reproductibles** : à chaque banc après T2.2, leurs passes `-a` et `-b` sont identiques à l'octet ; sinon ⚠️, rien n'est adopté, et aucun instant de capture n'est changé sans décision de l'auteur (la poursuite de `chase-road-only` est prise vers 2,25 s, pendant la descente de D2).
- **R5 — Réglages de l'utilisateur** : `front-end-options.json` (SHA-1 `84abb0c0a6bf4d495295b61a6c7e1a43b5040301`) et `display-settings.json` (SHA-1 `18eafcb4c8df587195def3f11aead8a887090e1a`) vérifiés avant et après chaque série de lancements, jamais modifiés.
- **R6 — Mondes.** Jamais de retouche à la main : `RgceAssetCooker --worlds`, `python scripts/generate_rgce_content_assets.py`, `--worlds --verify` ; l'outil n'est jamais lancé sans option ; `dotnet build scripts/RgceAssetCooker/RgceAssetCooker.csproj` avant tout appel qui suit un changement de `RacingGame.Gameplay`.
- **Ne rien inventer.** Toute formule vient du code de l'original cité ; toute API du code lu. Information manquante : ⚠️, question dans « Points ouverts », arrêt.
- **Langue** : ce plan en français ; code, commentaires, commits, README, ADR en anglais. Fins de ligne préservées. Python avec `-B` (et `-I` sans `numpy`).
- Sous-agents : rôles nommés seulement ; relecture du plan par `plan-verifier` avant approbation ; vérification de clôture par un `verifier` frais (T3.3).

## Légende des statuts

- ⏳ Todo · 🚧 In progress · 🧪 Needs testing · ✅ Done · ⚠️ Blocked

## Critères d'acceptation

| Réf | Critère | Preuve |
|---|---|---|
| E0 | L'arbre de travail construit le jeu et rejoue le banc à l'identique de `r5` avant tout changement. | T0.0 : juge complet (les six genres, export, audits) `PASS` contre `r5`. |
| E1 | L'original capture, de façon reproductible, chaque piste par sa propre caméra de poursuite (départ, secteurs 20, 50 et 80 %, deux instants de la descente), avec la pose de la caméra et le repère de voiture qu'elle a utilisé ; chaque œil est celui de la formule de l'original sur ce repère ; sa capture existante reste identique à l'octet. | T0.1 : deux passes identiques à l'octet ; contrôle de formule à 1 mm sur toutes les vues ; passe sans `--chase-views` égale à `s1c/ref`. |
| E2 | Le portage capture les mêmes vues par sa caméra de course, de façon reproductible ; l'écart à l'original de l'état de départ est mesuré (image et pose), ainsi que l'écart entre la racine de sa voiture au repos et le repère de départ de l'original. | T0.2 : deux passes identiques ; rapport de base. |
| E3 | La caméra de course a π/2, 0,5 et 1750 ; ce qui ne doit pas changer n'a pas changé. | T1.1 : mondes recuits, `--worlds --verify` à 0, `r3_check.py` `PASS`. |
| E4 | À repère de voiture donné, la poursuite, la descente et l'orbite suivent les formules de l'original : sur les vues de poursuite et de descente, la pose de la caméra du portage est celle de l'original à 5 mm et 1 milliradian près ; l'orbite de fin, à 5 mm de la formule ; l'écart d'image diminue par rapport à E2 sur chaque piste. | T2.1, T2.2, T2.3 : portes numériques ; T2.4 : rapport. |
| E5 | `r3_check.py` `PASS` ; les images qui changent sont reproductibles (`-a` = `-b`), mesurées, et l'auteur a décidé. | T2.4, T3.2. |
| E6 | Documents et ADR-0047 ; vérification indépendante **CONFIRMED**. | T3.1, T3.3. |

---

## Phase 0 — L'arbre, le banc, et les deux captures de poursuite, avant tout changement

### ✅ T0.0 — L'arbre de travail et son banc (E0)

- Objectif : construire et rejouer dans l'arbre de travail, et prouver qu'il rend `r5` à l'identique avant tout changement.
- Fichiers : ce plan ; hors version, sous `artifacts/original-race-camera/scripts/` : copies adaptées de `parity_runs.py`, `runref.sh`, `parity.py`, un juge complet `judge_full.py` (les six genres, export, audits, contre `r5`, comme `artifacts/render-on-engine-f1676/judge.py`) et `r3_check.py` (sous-ensemble de R3).
- Étapes :
  1. Initialiser le sous-module hors ligne (P1) ; vérifier que `CasaEngine` est à `abcb2942b` et que `MGUI` et `NvgSharp` sont aux pointeurs de ce commit.
  2. `dotnet build RacingGame.slnx`, `dotnet build scripts/RgceAssetCooker/RgceAssetCooker.csproj`, `dotnet build RacingGameOriginal/Desktop/RacingGame.csproj` : 0 erreur ; compléter les contenus générés manquants du dossier de build, puis les comparer (P1).
  3. Contrôles de l'outil (`--worlds --verify`, `--verify`, `--check`, catalogue, noms de types) à 0 ; `--worlds` n'écrit aucun fichier.
  4. Écrire les scripts copiés ; `rg` sur eux : aucun chemin vers le checkout principal hors les trois entrées lues de P1.
  5. Sous le verrou : banc complet de l'arbre (tranche `base`) ; `judge_full.py base` et `r3_check.py base`.
- Validation : les builds à 0 ; `judge_full.py base` `PASS` (les 76 images, export, audits identiques à `r5`) ; `r3_check.py base` `PASS`.
- Commit : `docs(ai-agent): record the bench of the race camera worktree`

> Approbation de l'auteur (2026-11-23) : « Approuvé AUTO ».
>
> Validation (2026-11-23), sorties dans `artifacts/original-race-camera/t00/` et `artifacts/original-race-camera/base/` :
> - **Sous-module** initialisé hors ligne depuis le checkout principal (P1), sans écrire dans `.git/config` : `CasaEngine` à **`1dc1d3ca0`** (et non `abcb2942b` comme l'écrivait « État vérifié » : `cb078b6` pointe ce commit, qui est `origin/main` du moteur et ne diffère de `abcb2942b` que par trois fichiers de documents), `MGUI` `2f9773d05`, `NvgSharp` `9c0da031d`.
> - **Builds** : `RacingGame.slnx`, l'outil et l'original (`RacingGameOriginal/Desktop/RacingGame.csproj`), 0 erreur. **Contenus générés** : rien ne manquait dans le dossier de build de l'arbre (789 fichiers, la même liste que le checkout principal) ; les 18 shaders ont les empreintes de `r5/shaders.sha256` ; polices et icônes identiques au checkout principal ; 26 fichiers de `Content` ne diffèrent que par leurs fins de ligne (CRLF dans l'arbre).
> - **Outil** : `--worlds` 0 fichier écrit, 6 inchangés ; `--worlds --verify`, `--verify`, `--check`, catalogue, noms de types à 0. Remarque : `generate_rgce_content_assets.py` réécrit 22 `.sound` en LF, que la copie de l'arbre tient en CRLF ; aucune différence de contenu (`git diff` vide) ; ils sont remis par `git checkout` après chaque passage du générateur.
> - **Banc copié** : `bench_runs.py`, `benchlib.py`, `judge_full.py`, `r3_check.py`, `check_original_chase.py` sous `artifacts/original-race-camera/scripts/` ; leurs seuls chemins vers le checkout principal sont les entrées lues `artifacts/pbr-handover/s1c/ref/views.json`, `artifacts/pbr-handover/s3/ref-tunnel/views.json` et `artifacts/render-reunion/r5/`.
> - **Banc de base** (tranche `base`, 17 lancements sous le verrou, tous `exit 0` et 0 `[Warning]`/`[Error]`, réglages de l'utilisateur intacts) : `judge_full.py base` **PASS** (76 images, export, audits identiques à `r5`) ; `r3_check.py base` **PASS**.
> - **E0 est tenu.**

### ✅ T0.1 — L'original capture sa poursuite (E1)

- Objectif : une capture de référence de la poursuite de l'original.
- Fichiers : `RacingGameOriginal/Core/Helpers/CaptureOptions.cs` (option `--chase-views`), `RacingGameOriginal/Core/GameScreens/TrackAuditCaptureScreen.cs` (les vues de poursuite), `RacingGameOriginal/Core/GameLogic/BasePlayer.cs`, `CarPhysics.cs` (accesseurs internes : temps de descente, distance de vue, segment et pourcentage de piste, et le repère `carPos`/`carUp`/`carDir`/`speed` qu'a reçu le dernier `UpdateCarMatrixAndCamera` ; garde de l'étape 2 bis) et `ChaseCamera.cs` (remise à 0 du délai de secousse, statique), ce plan.
- Étapes :
  1. Vues par piste : `chase-start` (voiture au départ), `chase-sector-20`, `chase-sector-50`, `chase-sector-80` (voiture aux points de piste que `BuildViews` utilise pour les secteurs, posée avec leur direction et leur haut), voiture dessinée, vitesse 0, `viewDistance = 1`, délai de secousse remis à 0 ; puis `zoom-5000` et `zoom-4000` au départ.
  2. **Pose de la voiture** : à chaque mise à jour, la voiture est posée comme aujourd'hui (`PinCar`) **et son segment et son pourcentage de piste sont posés sur l'indice du point de la vue** (pourcentage 0), pour que `UpdateCarTrackPosition` parte du bon segment et que `carUp`/`carDir` soient reconstruits à partir du bon repère de piste.
  2 bis. **Pas de pas de gravité sous `--chase-views`** : dans une image, `CarPhysics.Update` appelle `UpdateCarMatrixAndCamera` avec la voiture posée, puis `ApplyGravity` déplace `carPos.Z` (`CarPhysics.cs:863-867, 1093-1131`, au plus `9,81 · dt`, donc selon la durée de l'image), et c'est seulement ensuite que `ChaseCamera.UpdateViewMatrix` place l'œil à partir de `LookAtPos = carPos + carUp · 2` (`ChaseCamera.cs:412-426, 474-482`). Sous `--chase-views` seulement, la ligne `carPos.Z += distFromGround` (et le recalage des boucles qui suit) n'est pas appliquée : le point visé de la caméra est alors celui de la voiture posée, le même à chaque image et à chaque passe. Sans l'option, rien ne change.
  3. **Temps de descente tenu** (le compte à rebours reste tenu par `HoldCountdown`) : à **1000 ms** pour les vues de poursuite, ce qui donne la branche de poursuite normale (`ZoomInTime ≤ 1500`) tout en restant hors des tests de chute et d'arrivée de `Player.Update`, qui demandent `ZoomInTime ≤ 0` ; à 5000 et 4000 ms pour les vues de descente (branche posée sans lissage). La caméra de l'original n'est pas remplacée : la vue rendue est la sienne.
  4. Attente de 200 images par vue de poursuite (le lissage de 0,9 par image laisse alors moins de 1e-9 de l'écart initial), 8 pour les vues de descente ; variantes `full` et `nopost` comme les vues existantes.
  5. `views.json` porte en plus, pour chaque vue, relevés à l'image de capture : la pose de la caméra (œil, avant, haut, lus dans l'inverse de `BaseGame.ViewMatrix`), **le repère de voiture qu'a reçu `UpdateCarMatrixAndCamera`** (`carPos`, `carUp`, `carDir`, `speed`, `maxSpeed`, `viewDistance`, `ZoomInTime`), et `isGameOver`.
  6. Sous le verrou, deux passes `--capture-track-audit --chase-views --seed 1 --size 1280x720 --out artifacts/original-race-camera/orig-chase-{a,b}` ; une passe sans `--chase-views` vers `artifacts/original-race-camera/orig-views`.
- Validation : 36 PNG par passe (3 pistes × 6 vues × 2 variantes) ; les deux passes identiques à l'octet (PNG et `views.json`) ; la passe sans l'option identique à l'octet à `artifacts/pbr-handover/s1c/ref` (30 PNG, `views.json`, `scene.json`) ; `isGameOver` faux sur toutes les vues ; **sur chaque vue, l'œil relevé égale la formule de l'original calculée hors du jeu sur le repère relevé, à 1 mm** : `carPos + carUp · 2,8 − carDir · d / 1,125` pour les vues de poursuite, `carPos + carUp · (2,6 + 200 f) − carDir · (d + 250 f)` avec `f = (Z − 3000) / 5000` pour `zoom-5000` et `zoom-4000` ; `carPos` relevé égale la position de la vue et le `LookAtPos` qu'a utilisé `UpdateViewMatrix` moins `carUp · 2` (relevé aussi), à 1 mm.
- Commit : `feat(original): capture the race through the chase camera`

> Validation (2026-11-23), sorties dans `artifacts/original-race-camera/orig-chase-{a,b}/`, `orig-views/` et `*-stdout.txt` :
> - Code : option `--chase-views` (exclusive de `--tunnel-views`), accesseurs internes du temps de descente, de la distance de vue et du segment de piste, relevé du repère de voiture dans `UpdateCarMatrixAndCamera` et du point visé dans `UpdateViewMatrix`, pas de gravité et remise à 0 de la secousse sous l'option seulement ; vues `chase-start`, `chase-sector-20/50/80` (temps de descente tenu à 1000 ms, segment posé avec la voiture : pour un secteur `p`, `(int)(p · n) % n` et le pourcentage que calcule `Track.GetTrackPositionMatrix`), `zoom-5000`, `zoom-4000` ; 200 images d'attente pour les vues de poursuite, 8 pour la descente. Build de l'original à 0 erreur.
> - Deux passes sous le verrou (17 s chacune) : **36 PNG chacune, identiques à l'octet entre elles, `views.json` compris**.
> - `check_original_chase.py` : **18 vues sur 18** ; l'œil relevé égale la formule sur le repère relevé à 0,34 mm au plus (0,15 mm en général), le point visé à 0,11 mm, la voiture relevée est la voiture posée (0 m), `gameOver` faux partout ; `d = 4,25` (vitesse 0, distance de vue 1).
> - Passe sans `--chase-views` : **identique à l'octet à `artifacts/pbr-handover/s1c/ref`** (30 PNG, `views.json`, `scene.json`).
> - Regardé à l'œil : `Beginner-chase-sector-20-nopost.png` montre la voiture de dos, la route et le décor au loin ; l'original dessine son halo de soleil (lens flare), que le portage n'a pas (reporté par l'auteur) : il pèsera dans l'écart d'image de toutes les vues où le soleil est dans le champ.
> - **E1 est tenu.**

### ✅ T0.2 — Le portage capture les mêmes vues (E2)

- Objectif : la même capture dans le portage, dans l'état actuel de sa caméra, et la mesure de base.
- Fichiers : nouveau validateur `RacingGameCasaEngine/Bootstrap/ChaseViewCaptureValidator.cs`, `RacingGameCasaEngine/Program.cs` et `RacingGameCasaEngineGame.cs` (option `--capture-chase-views <views.json> --chase-capture-out <dossier>`, exclusive des autres modes d'automatisation), la capacité de pose de P10, ce plan ; script de mesure `artifacts/original-race-camera/scripts/measure_chase.py` (hors version).
- Étapes :
  1. Le validateur lit le `views.json` de T0.1. Avant toute pose, au chargement de chaque piste, il relève la racine de la voiture au repos sur la grille (position, haut, avant) après 1 s de temps de jeu, compte à rebours tenu.
  2. Pour chaque vue : pose la voiture sur la conversion (`ReferenceTrackSpace.ToRaceWorld` pour le point, conversion de direction pour les vecteurs) **du repère relevé à l'étape 5 de T0.1** (`carPos`, `carUp`, `carDir`), tient le compte à rebours (à 0 pour les vues de poursuite, à `3 · Z / 5000` s pour les vues de descente), laisse la poursuite active (caméra libre éteinte), attend 5 s de temps de jeu, capture l'image et écrit dans un `poses.json` la pose de la caméra et le repère de la voiture, convertis dans le repère de l'original.
  3. Build du jeu à 0 erreur ; sous le verrou, deux passes `linear` et une passe `legacy`.
  4. `measure_chase.py` : par vue, écart moyen par canal contre `-nopost` et `-full` de l'original (définition de `measure_base.py`), écart de pose (distance des yeux en mètres, angle entre les avants et entre les hauts en milliradians) ; table par piste et totale ; et, par piste, l'écart entre la racine au repos de l'étape 1 et le repère de `chase-start` de l'original (distance, angle des hauts, angle des avants).
- Validation : 18 PNG par passe ; les deux passes `linear` identiques à l'octet ; rapport `artifacts/original-race-camera/base/report.md`. Les écarts de pose de base sont attendus grands (champ de 45°, autre poursuite) : ils servent de point de départ, pas de critère. **Écart de la racine au repos au-delà de 1 cm ou de 1 mrad sur une piste : ⚠️ (P4).** Si la voiture ne se laisse pas poser : ⚠️ (P10).
- Commit : `feat(racing-casa): capture the race through the chase camera`

> **Pause du 2026-11-23 (P4, O4), levée le même jour** : l'auteur répond « Garder la voiture du jeu et note le probleme d'orientation de la voiture pour plus tard ». La poursuite suivra la racine de la voiture du portage (P4 tel quel) ; l'orientation de la voiture devient le point ouvert O5. **E2 est tenu.**
>
> Validation (2026-11-23), sorties dans `artifacts/original-race-camera/base-chase-{a,b,legacy}/` et `base-measure/report.md` :
> - Code : `ChaseViewCaptureValidator.cs` (option `--capture-chase-views <views.json> --chase-capture-out <dossier>`, exclusive des autres modes), `RaceGameMode.CountdownHoldSeconds` (automatisation seulement, remis à zéro par `Configure`) et `RaceGameMode.CountdownStartSeconds`. La voiture est posée par sa racine à chaque mise à jour ; tant que le compte à rebours dure, la physique du véhicule ne la déplace pas (`VehicleDynamicsComponent.cs:96-101`, l'entrée est coupée). Le compte à rebours est tenu à `3 · Z / 5000` s : **0,6 s pour les vues de poursuite** (l'étape 2 disait 0 : à 0 la voiture redevient pilotable ; 0,6 s est le pendant exact des 1000 ms tenues dans l'original), 3,0 et 2,4 s pour la descente. Build à 0 erreur.
> - Trois passes sous le verrou (121 s chacune), `exit 0`, 0 `[Warning]`/`[Error]`, réglages intacts : **les deux passes `linear` identiques à l'octet** (18 PNG et `poses.json`). La voiture posée est le repère de l'original à 0,04 mm et 0,07 mrad près sur toutes les vues.
> - Mesure de base (`base-measure/report.md`) : écart d'image moyen 51,8 (`nopost`) et 59,8 (`full`) ; poursuite au départ : œil à 5,24 m de celui de l'original ; secteurs : avants jusqu'à 2,8 rad d'écart, car la poursuite actuelle suit l'avant de déplacement de la physique (`VehicleDynamics.Telemetry.MovementForward`), resté celui du départ quand la voiture est posée ; descente : 123,5 et 59,5 m (la poursuite actuelle n'en a pas). Ce sont des points de départ, pas des critères.
> - **Arrêt P4.** Racine de la voiture au repos sur la grille contre le repère de départ de la caméra de l'original : **position identique (0,0000 m), orientation à 13,4 / 6,6 / 11,0 mrad** (Beginner / Advanced / Expert), au-delà du seuil de 1 mrad. Origine relevée : au départ, la direction et le haut du point de piste ne sont pas orthogonaux ; le portage garde la direction et recalcule le haut (`RaceTrackLayout.CreatePlayerStartPose`, `RaceTrackLayout.cs:321-367`), l'original garde le haut et recalcule la direction (`CarPhysics.cs:845-846`). Question O4.

---

## Phase 1 — Champ et plans

### ✅ T1.1 — π/2, 0,5 et 1750 (E3)

- Objectif : la caméra de course a la projection de l'original.
- Fichiers : `RacingGame.Gameplay/Race/RaceWorldTemplates.cs` (P2), les quatre mondes recuits, `Content/AssetInfos.json` s'il change, ce plan.
- Étapes : le changement de P2 ; builds du jeu et de l'outil ; `--worlds` (quatre mondes écrits : `fieldOfView` 1,5707964, `min_depth` 0,5, `max_depth` 1750, `view_distance` 1749,5), catalogue, `--worlds --verify`, `--verify`, `--check`, noms de types ; `git diff` des mondes : seul le nœud de caméra change ; build du jeu ; la capture de poursuite de T0.2 et le banc complet de l'arbre (tranche `t11`) sous le verrou.
- Validation : contrôles de l'outil à 0 ; `r3_check.py t11` `PASS` ; écart de pose et d'image de la poursuite mesuré (attendu : seul le cadrage change, la pose reste celle de la poursuite actuelle) ; images `audit` et écrans de course mesurés contre `r5/ref` (R4), sans adoption, et leurs passes `-a` et `-b` comparées.
- Commit : `feat(racing-casa): give the race camera the projection of the original`

> Validation (2026-11-23), sorties dans `artifacts/original-race-camera/t11/`, `t11-runs.txt`, `t11-chase-a/`, `t11-measure/` :
> - `CreateCameraEntity` : `FieldOfView = MathHelper.PiOver2`, puis `FarPlane = 1750`, puis `NearPlane = 0.5`. Builds du jeu et de l'outil à 0 erreur.
> - `--worlds` : **4 fichiers écrits** (`FrontEnd.world` et les trois courses), 2 inchangés ; dans chacun, 4 lignes du nœud de caméra et rien d'autre : `view_distance` 0 → 1749,5, `min_depth` 0 → 0,5, `max_depth` 0 → 1750, `fieldOfView` 0,7853982 → 1,5707964. `--worlds --verify`, `--verify`, `--check`, catalogue, noms de types à 0.
> - Banc complet de l'arbre (tranche `t11`, 17 lancements, tous `exit 0`, 0 `[Warning]`/`[Error]`, réglages intacts) : **`r3_check.py t11` PASS** (vues, tunnels, sept écrans sans course, mesures de scène, export, audits de voitures, journaux identiques à `r5`). `judge_full.py t11` échoue sur ce que R4 attend et seulement là : `ui-race-hud`, `ui-pause`, `ui-race-finished` et les 30 images `audit` diffèrent de `r5`, chacune identique entre `-a` et `-b` (`t11/diff_vs_r5.md` : 95 à 99 % des pixels changent, le cadrage étant deux fois plus large).
> - Regardé à l'œil : `ui-race-hud.png` montre la poursuite actuelle avec le champ de 90° ; montagnes et bâtiments au loin, rien de coupé ni de scintillant.
> - Capture de poursuite (une passe `linear`) : écart d'image moyen 55,2 contre 51,8 en T0.2 ; la pose ne change pas (même poursuite), seul le cadrage s'élargit autour d'un œil encore placé pour 45°. Attendu tant que la poursuite n'est pas reprise (T2.1).
> - **E3 est tenu.**

---

## Phase 2 — La poursuite de l'original

### ✅ T2.1 — La poursuite normale (E4)

- Objectif : `ChaseCameraRigComponent` suit la poursuite de l'original en course.
- Fichiers : `RacingGame.Gameplay/Components/ChaseCameraRigComponent.cs`, `RaceWorldTemplates.cs` si une propriété sérialisée change (mondes recuits alors), ce plan.
- Étapes : œil = `L + V`, `L = carPos + carUp * 2`, `V` lissé (P3) vers `carUp * 0,8 - carDir * d / 1,125`, `d` de l'original (P4), haut `carUp` non lissé ; distance de vue (P5) ; recalage sans lissage à la première image et après la caméra libre (P8) ; les propriétés de l'ancienne poursuite qui ne servent plus sont retirées.
- Validation : build à 0 ; contrôles de l'outil à 0 ; capture de poursuite (vues `chase-*`) : **pour chaque piste et chaque vue, distance des yeux ≤ 5 mm, angles entre avants et entre hauts ≤ 1 mrad** par rapport à `views.json` de T0.1 ; deux passes identiques.
- Commit : `feat(racing-casa): follow the car with the chase camera of the original`

> Validation (2026-11-23), sorties dans `artifacts/original-race-camera/t21/`, `t21-chase-{a,b,legacy}/`, `t21-measure/report.md` :
> - **Écart au déroulé** : `ChaseCameraRigComponent.cs` est réécrit d'un bloc, poursuite normale, descente (T2.2) et orbite de fin (T2.3) ensemble ; ce commit les porte toutes les trois, T2.2 et T2.3 ne portent que leurs contrôles. L'ancienne poursuite (distances, zoom, lissages, orbite de 15 m) disparaît ; ses propriétés publiques n'étaient pas sérialisées : `--worlds` écrit 0 fichier.
> - Poursuite : point visé `racine + haut · 2`, vecteur de visée lissé à `60 · ln(1/0,9)` par seconde (P3) vers `haut · 0,8 − avant · d / 1,125`, haut de la racine non lissé, `d` de l'original avec la vitesse signée (P4), distance de vue de l'original (PageUp/PageDown, X/Y à 2 par seconde, molette `delta / 500` par `InputComponent.MouseManager.WheelDelta`, bornes 0,4 à 1,8 après le compte à rebours, minimum seul pendant ; P5). La caméra libre de débogage est inchangée et la poursuite se recale sans lissage à son relâchement (P8).
> - **Rectification du 2026-12-23** : la vitesse utilisée n'était pas signée ; voir la note sur P4 et l'ADR-0052.
> - **Précision de la capture** : la première passe montrait 0,05 à 0,07 mrad d'écart sur la voiture posée, que le bras de 123 m de la descente portait à 9 mm ; la cause était le passage des directions comme différence de deux points convertis, à 1000 m de l'origine. `ReferenceTrackSpace` gagne `DirectionToRaceWorld` et `DirectionToLegacy` (conversion de vecteur), que le validateur de T0.2 utilise désormais.
> - Builds du jeu et de l'outil à 0 erreur ; contrôles de l'outil à 0.
> - **Porte numérique, vues de poursuite (12)** : œil à **3,2 mm au plus** de celui de l'original (0,4 mm hors `Advanced-chase-sector-50`), avants et hauts à **0,16 mrad au plus**. Les 3,2 mm viennent de l'original : là, la direction de sa voiture a une longueur de 0,99917, car son repère n'est pas orthonormé (O5) ; sur le repère orthonormé, l'œil du portage est celui de la formule à 0,1 mm sur les 18 vues.
> - Deux passes `linear` identiques à l'octet ; une passe `legacy`. Écart d'image moyen des vues de poursuite : **22,9** (`nopost`) contre 53,6 en T0.2 et 57,6 en T1.1.
> - **E4 tenu pour la poursuite normale.**

### ✅ T2.2 — La descente de départ sur 3 s (E4)

- Objectif : la descente de l'original pendant le compte à rebours du portage (D2, P6).
- Fichiers : `ChaseCameraRigComponent.cs`, ce plan.
- Validation : vues `zoom-5000` et `zoom-4000` : même porte numérique qu'en T2.1 ; à la lecture du code, la poursuite normale reprend à `R ≤ 0,9 s` ; banc de l'arbre (tranche `t22`) : `audit` et `ui` `-a` identiques à `-b` (R4), sinon ⚠️.
- Commit : `feat(racing-casa): bring the chase camera down at the start as the original does`

> Validation (2026-11-23), sur le code de T2.1 (la descente y est écrite) ; sorties `t21-chase-{a,b}/`, `t21-measure/report.md`, banc `t24` :
> - Temps de descente `Z = 5000 · R / 3` ; descente tant que `Z > 1500`, posée sans lissage tant que `Z − dZ ≥ 3000` (`dZ` : le pas de l'image en ms de l'original), lissée ensuite ; poursuite normale à `R ≤ 0,9 s` (lu dans le code).
> - **Vues `zoom-5000` et `zoom-4000`** : angles à 0,043 mrad au plus ; œil à 1,1 à 2,4 mm sur Advanced, mais **9,5 et 4,9 mm sur Beginner, 6,2 et 3,3 mm sur Expert**, au-delà des 5 mm de la porte pour deux vues. Cause mesurée : la direction de la voiture de l'original n'a pas une longueur de 1 au départ de ces pistes (0,99991 et 0,99994, son repère n'étant pas orthonormé, O5), et le bras de la descente est de 104 m ; recalculée sur le repère orthonormé, la formule de l'original donne l'œil du portage à 0,1 mm près sur les 18 vues. L'écart tient donc au repère de la voiture, que l'auteur a choisi de garder (O4), et non aux formules ; il est noté en O5.
> - Banc `t24` : `audit` et `ui` identiques entre `-a` et `-b` (R4 : reproductibles avec la descente).
> - Écart d'image moyen des vues de descente : **7,8** contre 48,2 en T0.2.

### ✅ T2.3 — L'orbite de fin de l'original (E4)

- Objectif : l'orbite de fin (D3, P7).
- Fichiers : `ChaseCameraRigComponent.cs` ; `RacingGameCasaEngine/Bootstrap/UiScreenCaptureValidator.cs`, qui écrit au journal, au moment de la capture `race-finished`, une ligne d'information avec la position, le haut et l'avant de la racine de la voiture et l'œil, l'avant et le haut de la caméra (niveau `Info` : la règle des journaux ne regarde que `[Warning]` et `[Error]`) ; ce plan.
- Validation : build à 0 ; l'original n'a pas de capture de fin : à partir de cette ligne du `run.log` de la passe `ui`, l'œil d'orbite à l'angle 0 est comparé, à 5 mm près, à la formule de `Player.cs:115-117` convertie par `(x, z, −y)` et calculée hors du jeu sur la position de la voiture relevée ; la visée est `carPos` et le haut `carUp` à 1 mrad ; `r3_check.py` `PASS` ; écran `ui-race-finished` mesuré (R4), `-a` identique à `-b`.
- Commit : `feat(racing-casa): orbit the car at the finish as the original does`

> **En pause (2026-11-23) : R3 échoue (O6) ; reprise après T2.3a et T2.3b (décision de l'auteur du 2026-11-30 : « Corriger le moteur »).** Cause cherchée le 2026-11-30 : la passe d'ombre du moteur échantillonne le masque alpha avec un sampler hérité, et les premiers dessins des palmiers laissent une trace invisible depuis OpenGL ; correction candidate essayée, voir O6.
>
> Validation (2026-11-23), banc `t24` (code de T2.1, plus la ligne de journal de `UiScreenCaptureValidator`) :
> - **Orbite** : `check_finish_orbit.py` sur la ligne `[Capture] race-finished pose` de `ui-a` et `ui-b` : œil à 0,004 mm de la formule de `Player.cs:115-117` convertie, avant à 0,0002 mrad, haut à 0 : **PASS**.
> - `ui` et `audit` : `-a` identique à `-b` ; 3 écrans de course et 30 images d'audit changent (`t24/diff_vs_r5.md`).
> - **`r3_check.py t24` : FAIL.** 14 des 15 vues de référence diffèrent de `r5`, en `linear` comme en `legacy` (les tunnels, les écrans sans course, l'export, les audits de voitures et les journaux sont identiques). Les différences sont **toutes sur les palmiers** : feuilles et ombres des feuilles, 0,02 à 2,8 % des pixels d'une image, écart jusqu'à 223 sur un canal ; la silhouette des feuilles proches change (`t24/palm-r5-left-t24-right.png`, `t24/diff-*.png`). Reproductible (`-a` = `-b`). En T1.1, avec l'ancienne poursuite et le même champ et les mêmes plans, R3 passait : la différence vient de la nouvelle poursuite, qui n'agit sur ces vues que pendant la première seconde de la course, avant que la capture de référence ne la retire (`ReferenceViewCaptureValidator.cs:220-228`) ; pendant ce temps, la caméra est 80 m au-dessus de la piste (la descente). Ce qui garde la trace de ce passage n'est pas trouvé : pas d'animation de vent, placement des palmiers à graine fixe, matériaux des palmiers en `AlphaTest` opaques. Question O6.

> **Reprise (2026-11-30), après T2.3a et T2.3b**, banc complet `t25` (`t25-runs.txt`) sur `5505fe4` et le moteur `61b7a99b7` : build à 0 ; toutes les passes `exit 0`, aucune ligne `[Warning]`/`[Error]`.
> - **`r3_check.py t25` contre `r5f` : PASS** (`t25/r3_check_r5f.txt`) : vues de référence et tunnels (`linear`, `legacy`), sept écrans sans course, mesures de scène, export, audits de voitures, `smoke`, `profile`, journaux.
> - **Orbite** : `check_finish_orbit.py` sur `ui-a` et `ui-b` : œil à 0,004 mm, avant à 0,0002 mrad, haut à 0 : PASS.
> - `ui` 10/10 et `audit` 30/30 : `-a` identique à `-b`. Contre `r5f` (T1.1 sur le même moteur), seules changent les images qui dépendent de la caméra de course : `ui-race-hud`, `ui-pause`, `ui-race-finished` et les trois `audit-*-chase-road-only` ; les 27 autres images d'audit sont identiques (avec le moteur non corrigé, `t24`, les 30 changeaient).

### ✅ T2.3a — Moteur : la passe d'ombre échantillonne le masque alpha avec le sampler du matériau (O6)

- Objectif : `ShadowPass.DrawShadowCaster` fixe l'unité 0 au sampler du matériau quand il lie un masque alpha, comme `SceneDepthPass` (`item.CompiledMaterial?.SamplerState ?? item.Material.SamplerState ?? SamplerState.AnisotropicClamp`), au lieu d'hériter du sampler laissé par le dessin précédent ; le garde d'état de la passe remet l'unité 0 après.
- Où : sous-module `CasaEngine` de ce worktree, branche du moteur `chantier/shadow-mask-sampler` créée depuis `1dc1d3ca0` (`origin/main` du moteur) ; jamais `main`, jamais poussée.
- Fichiers (moteur) : `CasaEngine/Framework/Rendering/Draw/ShadowPass.cs` ; `CasaEngine.Tests/Rendering/ShadowMaskTests.cs` (test du source, sur le modèle de ceux qui y sont).
- Validation : build à 0 ; tests du moteur `Rendering` sous le verrou (R1) ; la preuve de comportement est celle du banc de T2.3b et T2.3.
- Commits : moteur `fix(rendering): sample the shadow alpha mask with the material's sampler` ; jeu `chore(casaengine): sample the shadow alpha mask with the material's sampler` (pointeur du sous-module et ce plan).

> Validation (2026-11-30) : commit du moteur `61b7a99b7` sur `chantier/shadow-mask-sampler` (depuis `1dc1d3ca0`), deux fichiers ; build à 0 ; tests du moteur `CasaEngine.Tests.Rendering` sous le verrou : 1394 réussis, 0 échec, 0 ignoré (`artifacts/original-race-camera/t23a-engine-tests.log`) ; le nouveau test `ShadowPass_ReadsTheMaskThroughTheMaterialSampler_LikeTheSceneDepthPass` en fait partie. Le comportement est prouvé au banc en T2.3b et T2.3.

### ✅ T2.3b — Nouvelle référence de R3 : `r5f`

- Objectif : la référence de R3 sur le moteur corrigé, rendue par l'état de T1.1 (`dac0270`, ancienne poursuite, champ et plans de l'original).
- Étapes : `git checkout --detach dac0270` dans ce worktree (le sous-module reste sur le commit de T2.3a) ; build ; banc complet `r5f` ; retour sur la branche ; build. `benchlib.py` lit sa référence dans `RGCE_R3_REF` (par défaut `r5`).
- Validation : `r5f` `-a` identique à `-b` ; écart de `r5f` à `r5` mesuré et décrit : seulement les bords d'ombres de masques alpha (sinon ⚠️) ; les journaux sans nouvelle ligne `[Warning]`/`[Error]`.
- Commit : `docs(ai-agent): record the R3 reference on the fixed shadow pass`

> Validation (2026-11-30), banc complet `artifacts/original-race-camera/r5f/` (`r5f-runs.txt`), rendu par `dac0270` (T1.1) sur le moteur `61b7a99b7` ; build à 0 ; toutes les passes `exit 0`, aucune ligne `[Warning]`/`[Error]` ; réglages de l'utilisateur inchangés ; puis retour sur la branche (`1299ce4`) et build à 0.
> - `-a` identique à `-b` pour toutes les images (`views-*` 15/15, `tunnel-*` 3/3, `ui` 10/10, `audit` 30/30).
> - Contre `r5` (`r5f/r3_vs_r5.txt`) : seules les vues de référence changent, 5 sur 15, en `linear` et en `legacy` (`Advanced-overview`, `Advanced-start`, `Beginner-sector-20`, `Expert-sector-20`, `Expert-sector-50` : de 3 pixels à 3,0 % d'une image, écart jusqu'à 80) ; tunnels, sept écrans sans course, mesures de scène, export, audits de voitures, `smoke`, `profile` et journaux : identiques.
> - Effet de la correction seule (`r5f` contre `t11`, même jeu, moteur non corrigé) : ces 5 vues, et 2 images d'audit sur 30 (`audit-Advanced-start-full` 1110 pixels, `audit-Advanced-terrain-overview` 135 pixels) ; `ui` et tunnels identiques. Les changements sont aux bords des ombres de feuilles de palmiers au sol (`exp57/diff-*.png`).
> - `benchlib.py` prend sa référence dans `RGCE_R3_REF` ; R3 se lance désormais avec `RGCE_R3_REF=D:/development/repo/RacingGame/.claude/worktrees/rgce-original-race-camera/artifacts/original-race-camera/r5f`.

### ✅ T2.4 — Mesure de l'état final (E4, E5)

- Objectif : le rapport complet, avant la décision de l'auteur.
- Fichiers : ce plan ; `artifacts/original-race-camera/final/report.md` et une planche (original, état de départ, état final) par piste pour `chase-start` et un secteur.
- Étapes : build ; banc complet de l'arbre (tranche `t24`), `r3_check.py t24` ; capture de poursuite `linear` deux fois et `legacy` une fois ; `measure_chase.py` ; écart de chaque image qui change contre `r5/ref` (nombre de pixels, écart moyen, plus grand écart) et comparaison `-a` contre `-b` de `audit` et `ui` ; regarder chaque image `ui-race-hud`, `ui-pause`, `ui-race-finished` et les trois `chase-road-only` à l'œil, et au moins une pose d'audit par piste ; rien au-delà de 1000 unités ne doit avoir disparu ni rien d'anormal apparu au loin (scintillement de profondeur).
- Validation : `r3_check.py t24` `PASS` ; `audit` et `ui` : 0 PNG différent entre `-a` et `-b` (sinon ⚠️, R4) ; écart d'image de la poursuite plus petit qu'en T0.2 sur chaque piste, porte de pose tenue sur toutes les vues ; rapport écrit. **Arrêt pour la décision de l'auteur** (T3.2).
- Commit : `docs(ai-agent): record the measure of the race camera of the original`

> Validation (2026-11-30), rapport `artifacts/original-race-camera/final/report.md`, sur `4a33bcd` et le moteur `61b7a99b7` :
> - Banc `t25` (fait en reprise de T2.3, même code) : `r3_check.py t25` contre `r5f` **PASS** ; `ui` et `audit` : `-a` identique à `-b` (10/10, 30/30) ; contre `r5f`, seules changent `ui-race-hud`, `ui-pause`, `ui-race-finished` et les trois `audit-*-chase-road-only` (`final/diff_vs_r5f.md` ; contre `r5`, `final/diff_vs_r5.md`).
> - Capture de poursuite `final-chase-a` et `-b` (`linear`, identiques, 18/18) et `final-chase-legacy` (`exit 0`) ; `measure_chase.py` (`final/chase-measure.md`) : écart d'image `nopost` 17,96 / 15,88 / 19,72 (Beginner / Advanced / Expert) contre 49,50 / 56,00 / 49,89 en T0.2, **plus petit sur chaque piste** ; pose : angles à 0,16 mrad au plus, œil à 3,2 mm au plus sur les vues de poursuite ; sur les vues de descente, 9,5 mm (Beginner) et 6,2 mm (Expert), la même cause qu'en T2.2 (direction de l'original non unitaire, O5).
> - Planches par piste (`final/board-*.jpg` : original, T0.2, état final, pour `chase-start` et `chase-sector-50`) et planche des écrans de course (`final/sheet-race-screens.jpg`) regardées : cadrage de l'original, rien ne manque au loin, pas de scintillement de profondeur visible sur ces images fixes.
> - **Arrêt pour la décision de l'auteur (T3.2).**

---

## Phase 3 — Décision, documents, clôture

### ✅ T3.1 — Documents et ADR (E6)

- Fichiers : `docs/decisions/0047-…md` (`Proposed`) et son index ; `RacingGameCasaEngine/Assets/README.md` (caméra d'un monde de course) ; `ai-agent/HANDOVER.md` ; `ai-agent/README.md` ; ce plan.
- Commit : `docs(adr): record the race camera of the original`, puis `docs(racing-casa): describe the race camera of the original`

> Fait le 2026-11-30 : ADR-0047 (`Proposed`) et son index (`64fb864`) ; `RacingGameCasaEngine/Assets/README.md` (caméra d'un monde de course, dépendance au moteur `61b7a99b7`), `ai-agent/HANDOVER.md` (§20), `ai-agent/README.md`, ce plan.

### ✅ T3.2 — Décision de l'auteur sur la référence du banc

- Question posée avec le rapport de T2.4 : adopter les images de T2.4 comme nouvelle référence du banc pour `audit` et `ui` (`views-*`, `tunnel-*` restent ceux de `r5f`, la référence de R3 après T2.3b). Réponse écrite ici ; si oui, la référence est copiée sous `artifacts/original-race-camera/c1/ref` et `judge.py` reçoit sa nouvelle racine (hors version).
- Commit : `docs(ai-agent): record the bench reference of the race camera of the original`

> **Réponse de l'auteur (2026-11-30) : « Oui, adopter ».** La référence du banc est `artifacts/original-race-camera/c1/` (hors version, `c1/README.txt`) : `views-*` et `tunnel-*` de `r5f` (T1.1 sur le moteur `61b7a99b7`) ; `ui`, `audit`, `smoke`, `profile`, export et audits de voitures de `t25` (`5505fe4` sur le moteur `61b7a99b7`). `benchlib.py` et `diff_vs_r5.py` la prennent par défaut (`RGCE_R3_REF` en choisit une autre) ; `judge_full.py t25` contre `c1` : PASS. Le juge du checkout principal (`artifacts/render-on-engine-f1676/judge.py`, référence `r5`) n'est pas touché, ce checkout étant utilisé par une autre session : `c1` y sera copié et sa référence changée à la clôture ou à la fusion (T3.3b) ; `c1` ne vit que dans ce worktree d'ici là.

### ✅ T3.3 — Vérification indépendante (E6)

- `verifier` frais sur E1 à E5 ; rejoue ce qu'il juge utile sous le verrou ; ses témoins prouvent que les portes peuvent échouer.
- Commit : `docs(ai-agent): record the closing verification of the race camera of the original`

> Vérification du 2026-11-30 par un `verifier` frais, sur `a2767db` et le moteur `61b7a99b7` : **CONFIRMED** pour E0 à E6.
> - Il a rejoué les contrôles en lecture seule : `judge_full.py base` contre `r5`, `check_original_chase.py`, `measure_chase.py` (base et final, identiques aux rapports), `check_finish_orbit.py`, `r3_check.py t25` contre `r5f` (PASS), `judge_full.py t25` contre `c1` (PASS).
> - Témoin que la porte peut échouer : `r3_check.py t25` contre `r5` échoue sur les 5 vues que change la correction du moteur.
> - Contrôles indépendants : il a recalculé la formule de l'original, et vérifié que `r5f` vient bien de `dac0270` par son contenu.
> - Il a relu le code contre l'original (`CarPhysics.cs`, `ChaseCamera.cs`, `Player.cs`, `BaseGame.cs`) et la correction du moteur : la garde d'état remet le sampler 0, et le test échoue sur `1dc1d3ca0`.
> - Il n'a lancé ni jeu, ni build, ni test du moteur. Les réglages de l'utilisateur sont inchangés.
>
> Constats et suite donnée :
> - **F1 (P3)** : sur les vues de descente, E4 n'est pas tenu au pied de la lettre (œil à 9,49 mm sur Beginner et 6,21 mm sur Expert, porte de 5 mm), alors que T2.2 et T2.4 sont ✅. L'écart est écrit partout, mais l'auteur ne l'a pas admis explicitement : O4 portait sur l'orientation, pas sur la longueur de la direction. Le vérificateur a recalculé la formule de l'original avec sa direction ramenée à une longueur de 1 : le portage la suit alors à 0,15 mm sur les 18 vues, donc tout l'écart vient de `|dir| ≠ 1`. **Laissé à l'auteur** (question de T3.3b).
> - **F2 (P3)** : la phrase de l'ADR-0047 « seuls les écrans de course et les images d'audit de poursuite changent » ne vaut que contre `r5f`. Contre `r5`, les 30 images d'audit changent par la projection de T1.1, et 5 vues par la correction du moteur ; `final/report.md` le dit justement. **Reporté** : à préciser quand l'auteur validera l'ADR (encore `Proposed`).
> - **F3 (P4)** : dans la source de l'ADR-0047, O4, O5 et O6 sont aux lignes 341 à 343 de ce plan, pas 339 à 341. **Reporté**, avec F2.
> - **A1 (P4)** : entre les tests du moteur de T2.3a et le banc `r5f`, le verrou n'est resté libre que 17 s, contre 60 s exigées par R1. Sans effet sur les résultats (`-a` = `-b` partout). **Noté.**

### ✅ T3.3b — Clôture

- Aucun verrou ni processus de cette session ; `git status` propre ; état final dans `ai-agent/README.md` et `HANDOVER.md` ; question à l'auteur : avancer `remaster` et pousser.
- Commit : `docs(ai-agent): close the race camera of the original plan`

> Clôture du 2026-11-30 :
> - Aucun verrou (`D:/development/rgce-run.lock` absent) ni jeu lancé par cette session. Les processus `dotnet.exe` restants sont des serveurs de build, laissés tels quels.
> - `git status` propre hors `artifacts/` (ignoré). Sous-module à `61b7a99b7`, propre. Réglages de l'utilisateur aux empreintes attendues.
> - **Rien n'est poussé ni avancé.** `remaster` (`cb078b6`) est un ancêtre de la branche du chantier.
> - Questions à l'auteur :
>   - avancer `main` du moteur à `61b7a99b7` (branche `chantier/shadow-mask-sampler`, partie de `origin/main` `1dc1d3ca0`), puis `remaster` à la tête de cette branche, et pousser les deux ;
>   - admettre ou non l'écart de F1 (vues de descente au-delà de 5 mm) ;
>   - quand copier `c1` dans `artifacts/` du checkout principal et y changer la référence de `judge.py` (ce checkout est utilisé par une autre session) ;
>   - retirer ou garder le worktree.

---

## Suite du 2026-11-30 : fusion d'`origin/main` du moteur, avant de pousser

Demande de l'auteur : « Oui, avancer et pousser ». L'avance rapide était impossible : `origin/main` du moteur avait reçu 63 commits après `1dc1d3ca0`, et son dernier commit est `756c50a09`. Sur une nouvelle demande de l'auteur (« Fusionner puis pousser »), la fusion a été faite, à condition de s'arrêter avant de pousser si des images changent.

- **Moteur.** Le commit `160c8566c`, sur `chantier/shadow-mask-sampler`, fusionne `origin/main` `756c50a09` sans conflit. Il ne diffère d'`origin/main` que par la correction `61b7a99b7`.
  - Shaders régénérés depuis les sources : 18 shaders. Trois diffèrent de `r5`, `IblConvolution`, `LitPbr` et `skinEffect`, dont les sources ont changé en amont. Leurs empreintes sont dans `artifacts/original-race-camera/m1/shaders.sha256`, et le banc les lit dans `RGCE_SHADERS_REF`.
  - Builds à 0. Outil de cuisson : `--worlds --verify`, `--verify` et `--check` à 0 ; générateur `--check` à 0.
  - Tests du moteur sous le verrou : 9100 réussis, 0 échec, 0 ignoré.
- **Jeu.** Le commit `3654299` pointe sur `160c8566c`.
- **Banc complet `m1`** (`m1-runs.txt`) : toutes les passes `exit 0`, aucune ligne `[Warning]`/`[Error]`, `-a` identique à `-b` partout. Export, audits de voitures, `smoke` et `profile` identiques à `c1`.
- **Les images changent contre `c1`** (`m1/judge_c1.txt`) : toutes les vues de référence et tous les tunnels, `ui-car-selection` et les trois écrans de course, 27 images d'audit sur 30.
  - L'écart est infime : 469 pixels sur les 15 vues `linear`, presque tous d'un niveau. Deux pixels dépassent 3 niveaux (jusqu'à 30, `Beginner-sector-20`).
  - Ailleurs : 9048 pixels sur les vues `legacy` (2 niveaux au plus) et 2242 sur les audits, dont 4 pixels au-delà de 3 niveaux (jusqu'à 24, `audit-Expert-sector-80`).
  - Images de différence : `m1/diff-*.png`.
  - Cause en amont : `LitPbr.fx` échantillonne l'irradiance en ramenant les bords des faces du cube aux centres des texels extérieurs (`IrradianceSampleDirection`, « seamless IBL »).
- **Arrêt pour la décision de l'auteur** : adopter `m1` comme nouvelle référence du banc, puis avancer `main` du moteur à `160c8566c` et `remaster` à la tête de cette branche, et pousser ; ou ne pas pousser.
- **Réponse de l'auteur (2026-11-30) : « Adopter et pousser ».** La référence du banc devient `artifacts/original-race-camera/c2/` (hors version, `c2/README.txt`), copie de `m1` avec ses 18 empreintes de shaders. Elle remplace `c1`. `benchlib.py`, `diff_vs_r5.py` et `bench_runs.py` la prennent par défaut ; `judge_full.py m1` contre `c2` : PASS. Ensuite, `main` du moteur avance à `160c8566c`, `remaster` à la tête de `chantier/rgce-original-race-camera`, et les deux sont poussés par `artifacts/push-main-remaster.ps1`.

## Relectures du plan

- **2026-11-23, première relecture (`plan-verifier`) : REVISE**, six points, tous repris : (1) la voiture de l'original posée aux secteurs garde un segment de piste périmé, et le temps de descente à 0 ouvre les tests de chute et d'arrivée → T0.1 pose le segment avec la voiture, tient le temps de descente à 1000 ms, relève le repère de voiture réellement utilisé et contrôle la formule sur chaque vue ; (2) le banc ne visait que le checkout principal → banc copié dans l'arbre (P1), passe de base T0.0 ; (3) aucun outil ne prouvait R3 → `r3_check.py`, sous-ensemble nommé ; (4) T2.3 n'avait pas de pose de fin → ligne de journal de `UiScreenCaptureValidator` ; (5) la porte de T2.1 ne pouvait pas juger la correspondance des repères → P4 et E4 restreints « à repère donné », mesure de la racine au repos en T0.2 avec arrêt ; (6) les images à adopter pouvaient cesser d'être reproductibles → `-a` = `-b` exigé pour `audit` et `ui` (R4).
- **2026-11-23, seconde relecture (`plan-verifier` frais) : REVISE**, un point nouveau, repris : dans l'original, le pas de gravité déplace la voiture entre le calcul de la consigne et celui de l'œil, d'une quantité qui dépend de la durée de l'image ; le repère relevé n'aurait donc pas été celui de la caméra, ni stable d'une passe à l'autre → étape 2 bis de T0.1 (pas de pas de gravité sous `--chase-views`), contrôle du point visé relevé. Les six points de la première relecture y sont jugés repris (le temps de descente tenu à 1000 ms est confirmé).
- **2026-11-23, relecture de clôture (`plan-verifier` frais) : READY.**

## Hors périmètre

- **Les effets de choc** (secousse, rapprochement sur les rails) : D4, point ouvert O1.
- **La caméra du menu de l'original** (voiture qui rejoue la meilleure course derrière les menus, `UIRenderer.cs:461-494`) : le front-end du portage ne dessine pas de 3D.
- **La distance de dessin des objets de l'original** (`Model.MaxViewDistance`, 200 × échelle, réduite selon la cadence, désactivée en capture) : le portage dessine tout ce que le frustum admet ; point ouvert O2.
- La vitesse de la voiture dans la capture : toutes les vues de poursuite sont prises à l'arrêt ; la distance selon la vitesse n'est jugée que sur le code (point ouvert O3).
- Le push, l'avance de `remaster`, et toute modification du moteur.

## Points ouverts

| Réf | Point | Tâche |
|---|---|---|
| O1 | Effets de choc de l'original (`ChaseCamera.cs:428-449`, `CarPhysics.cs:966-1067`) : à faire quand on saura ce que la physique du portage expose des contacts avec les rails (D4). | — |
| O2 | Distance de dessin des objets de l'original (`Model.cs:375-430`, `BaseGame.cs:1421-1453`) : non reprise ; les images de l'original prises en capture la désactivent aussi (`RacingGameManager.cs:336-340`). | — |
| O3 | La poursuite en mouvement n'a pas d'image de référence : seule la formule de la distance selon la vitesse est relue. | — |
| O4 | **Clos le 2026-11-23 : la poursuite suit la voiture du portage** (réponse de l'auteur : « Garder la voiture du jeu et note le probleme d'orientation de la voiture pour plus tard » ; suite en O5). Question posée : repère de la voiture : au départ, le portage et l'original orthogonalisent le repère du point de piste différemment (le portage garde la direction, l'original le haut), d'où 6,6 à 13,4 mrad entre la racine de la voiture du portage et le repère que suit la caméra de l'original ; la position est la même. En course, la poursuite reprise suivrait la racine du portage, donc une caméra inclinée de 0,77° au plus par rapport à l'original à ces endroits (environ 6 cm à l'œil). Choix : **garder la racine du portage** (P4 tel quel ; l'écart est noté et l'orientation de la voiture reste un sujet à part) ou **arrêter pour reprendre d'abord le repère de la voiture de l'original** (chantier à part : change la pose de la voiture et des images). | T0.2 |
| O6 | **Clos le 2026-11-30 : l'auteur choisit « Corriger le moteur » (T2.3a, puis la référence `r5f` en T2.3b).** Cause cherchée dans le moteur le 2026-11-30 (« Chercher dans le moteur »). Premières expériences (`exp1/` à `exp13/`) : identiques à `r5` sans poursuite, avec l'ancienne poursuite, avec la nouvelle qui calcule sa pose sans l'écrire ; différentes dès qu'**une seule image** est rendue d'un autre point de vue (82,6 m au-dessus de la voiture) avant de remettre la caméra ; liste et ordre des entités visibles inchangés. Expériences suivantes (`exp14/` à `exp59/`, vues `linear`, deux passes chacune, toutes reproductibles ; code temporaire retiré, gardé dans `artifacts/original-race-camera/o6-experiment-game.patch` et `o6-experiment-engine.patch`), avec cette image n'affichant que la lumière et les grands palmiers : (1) le déclencheur est le **dessin réel** des grands palmiers par la passe d'ombre en technique `ShadowDepth_Textured`, qui échantillonne les textures d'origine `PalmLeave.texture` et `Palm.texture` : sans l'appel de dessin, en technique `ShadowDepth_Solid`, avec un masque blanc ou avec des copies neuves de ces textures, aucune différence ; sans seuil alpha, différence ; (2) seulement au début : le même saut trois mises à jour plus tard ne change rien (contrôle imparfait : la voiture peut avoir bougé entre-temps) ; (3) invisible dans tout ce qui a été lu d'OpenGL : les 11 paramètres des textures des palmiers juste après chaque dessin de l'image capturée, le contenu de tous les niveaux des 351 textures, les liaisons des unités 0 à 15 ; renvoyer les mêmes données dans les mêmes objets ne l'efface pas ; les écarts sont surtout de ±1 sur les feuilles, avec des bords de test alpha qui basculent ; (4) deux relectures du code (MonoGame 3.8.5.1 et moteur, chacune avec contradicteur) ne trouvent aucun état du jeu, du moteur ou de MonoGame qui tienne face à tous ces faits. Hypothèse restante, non vérifiable par lecture : un état interne du pilote OpenGL AMD (Radeon RX 9060 XT, pilote 32.0.31041.5005), attaché à ces textures et fixé par leurs premiers échantillonnages. **Le défaut du moteur qui l'expose** : `ShadowPass.DrawShadowCaster` ne fixe pas le sampler du masque alpha et échantillonne avec celui que l'unité 0 a gardé (`LinearWrap` relevé aux captures ; pas relevé dans l'image du saut), alors que `SceneDepthPass` fixe celui du matériau ; les textures des palmiers basculent ainsi à chaque image entre `LinearWrap` (anisotropie 1) et `AnisotropicWrap` (4), et l'ombre dépend de ce qui a été dessiné avant. Avec `AnisotropicWrap` dans l'image du saut, aucune différence. **Correction candidate essayée, non commitée** (`artifacts/original-race-camera/o6-candidate-fix-engine.patch`) : la passe d'ombre fixe pour le masque le sampler du matériau, comme `SceneDepthPass`. Avec elle, la nouvelle poursuite telle que commitée et le saut d'une image rendent exactement les images de la même correction sans poursuite (15 vues sur 15, deux passes chacune, `exp57` à `exp59`). Elle change à elle seule 5 vues sur 15 de `r5` : les bords des ombres de feuilles de palmiers au sol, de 9 à 27 818 pixels (jusqu'à 3,0 % d'une image), écart jusqu'à 80 (`exp57/diff-*.png`). Choix : **chantier du moteur** pour cette correction, puis nouvelle référence des vues de référence et R3 rejoué contre elle, ou **admettre la différence** et refaire les vues de référence en T3.2. | T2.3 |
| O5 | **Pour plus tard (demande de l'auteur du 2026-11-23)** : l'orientation de la voiture du portage. Là où la direction et le haut d'un point de piste ne sont pas perpendiculaires, le portage garde la direction (`RaceTrackLayout.CreatePlayerStartPose`, `RaceTrackLayout.cs:321-367`) et l'original garde le haut, la direction étant recalculée à chaque image à partir du repère de la piste (`CarPhysics.cs:837-846`) : 6,6 à 13,4 mrad au départ des trois pistes (`artifacts/original-race-camera/base-measure/report.md`). Reprendre le repère de l'original changerait la pose de la voiture et des images. Même cause : la direction de la voiture de l'original n'a pas une longueur de 1 là où son repère n'est pas orthonormé (0,99917 au plus sur les vues mesurées), d'où jusqu'à 3,2 mm d'écart d'œil en poursuite et 9,5 mm sur le bras de 104 m de la descente (T2.1, T2.2). | — |
