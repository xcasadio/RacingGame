# Plan agent IA — Le jeu sur le moteur `origin/main` `2a872be57`

Demande de l'auteur du 2026-12-23 : « le moteur casaengine a beaucoup evolué depuis il faut deja le mettre a jour ». **Approuvé par l'auteur le 2026-12-23 (AUTO).**

## Objectif

`remaster` compile et fonctionne sur le moteur `2a872be57`, avec les images de la référence `c3`, ou avec des écarts mesurés, expliqués et acceptés par l'auteur.

Hors périmètre : utiliser les nouveautés du moteur (brouillard, animations d'écran, etc.), changer le moteur, valider les ADR en attente, pousser.

## État vérifié (2026-12-23)

- `origin/remaster` = `0072b12`, moteur `a5503a5df`. `origin/main` du moteur = `2a872be57`, descendant direct : 686 commits, 1098 fichiers ; 16 fichiers de shader changés ou ajoutés sous `CasaEngine/Content/Shaders`, dont `LitPbr.fx`, `ShadowDepth.fx` et `SceneDepth.fx` ; MGUI passe de `2f9773d0` à `8e119b83`.
- Le moteur n'a plus `GltfStaticModelReader`, que `remaster` utilise (`RacingGame.Gameplay/Import/LegacyGltfModelReader.cs:22`) : `remaster` ne peut pas compiler tel quel sur ce moteur.
- L'adaptation existe déjà : `origin/chantier/rgce-render-on-engine-f1676b747` (`f01137f`, moteur `99903019a`) a 6 commits absents de `remaster` (lecteur glTF unique dans le cuiseur, `picture_scale` des mondes, filtrage « seamless » du ciel dans le moteur). Plan de ce travail : `rgce-engine-single-gltf-reader-tasks.md`.
- Fusion d'essai (`git merge-tree`) : 3 conflits, `RacingGameCasaEngine/Program.cs`, `ai-agent/README.md`, `docs/decisions/README.md`.
- Deux ADR portent le numéro 0047 : la caméra de course (`remaster`) et la lecture glTF (l'autre branche).
- `99903019a` est un ancêtre de `2a872be57` ; il reste 161 commits entre les deux, jamais essayés avec le jeu.
- Référence du banc : `c3` (`artifacts/original-race-camera/c3/` du checkout principal, hors version).

## Décisions proposées

| Réf | Décision |
|---|---|
| P1 | Le moteur visé est figé à `2a872be57`, même si `origin/main` avance pendant le travail. |
| P2 | Fusion de `origin/chantier/rgce-render-on-engine-f1676b747`, sans rebase. |
| P3 | L'ADR de la lecture glTF devient ADR-0050 ; la caméra garde 0047, déjà citée par le HANDOVER, `RacingGameCasaEngine/Assets/README.md` et `ChaseCameraRigComponent.cs`. Seuls le numéro, le nom du fichier et les renvois changent. |
| P4 | Une rupture du moteur qui se corrige mécaniquement est corrigée dans le jeu. Toute autre rupture, ou un défaut du moteur : ⚠️ et question à l'auteur. |
| P5 | Une image qui diffère de `c3` : cause cherchée, écart mesuré et montré ; l'auteur décide d'une nouvelle référence. |
| P6 | Travail dans le worktree `rgce-original-race-camera`, branche `chantier/rgce-engine-2a872be57`. Le checkout principal n'est pas touché. |

## Règles

- Une tâche à la fois, un commit par tâche, plan mis à jour dans le même commit. Aucun push, aucune avance de `remaster` sans demande de l'auteur.
- Jeu, cuiseur, banc et tests : un seul lancement à la fois, sous `D:/development/rgce-run.lock`, 60 s entre deux séries. Réglages utilisateur contrôlés par SHA-1 avant et après.

## Tâches

### ✅ T1 — Fusionner l'adaptation déjà faite

- Fusion de P2, 3 conflits résolus, ADR renumérotée (P3), sous-module en `99903019a`.
- Validation : builds de `RacingGame.slnx` et de `scripts/RgceAssetCooker` à 0 erreur ; `--verify`, `--worlds --verify` et `--verify-legacy-import-profile` du cuiseur à 0 écart, soleil et caméra compris.
- Commit : le commit de fusion.

> Validation (2026-12-23) : builds de `RacingGame.slnx` et du cuiseur à 0 erreur sur le moteur `99903019a`, shaders refaits depuis les sources (19) ; `--worlds --verify` (6 fichiers, 3344 entités) et `--verify` 0 écart, `--check` 0, `--verify-legacy-import-profile` « passed », `generate_rgce_content_assets.py --check` 0, types du gameplay 0 collision. Script `artifacts/engine-2a872be57/scripts/state.sh`, sorties `artifacts/engine-2a872be57/t1/` (hors version).

### ✅ T2 — Passer au moteur `2a872be57`

- Sous-module et MGUI aux commits du moteur ; shaders et contenus générés refaits depuis les sources ; ruptures mécaniques corrigées ; mondes recuits si le format gagne un champ.
- Validation : mêmes builds et contrôles que T1 ; tests du moteur sans échec ; `--smoke-frontend` code 0, sans `[Warning]` ni `[Error]`.
- Commit : `chore(casaengine): move the game to the engine's origin/main 2a872be57`

> Validation (2026-12-23) : moteur `2a872be57`, MGUI `8e119b83`, 21 shaders refaits depuis les sources ; aucune rupture, aucun code du jeu changé, aucun monde à recuire. Builds du jeu et du cuiseur à 0 erreur ; contrôles du cuiseur et des scripts à 0 comme en T1 ; tests du moteur : 12917 réussis, 0 échec ; `--smoke-frontend` code 0 sans `[Warning]` ni `[Error]`. Sorties : `artifacts/engine-2a872be57/t2/` (hors version).

### ✅ T3 — Banc contre `c3`

- Série complète : vues, tunnels, interface, audits, export, audits de voitures. En cas d'écart, le même banc sur T1 sépare les effets des deux tranches du moteur.
- Validation : images identiques à `c3`, ou P5 (la tâche passe en ⚠️ jusqu'à la décision de l'auteur).
- Commit : `docs(ai-agent): record the bench on the engine 2a872be57`

> Mesure (2026-12-23), en attente de la décision de l'auteur (P5, O1). Banc complet sur T1 (moteur `99903019a`) et T2 : `-a` = `-b` partout, aucun avertissement, réglages utilisateur inchangés, audits de voitures identiques à `c3`.
> - **Contre `c3`** : 70 images sur 76 diffèrent. Écart moyen au plus : vues 0,0018 niveau, tunnels 0,0015, écrans 0,0429, audits de piste 0,0080 ; au plus 0,49 % des pixels d'une image.
> - **Origine** : presque tout vient de T1. (a) les arêtes du cube du ciel, sans les lignes pointillées de `c3` (filtrage « seamless » du moteur) ; (b) le chrono de `ui-race-hud`, 0:01.01 au lieu de 0:01.00, cause probable et non prouvée : l'interface dessine l'état de l'image courante (ADR-0309 et 0312 du moteur) ; (c) un grain, presque toujours d'un niveau et jusqu'à 17 sur quelques pixels, attribué par hypothèse au même filtrage dans l'éclairage par l'environnement.
> - **T2 contre T1** : 36 images sur 76 identiques ; ailleurs, au plus 336 pixels, écart moyen 0.0001 et écart maximal 14 (`t2/diff-t1.txt`).
> - **Export de scène** : identique à `c3` une fois retirés dix champs nouveaux du moteur (transformation des UV, biais de profondeur), tous à leur valeur neutre. `compare_race_scene_exports.py` sort 1 pour cette seule raison.
> - Planche : `artifacts/engine-2a872be57/t2/ecarts-c3.png`.

> Décision de l'auteur (2026-12-23, « Oui, adopter ») : les images de T2 deviennent la référence `c4` (`artifacts/original-race-camera/c4/` du worktree, hors version). `c3` est gardée. Le juge passe sur `c4` et échoue toujours contre `c3`.

### ✅ T4 — Vérification indépendante et clôture

- Un vérificateur neuf rejoue builds, contrôles du cuiseur et une partie du banc. Passation et index mis à jour, y compris la ligne périmée sur la copie de `c2`.
- Commit : `docs(ai-agent): close the move to the engine 2a872be57`

> Validation (2026-12-23), vérificateur neuf (opus) : fusion, builds, contrôles et banc **CONFIRMED** (rebuild complet, `views-linear`, `tunnel-linear` et `ui` rejoués : 28 images identiques à `c4` en `-a` et `-b`). Documents **REFUTED** sur quatre formulations, sans P0 à P2, corrigées ensuite dans ce commit : F1 (grain : pas toujours d'un seul niveau), F2 (qui cite l'ADR-0047), F3 (16 fichiers de shader et non 15), F4 (juge et `c2` au passé). Non rejoués par lui : `views-legacy`, `tunnel-legacy`, `audit`, `smoke`, `export`, audits de voitures, tests du moteur.

## Suite demandée par l'auteur

- 2026-12-23 : « une fois le moteur a jour, il faudra passer a openspec car le moteur l'utilise maintenant ». Chantier à part, après T4, sur le modèle de `CasaEngine/docs/tasks/openspec-adoption-tasks.md` : questions groupées, puis plan à approuver.

## Points ouverts

- ~~O1~~ (T3) réglé le 2026-12-23 : `c4` adoptée.
