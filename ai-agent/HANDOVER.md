# Note de passation (2026-11-16)

Pour reprendre le travail sur un autre PC, avec une nouvelle session d'agent qui n'a pas l'historique de la conversation.

## 1. Avant d'éteindre ce PC (à faire par l'auteur)

Rien n'est poussé : sans ces commandes, l'autre PC n'aura rien. État à jour : voir le §7, qui prime sur les numéros de commit de ce §1.

```bash
git -C D:/development/repo/RacingGame/CasaEngine push origin main
```

```bash
git -C D:/development/repo/RacingGame/CasaEngine push origin chantier/pbr-clearcoat-ssao-fxaa chantier/pbr-detail-texture
```

```bash
git -C D:/development/repo/RacingGame push origin remaster
```

Le moteur est à `48d720a6` sur `main` (80 commits d'avance sur `origin/main`). Le jeu est sur `remaster` (43 commits d'avance), sous-module pointé sur `48d720a6`. Les deux branches de chantier du moteur sont entièrement contenues dans `main` ; les pousser est facultatif.

Ne sont **pas** dans git et restent sur ce PC : `.codegraph/`, `.serena/`, `MGUI/`, `log.txt` (jeu), la modification ` M MGUI` (moteur), les captures de `artifacts/`, les notes de mémoire de l'agent.

## 2. Sur l'autre PC

1. Cloner ou mettre à jour le jeu, branche `remaster`, sous-module compris (`git submodule update --init` à la première installation uniquement).
2. Vérifier : `git -C CasaEngine log --oneline -1` donne `48d720a6`.
3. Recopier les scripts de référence du moteur : `ai-agent/handover/pbr-baseline/*.sh` vers `CasaEngine/CasaEngine/artifacts/pbr-baseline/` (dossier ignoré par git). Leur variable `BIN` vaut par défaut `/d/development/repo/RacingGame/...` : la redéfinir si le dépôt est ailleurs.
4. Ouvrir une session d'agent dans le dossier du jeu et lui donner cette note à lire.

Les empreintes de capture dépendent du GPU et du pilote : celles notées dans les plans valent pour ce PC. Sur l'autre, reprendre une référence avant toute comparaison (jeu : tâche T0.2 du plan ; moteur : relancer les scripts une fois et noter les valeurs).

## 3. Où en est le travail

| Chantier | État | Plan |
|---|---|---|
| Moteur : PBR, pipeline couleur, IBL | Terminé, fusionné dans `main` | `CasaEngine/ai-agent/tasks/pbr-rendering-tasks.md` |
| Moteur : clear coat, SSAO, FXAA | Terminé, vérifié, fusionné dans `main` | `CasaEngine/ai-agent/tasks/pbr-clearcoat-ssao-fxaa-tasks.md` |
| Moteur : texture de détail de `lit-pbr` (E1) | Terminé, vérifié, fusionné dans `main` | tâche E1 du plan du jeu |
| Jeu : monde de course en PBR et `LinearHdr` | Exécuté et vérifié (T0.1 à T4.2) | `ai-agent/tasks/rgce-pbr-race-world-tasks.md`, section « Passation » |

## 4. Ce qui reste

À décider ou à régler par l'auteur :

- **Tunnel presque noir** dans le monde de course : l'original l'éclairait par un ambiant propre à son matériau, abandonné par la bascule. Relever sa couleur de base ou lui donner une lumière.
- **Voiture centrale du carrousel trop blanche** : lumière à π et IBL sans tonemapping (le carrousel reste en `Legacy`). Baisser l'intensité du carrousel.
- **Réglages à l'œil** : rugosité et métal par famille (`RacingGameCasaEngine/Bootstrap/RacingGamePbrMaterialMapping.cs`), exposition et intensités (`Worlds/RaceWorldFactory.cs`).
- **Jamais contrôlé à l'œil** : une course sur chaque piste, toutes les couleurs de voiture ; dans le moteur, les touches F et O de la démo PBR, FXAA et SSAO dans l'éditeur, les quatre contrôles manuels de l'ancien plan PBR (T1.7, T4.4, T8.2, T10.1).
- **Arbitrages à valider** : P1 à P7 du plan clear coat/SSAO/FXAA ; ADR 0112 à 0116 du moteur et ADR-0018 du jeu encore en `Proposed`.

Défauts connus, non corrigés :

- Banc de capture du jeu : quelques pixels isolés scintillent d'une capture à l'autre (répétable sur le rapport et les sondes, pas à l'octet). Cause non cherchée.
- Import glTF du moteur : un matériau `OPAQUE` dont le facteur de couleur de base a un alpha inférieur à 1 est compilé en transparent (`EditorAssetImportService.cs`).
- Moteur : une sonde de réflexion référencée par identifiant d'asset alloue et journalise à chaque image (`ReflectionProbeResolver`).
- Jeu : deux commentaires décrivent encore l'ancien éclairage (`RaceWorldFactory.cs:35-38`, `LegacyTrackSceneFactory.cs:948-953`) et `CreateLegacyLighting` calcule un ambiant inutilisé.

## 5. Règles de travail à rappeler à la nouvelle session

> Depuis le 2026-12-23, les règles en vigueur sont dans `AGENTS.md` et `openspec/config.yaml` (ADR-0051). Cette section est gardée pour l'historique ; en cas d'écart, `AGENTS.md` prime.

Préférences de l'auteur, qui ne sont pas toutes écrites ailleurs :

- Réponses en français, concises. Code, commits, `docs/` et ADR en anglais ; plans en français.
- **Jamais de push** par l'agent. Jamais de commit sur `main` (moteur) ni `master` (jeu). Fusion et pointeur du sous-module : seulement sur demande de l'auteur.
- Un commit par tâche, `git add` fichier par fichier. Ne jamais indexer `.codegraph/`, `.serena/`, `MGUI/`, `log.txt`, ni ` M MGUI` dans le moteur. Ne jamais lancer `git submodule update`, `checkout` ou `reset` dans `MGUI` ou `NvgSharp`.
- **Pas de contournement côté jeu** : un défaut ou un manque du moteur se corrige dans le moteur, selon `CasaEngine/AGENTS.md` (branche dédiée, ADR, plan).
- **Direction des matériaux** : « socle commun puis PBR ». On ne reproduit pas au pixel les formules de l'original ; ses comportements accidentels se tranchent au cas par cas (liste dans `docs/racinggame-pbr-preparation.md`, décisions prises incluses).
- Référence visuelle : `RacingGameOriginal/` dans le dépôt. Toute correction visuelle se prouve avec le banc `scripts/TrackCaptureCompare` (mode d'emploi dans son README).
- Travail de plus d'un commit : écrire un plan (`ai-agent/plan-template.md`), le faire approuver, puis exécuter tâche par tâche avec une vérification indépendante par phase.

Particularités de ce PC, à revérifier sur l'autre :

- Git refusait le dépôt (« dubious ownership ») : `git -c safe.directory=*` à chaque commande.
- Pas de Python. Message de commit écrit dans un fichier puis `git commit -F`.
- `.git/index.lock` posé par moments par GitExtensions : attendre, ne pas supprimer.
- Captures en 1280×720 (jeu) ; jamais pendant un build ou des tests ; fenêtres laissées ouvertes et non réduites.
- Tests du moteur : `dotnet test CasaEngine.Tests/CasaEngine.Tests.csproj --blame-hang-timeout 5m`, jamais `--no-build` (le projet n'est dans aucune solution). 6076 tests verts.
- Build du jeu : `dotnet build RacingGameCasaEngine/RacingGameCasaEngine.csproj -c Debug`.

## 6. Empreintes de référence du moteur sur ce PC

À titre de repère seulement (voir la réserve du §2).

| Script | Empreinte |
|---|---|
| `capture-v2.sh` (`Legacy`) | material `b73dfdd2684a8615`, environment `0cf97b7e08cc0871`, static-model `312dda61e950f6b9`, static-shadow `add5db24fbd43814`, render-to-texture `d45bc1b2d6630553`, ui-overlay `307d01b87c81303d`, frozen-frame `eb25f3917cfa6a0c`, tile-map `355772772016e47f` |
| `lin-v2.sh` (`LinearHdr`) | `0ba208b099b28b67` |
| `pbrdemo.sh` | `f42805b79f7380fb` |
| `pbrdemo.sh` avec `CASAENGINE_DEMO_COLOR_PIPELINE=Legacy` | `d79a0a224c1527cc` |
| `pbrdemo.sh` avec `CASAENGINE_PBR_DEMO_CLEARCOAT=1` | `2c176114771ec932` |

Les démos skinned, particles et split-screen ne sont pas déterministes.

## 7. Mise à jour : `origin/main` du moteur fusionné (2026-11-16)

Le premier push de `main` du moteur a été refusé : `origin/main` portait 60 commits faits sur une autre machine (chantier « MGUI zéro allocation »). Ils sont maintenant fusionnés.

- Moteur : `main` local à `863627b4` (fusion), 81 commits d'avance sur `origin/main`, 0 de retard. Le push de `main` passe désormais en avance rapide.
- **ADR renumérotés** : `origin/main` avait pris le numéro 0097. Les vingt ADR de ce travail, 0097 à 0116, sont devenus **0098 à 0117**. Les numéros cités dans les sections précédentes de cette note et dans les notes de tâches des plans sont ceux d'avant : ajouter 1 (exemple : la texture de détail de `lit-pbr` est l'ADR-0117, le clear coat l'ADR-0115).
- Sous-module `MGUI` du moteur : pointeur d'`origin/main` (`d0efd9b4`), arbre propre.
- Jeu : pointeur du sous-module avancé à `863627b4` ; renvois décalés dans `docs/racinggame-pbr-preparation.md`, `docs/racinggame-3d-capture-bench-findings.md` et l'ADR-0018.
- Contrôles après fusion : moteur, builds des deux solutions, 6119 tests verts, les douze empreintes de référence inchangées ; jeu, build 0 erreur, `--smoke-frontend` et `--verify-legacy-import-profile` en succès.
- **Non fait** : vérification indépendante de la fusion, et banc de capture du jeu sur le moteur fusionné (le backend d'interface du moteur a changé). À faire en premier à la reprise.

Commandes à lancer avant d'éteindre :

```bash
git -C D:/development/repo/RacingGame/CasaEngine push origin main
```

```bash
git -C D:/development/repo/RacingGame push origin remaster
```

## 8. État sur ce PC après la reprise (2026-11-17)

Le travail PBR de l'autre PC est porté sur ce PC, dans l'architecture d'ici (code du jeu dans `RacingGame.Gameplay`, générateurs, assets cuits). Registre complet : `ai-agent/tasks/rgce-pbr-handover-tasks.md` (tranches, décisions D1 à D11, carte des 46 commits de l'autre PC, Phases 1 à 14, points ouverts O1 à O15).

Branches et commits, rien n'est poussé :

- Jeu : `chantier/rgce-pbr-handover`, 144 commits d'avance sur `origin/remaster` (`90e3d99`), qu'elle contient ; `remaster` local à `ad9f892`, non touché.
- Moteur : `main` local à `b429b79ec` (fusion d'`origin/main`, décision D10), `origin/main` à `187a420d7`. Trois branches empilées au-dessus de `main` : `chantier/static-model-tangents` (`61b4e6fae`, tangentes dans `.staticModel`, ADR-0123), `chantier/texture-asset-mipmaps` (`2b64b0591`, mipmaps par asset `.texture`, ADR-0124), `chantier/pbr-ggx-back-facing` (`8a3933b36`, correction de GGX côté dos). Le pointeur du jeu est sur `8a3933b36`.

Fait et vérifié (chaque tranche par un vérificateur indépendant, l'ensemble par S2) :

- fusions du moteur et du jeu ; original de référence qui compile sur ce PC, multijoueur LAN retiré ;
- banc de capture contre l'original, mesure de scène, sondes ; placement des objets et ombres alignés sur l'original ;
- assets : tangentes, normal maps, cube du ciel, mipmaps ; matériaux cuits en `lit-pbr` par famille ;
- monde de course : lumière linéaire HDR (mode `--color-pipeline legacy` pour le banc), lumière unique de l'original à π, ambiant par le cube du ciel à 0,05, ombres douces et teintées, tangentes de la route et des tunnels, dessous de la route, sol de la ville, couleurs de base de l'original sur les matériaux de piste.

Référence du port sur ce PC : `artifacts/pbr-handover/s2/` (non versionné) et la section « Port reference on this PC » de `docs/racinggame-3d-capture-bench-local-baseline.md`. En `linear`, luminance moyenne 104,0 pour 96,3 dans l'original ; écart moyen par canal 19,8 / 19,4 / 19,0 ; sondes de classe ombre ou lumière 27 sur 33.

Ce qui reste :

- S3, tunnel presque noir (O1) ; S4, voiture du carrousel : ici environ deux fois plus sombre qu'avant le PBR, l'éclairage du carrousel de l'autre PC n'est pas porté (O2) ; S5, défauts connus du §4.
- O13, écarts de rendu avec l'original : faces à l'ombre dos au soleil bouchées et froides depuis l'ambiant à 0,05 ; ombres du terrain trop sombres en `linear` ; pavés de la ville sombres, ombre et lumière inversées sur `Beginner-sector-20` ; rapport route sur terrain 0,655 pour 0,348.
- O14 : famille du sol de la ville ; verre et feux arrière de la voiture noirs unis ; points ouverts de l'autre PC (cube du ciel de 512 sans mipmaps, `Casino01`).
- Décisions en attente de l'auteur : O9, O10, O11 ; ADR-0027 et ADR-0029 du jeu en `Proposed` ; ADR-0123 et 0124 du moteur ; O15 : contrôle du déterminisme de la correction de GGX sur l'autre PC avant toute remontée du moteur dans `main` ou tout push ; disposition prise en mode AUTO sur la cible de pixels blancs de S1f.
- Jamais contrôlé à l'œil ni joué à la main : une course lancée du menu sur chaque piste, les couleurs de voiture, le carrousel ; les preuves d'exécution viennent des modes d'automatisation.

Correction à cette note : l'ADR-0018 du jeu est `Accepted`, et non « encore en Proposed » comme le dit le §4.

## 9. Suite du 2026-11-17 : S3, S4, S5

Faits et vérifiés après la section 8, rien n'est poussé. Détail : Phases 15 à 17 du plan `ai-agent/tasks/rgce-pbr-handover-tasks.md`.

- **S3, tunnel** : l'original exporte sur demande une vue dans le plus long tunnel de chaque piste (`--capture-track-audit --tunnel-views`, référence `artifacts/pbr-handover/s3/ref-tunnel`) ; le tunnel porte une émissive texturée qui reprend l'ambiant propre à son matériau (ADR-0030, `Proposed`). Niveau : 0,5 en gris neutre, choisi par l'auteur après la mesure de trois valeurs intermédiaires (luminance des vues de tunnel 27,0 pour 29,7 dans l'original ; ADR-0030 `Accepted`). L'émissive n'est jamais ombrée : certaines zones presque noires de l'original sont plus claires ici (O16).
- **S4, carrousel** : lumière à π, ambiant écrit à 0,05 (ADR-0031, `Proposed`). Zone centrale de l'écran : luminance 55,3 pour 61,7 avant le PBR et 42,6 avant S4. La peinture grise ressort plus claire et plus froide qu'avant le PBR, les plateaux sont bleutés, la brillance de la peinture a disparu : O2.
- **S5, défauts connus** : moteur, branche `chantier/known-defects-gltf-alpha-probe` (`092835885`), empilée sur `chantier/pbr-ggx-back-facing` : un matériau glTF `OPAQUE` est importé opaque ; une sonde de réflexion par identifiant n'alloue plus à chaque image et ne retente pas un asset en échec. Le pointeur du jeu reste sur `8a3933b36`. Jeu : les captures de référence sont répétables octet pour octet (les copies de matériau de la voiture avaient un identifiant aléatoire, dont dépendait l'ordre de dessin). Les deux commentaires périmés du §4 n'existent que dans le code de l'autre PC.
- Référence du port sur ce PC : `artifacts/pbr-handover/s3b/` (15 vues, vues de tunnel, `ref-ui`, `ref-audit`), prise après le choix du niveau du tunnel ; depuis S5 un rejeu les reproduit à 0,00 de moyenne, et deux rejeux d'un même build sont identiques octet pour octet.

Décisions en attente de l'auteur, en plus de celles de la section 8 : O16 (écarts restants dans les tunnels), O2 (carrousel, ADR-0031), O17 (remontée de la quatrième branche du moteur ; tri des objets opaques du moteur).

## 10. Fusion du 2026-11-17 : derniers changements de MGUI et du moteur

Rien n'est poussé. Détail : Phase 18 du plan.

- MGUI : `develop` avancé de `d0efd9b4` à `f6ed1fcd` (= `origin/develop`, 14 commits).
- Moteur : `origin/main` (`7e3b8ff52`, fin du chantier « MGUI zéro allocation ») fusionné dans `main`, qui est à `006a245aa` (27 commits d'avance, 0 de retard) ; tests du moteur : 6394 lancés, 0 échec. Les 8 échecs GPU connus sur ce PC ont disparu (corrigés par `2a0a3712d` d'`origin/main`).
- Branche sur laquelle le jeu pointe : `chantier/rgce-pbr-on-main-2` (`29d3d2de2`) = `main` + tangentes, mipmaps, correction de GGX ; 6407 tests, 0 échec. Elle remplace `chantier/pbr-ggx-back-facing` (`8a3933b36`) comme pointeur du jeu (commit du jeu `a3957e6`).
- `chantier/known-defects-gltf-alpha-probe` (`092835885`) n'est fusionnée nulle part.
- Jeu sur le moteur fusionné : 15 vues, vues de tunnel, dix écrans d'interface et audit identiques octet pour octet à la référence `artifacts/pbr-handover/s3b/` ; le nouveau MGUI ne change aucun pixel de ces écrans.
- Vérifié par deux vérificateurs indépendants (lancements, audit des fusions).

`main` du moteur a été poussé par l'auteur le 2026-11-17 (`origin/main` = `006a245aa`) ; les branches du chantier restent locales, donc le commit du moteur sur lequel le jeu pointe (`29d3d2de2`) n'est pas sur le dépôt distant.

Le 2026-11-17 aussi : `remaster` local du jeu avancé en avance rapide sur `61c465e`, la fusion d'`origin/remaster` (82 d'avance, 0 de retard ; la branche du chantier garde 81 commits de plus), sans push ; l'auteur abandonne le contrôle de déterminisme de GGX sur l'autre PC (O15, O19).

Puis `remaster` local a été avancé au sommet de `chantier/rgce-pbr-handover` (commit qui porte cette ligne), sur demande de l'auteur, sans push : il contient tout le portage vérifié.

Enfin `main` local du moteur a été avancé sur `29d3d2de2` (`chantier/rgce-pbr-on-main-2`), sur demande de l'auteur, sans push : 16 commits d'avance sur `origin/main`, et le pointeur du jeu est dans `main`.

Dernière étape du 2026-11-17 : `chantier/known-defects-gltf-alpha-probe` fusionnée dans `main` local du moteur (`e8d65a6fa`, 6422 tests, 0 échec), le jeu pointe dessus (`f49e83e`), banc identique à `s3b`, vérifié par deux vérificateurs indépendants (O20). État distant relevé alors : `origin/main` du moteur = `29d3d2de2` (`main` local : avance et retard `6 0`) ; `origin/remaster` du jeu = `42f1d14`.

Ces deux branches ont été poussées par l'auteur le 2026-11-17 (`origin/main` du moteur = `e8d65a6fa`, `origin/remaster` du jeu = `144912e`, relevés après `git fetch`). Ensuite : ligne du plan des défauts connus corrigée dans `CasaEngine/ai-agent/README.md` (`8a73c5329`, documentation seulement, `main` local du moteur avancé dessus), et pointeur du jeu avancé sur ce commit sans relancer le banc.

À pousser par l'auteur : ce commit de `main` du moteur, puis `remaster` du jeu.

## 11. Écarts de rendu restants (2026-11-17)

Plan : `ai-agent/tasks/rgce-render-gaps-tasks.md` (R1 à R6, chaque tranche relue avant exécution, vérification finale **CONFIRMED** en trois volets). Rien n'est poussé ; `main` du moteur, `master` et `remaster` du jeu n'ont pas été avancés par ce plan.

- Moteur, branche `chantier/draw-order-emissive-shadow` (`4e867fec3`, 4 commits sur `main` `8a73c5329`) : ordre de dessin déterministe (ADR-0125), clé `emissive_shadow_factor` de `lit-pbr` (ADR-0126), deux corrections de documentation ; 6441 tests, 0 échec. Le jeu pointe dessus (`772d830`).
- Jeu : outil `scripts/TrackPlacementExporter` supprimé ; exposition du monde de course à 0,9 (ADR-0032) ; vitres de la voiture réfléchissantes, panneaux éclairés par une émissive qui porte l'ambiant de l'original, émissive du tunnel ombrée au niveau 0,6 à la place du 0,5 choisi par l'auteur (ADR-0033) ; carrousel mesuré, rien de retenu.
- Mesure contre l'original, 15 vues en `linear` : luminance 99,05 pour 96,29 (104,0 avant) ; écart moyen par canal 17,76 (19,41 avant) ; critère 3 des sondes 27 sur 33.
- Référence du port : `artifacts/pbr-handover/s20/r4/ref/` (15 vues, tunnel, interface, audit) ; `s20/r5/ref/ui` est identique.
- Laissés à l'auteur : O4 à O8 du plan (défauts de l'ombre sur l'émissive du tunnel et replis mesurés, teinte des vitres, carrousel, ombres du terrain, écarts les plus visibles restants) ; ADR 0032 et 0033 du jeu, 0125 et 0126 du moteur à valider ; avance de `main` du moteur et de `remaster`, push.

## 12. Route et ombre du tunnel (2026-11-18)

Plans : `ai-agent/tasks/rgce-road-tunnel-shadow-tasks.md` (S1 à S3) et, dans le moteur, `CasaEngine/ai-agent/tasks/shadow-normal-offset-tasks.md` (T0 à T2). Analyse d'origine : O9 de `rgce-render-gaps-tasks.md`. Chaque tranche relue avant exécution, vérifications finales **CONFIRMED**. Rien n'est poussé ; `main` du moteur, `master` et `remaster` du jeu n'ont pas été avancés.

- Moteur, branche `chantier/shadow-normal-offset` (`8ddcb31b0`, 3 commits sur `chantier/draw-order-emissive-shadow` `4e867fec3`, elle-même 4 commits sur `main` `8a73c5329`) : le décalage `NormalBias` de la lecture de l'ombre suit la normale de sommet et plus la normale perturbée par la normal map (`LitPbr.fx`, `LitForward.fx`) ; 6445 tests, 0 échec. Le jeu pointe dessus (`11096fa`).
- Jeu : le bord déchiqueté et moucheté de l'ombre sur les parois de tunnel a disparu (moucheture de la paroi d'`Expert-tunnel` 0,863 % -> 0,352 %, 0,363 % dans l'original) ; le dessus de la route est la famille `RoadSurface` (rugosité 0,30) sans lumière d'environnement (texture d'occlusion noire `NoEnvironmentLight`), ADR-0034 `Proposed` (`4132d0f`).
- Mesure contre l'original, 15 vues en `linear` : écart moyen par canal 15,73 (17,76 avant) ; route éclairée 83,8 pour 84,0 dans l'original (101,8 avant) ; boîte du reflet de `Beginner-sector-50` 189,3 pour 209,9 (110,5 avant) ; sondes 20 sur 34, 0 sur 4, 27 sur 33, 3 sur 3.
- Émissive du tunnel sur le moteur corrigé (mesure de R4) : B, en place, médiane 29,479 dans la fenêtre, écart 14,998 ; C 31,860 et 15,663 ; A 28,311 hors fenêtre et 16,248. Planches `artifacts/pbr-handover/s22/judge/2-*-tunnel-ABC-*.jpg`.
- Référence du port : `artifacts/pbr-handover/s22/s2/ref/` (15 vues et tunnel dans les deux modes, interface, audit). Scripts de mesure figés : `s22/scripts/speckle.py`, `measure_s2.py`.
- Laissés à l'auteur : O2 à O6 du plan (réglage B ou C du tunnel, deux phrases de l'ADR-0034 et l'ADR-0018, pénombre en paliers du filtre d'ombre, reflet encore sous l'original, validation de l'ADR-0034, avance de `main` et de `remaster`, push, moteur d'abord).

## 13. Couleur d'ombre, pénombre et matériaux du décor (2026-11-18)

Plans : `ai-agent/tasks/rgce-shadow-colour-decor-tasks.md` (G1 à G6) et, dans le moteur, `CasaEngine/ai-agent/tasks/shadow-filter-taps-tasks.md` (T0 à T2). Chaque tranche relue avant exécution. Vérification finale : lancements et documents **CONFIRMED** ; images **REFUTED** sur G5 seulement. Depuis la section 12, `main` du moteur (`8ddcb31b0`) et `remaster` du jeu (`5a243b3`) ont été avancés à la demande de l'auteur ; ce plan-ci n'est ni poussé ni remonté.

- Reflet de la route : clos par mesure, la rugosité 0,30 de l'ADR-0034 est l'optimum (rien de changé).
- Moteur, branche `chantier/shadow-filter-taps` (`46acdf6fd`, 3 commits sur `main`) : réglage `ShadowSettings.FilterTaps`, 12 par défaut (images inchangées), 32 ou 64 lectures (ADR-0127 `Proposed`) ; 6469 tests, 0 échec. Le jeu pointe dessus (`851d9cf`).
- Jeu : 64 lectures dans le monde de course (ADR-0035) ; couleur d'ombre (0,38 ; 0,3952 ; 0,4104) au lieu de (0,25 ; 0,26 ; 0,27) (ADR-0036) ; feuilles des palmiers en gris 170, seuil alpha 0,5 (ADR-0037) ; vitres des immeubles : `Hotel01` et `Hotel02` sans ombre reçue, `Hotel02` et `Casino01` en gris 224 (ADR-0038) ; vitres de la voiture en (255 ; 174 ; 148) (ADR-0039, `9c14a17`).
- **G5 gardé par l'auteur le 2026-11-18** (la phrase qui suit décrit l'état d'avant sa décision) : les vitres de la voiture sont grises en course là où elles reflètent le ciel, mais les caches de phares sont cuivrés dans le carrousel et à l'écran de course ; la vérification d'images le classe P2. Recommandation : `git revert 9c14a17` ; la référence redevient alors `artifacts/pbr-handover/s24/g4/ref/`.
- Mesure contre l'original, 15 vues en `linear` : écart moyen par canal 15,05 (15,73 avant ce plan, 19,41 avant le plan des écarts de rendu) ; rapports ombre sur lumière du terrain 0,284 et 0,246 pour 0,284 et 0,267 dans l'original (0,152 et 0,139 avant) ; écart des tunnels 12,84 (15,16 avant) ; sondes 20 sur 34, 2 sur 4, 27 sur 33, 3 sur 3.
- Référence du port : `artifacts/pbr-handover/s24/g5/ref/` (15 vues et tunnel dans les deux modes, interface, audit). Scripts de mesure figés : `s23/scripts/measure_tint.py`, `measure_leaves.py`, `measure_windows.py`, `measure_glass.py`, `s22/scripts/speckle.py`.
- Trouvé en chemin, moteur (O3 de son plan) : sous OpenGL de bureau la carte d'ombre est lue en bilinéaire et aucun code ne règle son échantillonneur.
- Laissés à l'auteur : O2 à O4 du plan du jeu, O2 à O4 du plan du moteur, les ADR-0035 à 0039 et 0127, l'avance de `main` et de `remaster`, le push (moteur d'abord).

### Suite du 2026-11-18 : vitres gardées, corrections, petit palmier

Les lignes ci-dessus décrivent l'état à la fin de G6 ; ce qui suit les met à jour.

- Vitres de la voiture (G5, ADR-0039) : **gardées par l'auteur** (« On garde les vitres et continue »), effets de bord connus (caches de phares cuivrés dans le carrousel et à l'écran de course, vitre latérale saumon). O2 du plan est clos ; la recommandation d'annuler `9c14a17` ne tient plus.
- Inexactitudes relevées par la vérification, corrigées : jeu `dc14949` (ADR-0036, ADR-0037, commentaire de `RaceMaterialRecipes.cs`) ; moteur `a0e1726fe` (commentaire d'un test sur `GlVertexShift`). Aucune image ne change (25 captures rejouées identiques).
- Moteur : branche `chantier/shadow-filter-taps` à `a0e1726fe`, 4 commits après `main` (`8ddcb31b0`) ; le jeu pointe dessus.
- Ambiant du monde de course, essai mesuré puis non poursuivi (O4 du plan) : levier faible sur les collines sombres (14 à 15 -> 21 au mieux pour 32 à 35 dans l'original) et coût sur le mur du casino et sur le critère 1 des sondes. Piste : lire ce que fait le shader de terrain de l'original (`LandscapeNormalMapping.fx`) sur ces faces.
- G7, feuille du petit palmier (`dfba582`, ADR-0040 `Proposed`, amende l'ADR-0037) : gris 220 au lieu de 170 pour `PalmLeave2.tga` seul, par une règle figée (`s25/scripts/measure_smallpalm.py`) ; écart à l'original sur ses pixels 26,80 -> 22,63. Vérification indépendante **CONFIRMED** ; un constat P3 (O5 du plan : une phrase de l'ADR-0040), corrigé à la demande de l'auteur.
- Mesure contre l'original, 15 vues : écart moyen par canal 15,039 en `linear`, 19,793 en `legacy` ; sondes inchangées (`linear` 20 sur 34, 2 sur 4, 27 sur 33, 3 sur 3).
- Référence du port : `artifacts/pbr-handover/s25/g7/ref/` (remplace `s24/g5/ref/`).
- État des branches : **avancées le 2026-11-18 à la demande de l'auteur**, en avance rapide. Moteur : `main` de `8ddcb31b0` à `a0e1726fe` (tête de `chantier/shadow-filter-taps`), 11 commits après `origin/main`. Jeu : `remaster` de `5a243b3` à la tête de `chantier/rgce-pbr-handover` (le commit qui porte cette ligne), 32 commits après `origin/remaster`. **Poussés le 2026-11-18 à la demande de l'auteur** (`artifacts/push-main-remaster.ps1`) : `origin/main` du moteur = `a0e1726fe`, `origin/remaster` du jeu = `26383c5` (premier push).
- **ADR acceptées par l'auteur le 2026-11-18** : jeu 0027, 0029, 0031 à 0040 ; moteur 0123 à 0127. Moteur : commit `da32906e2` sur la branche `chantier/accept-adrs` (un commit après `main`, qui clôt aussi O1 de `shadow-filter-taps-tasks.md`) ; le jeu pointe dessus. À la demande de l'auteur (« Oui, avancer et pousser »), ces commits d'acceptation sont remontés le même jour sur `main` du moteur (`da32906e2`) et sur `remaster` du jeu (le commit qui porte cette phrase), puis poussés par le même script (second push). Les ADR-0104 à 0117 du moteur restent `Proposed` : elles n'ont pas été soumises à l'auteur dans cette demande.
- Laissés à l'auteur : O4 du plan du jeu (écarts de rendu encore visibles), O2 à O4 du plan du moteur.

## 14. Mondes en assets : S6 du projet éditeur (2026-11-18 et 19)

Plans : `ai-agent/tasks/rgce-worlds-as-assets-tasks.md` (M0 à M8), qui remplace la Phase 6 de `rgce-editor-project-tasks.md`, et dans le moteur `CasaEngine/ai-agent/tasks/offline-world-writer-tasks.md` (T0 à T2). Approuvés par l'auteur le 2026-11-18, exécutés en mode autonome. Chaque tranche relue avant exécution ; vérifications indépendantes **CONFIRMED** sur M0, M5, M6 et la tâche du moteur ; la vérification finale de l'ensemble (tranche M8 du plan, 2026-11-19, trois angles : fichiers et code, lancements, documents) est **CONFIRMED**, sans constat au-dessus de P3.

- **Ce qui a changé à l'écran, une fois** (M0, ADR-0041) : le décor aléatoire du jeu prend la graine 1 du banc dans tous les modes. Les 36 vues du banc sont restées identiques ; 23 des 30 captures d'audit et les trois écrans de course ont changé.
- **Ensuite, rien** : de M3 à M7 le banc est rejoué identique octet pour octet (76 images, deux modes de couleur), l'export de scène et les audits de voitures aussi.
- **Moteur**, branche `chantier/offline-world-writer` (`1ed32d862`, 3 commits après `main` `da32906e2`) : `EditorWorldWriter.SaveWorld(World, IReadOnlyList<Entity>)` écrit un monde depuis des entités non initialisées (ADR-0128 `Proposed`) ; 6475 tests, 0 échec. Le jeu pointe dessus.
- **Jeu**, branche `chantier/rgce-worlds-as-assets` (depuis `remaster` `170f41c`) : les cinq mondes (`Worlds/FrontEnd.world`, `Worlds/Race/Track*.world`, `Worlds/CarSelection.world`) et `Entities/PlayerCar.entity` sont écrits par `RgceAssetCooker --worlds` depuis `RaceWorldTemplates`, catalogués, ouverts par l'éditeur, et chargés par le jeu (ADR-0042 `Proposed`). L'éditeur réenregistre les cinq mondes sans perte ; l'enregistrement de la voiture depuis l'éditeur lui-même reste à faire par l'auteur (O2). Le ciel d'une course vient de l'id de cubemap de son monde ; la voiture est créée depuis son asset au chargement d'une course.
- **Banc** : référence `artifacts/worlds-as-assets/m1/ref/` ; verdict de parité `artifacts/worlds-as-assets/scripts/parity.py` et `slice_check.py <tranche>` ; rejeux `slice_runs.sh <tranche>`. Le banc dépend des deux fichiers de réglages de l'utilisateur (`front-end-options.json`, `display-settings.json`), dont les empreintes sont notées en M1 et contrôlées avant chaque rejeu.
- **Après un changement** des constructeurs, d'une piste ou du placement du décor : `RgceAssetCooker --worlds`, puis `python scripts/generate_rgce_content_assets.py`, puis `RgceAssetCooker --worlds --verify`.
- **État des branches (2026-11-19)** : poussés une première fois ce jour par le plan d'intégration du moteur (`origin/main` = `f82f213fc`, `origin/remaster` = `0ee00f1`, contrôlés par `git ls-remote`). Puis, dernière étape du plan `remote-path-segments` du moteur (sa T4.2) : `main` du moteur est avancé, en avance rapide, sur `01cdf483f`, `remaster` du jeu sur le commit qui porte cette ligne, et les deux sont poussés, moteur d'abord, par `artifacts/push-main-remaster.ps1` (approbation de l'auteur du 2026-11-19, « Approuvé »). Cette ligne est écrite avant ces gestes : lue sur `origin/remaster`, elle prouve qu'ils ont eu lieu ; lue seulement en local, `git ls-remote origin remaster` dit ce qu'il en est. Les plans `entity-asset-remote`, `origin-main-integration-2` et `remote-path-segments` du moteur sont archivés.
- **Intégration d'`origin/main` du moteur (2026-11-19)** : 197 commits arrivés d'ailleurs (éditeur de cutscenes, question d'enregistrement pour tout document modifié) sont fusionnés dans la ligne locale du moteur (plan `CasaEngine/ai-agent/tasks/archive/origin-main-integration-2-tasks.md`), le pointeur du jeu suit (`ceb0898`). Le jeu compile sans adaptation ; la parité est rejouée sur ce runtime : 76 images identiques octet pour octet à la référence de M1, export et audits identiques (`artifacts/worlds-as-assets/integration/slice_check.txt`, `RESULT: PASS`). **Numéros d'ADR du moteur** : les décisions citées dans ce document et dans le dépôt sous « ADR-0128 » (écriture d'un monde hors ligne) et « ADR-0129 » (pilotage des assets `.entity`) portent maintenant les numéros **0144** et **0145** ; `origin/main` avait d'autres décisions sous les anciens numéros. Les documents du jeu ne sont pas réécrits.
- **Après le push du 2026-11-19 (décisions de l'auteur du même jour)** : les ADR du moteur 0144 (écriture d'un monde hors ligne, citée ici sous 0128) et 0145 (pilotage des assets `.entity`, citée sous 0129) sont **acceptées** ; le plan d'intégration du moteur est archivé. **Le pilotage de l'éditeur refuse maintenant tout chemin dont un segment finit par un point ou un blanc** (plan du moteur `CasaEngine/ai-agent/tasks/archive/remote-path-segments-tasks.md`, correctif `40681136e`) : avant lui, une jonction nommée comme un dossier du projet suivi d'une espace laissait une référence d'asset, `world.open` ou `--open-asset` lire hors du projet. Le jeu n'est pas touché : il ne référence pas `CasaEngine.Editor`, aucun fichier du runtime ne change (donc pas de rejeu de la parité), `dotnet build RacingGame.slnx` à 0 erreur, M9 rejouée (31 contrôles sur 31, fichier identique à `artifacts/entity-asset-remote/m9/saved-1.entity`).
- **Laissés à l'auteur** (points ouverts du plan) : O1, validation des ADR-0041 et 0042 du jeu (aucune acceptée pour l'instant, réponse du 2026-11-19 ; l'ADR du moteur citée sous 0128 est acceptée, voir ci-dessus ; l'avance de `main` et de `remaster` et le push sont faits) ; O2, clos le 2026-11-19 : le pilotage de l'éditeur a été étendu dans le moteur (plan `CasaEngine/ai-agent/tasks/archive/entity-asset-remote-tasks.md`, ADR-0129 `Proposed`) et l'éditeur enregistre `PlayerCar.entity` (tranche M9) ; le fichier enregistré diffère de celui de l'outil par huit valeurs du `local_transform` de `BodyVisual`, posées par l'initialisation de `LegacyCarVisualComponent` ; l'auteur a admis cet écart (le fichier de l'outil reste la référence) ; O3, regarder la planche du décor à la graine 1 ; O4, l'éditeur écrit dans un monde le viewport d'une caméra à la taille de sa fenêtre ; O5, décidé le 2026-11-19 : le code (les constructeurs) fait foi tant que le projet de l'éditeur n'est pas validé par rapport à l'original ; O6, levé le 2026-11-19 (les quatre dossiers de copie restés hors du dépôt ont été supprimés à la demande de l'auteur) ; O7, constats mineurs de la vérification finale. Suite du chantier : S7 de `rgce-editor-project-tasks.md`.

## 15. Contrôle de l'éditeur et clôture du projet éditeur : S7 (2026-11-21)

Plan : `ai-agent/tasks/rgce-editor-project-tasks.md`, Phase 7 (T7.1 à T7.8, décisions D14 à D16 de l'auteur), branche `chantier/rgce-editor-closure` depuis `remaster` `5e5d17a`. Le moteur ne change pas (pointeur `01cdf483f`). Le 2026-11-22, à la demande de l'auteur (« Avance et push »), `remaster` est avancé en avance rapide de `5e5d17a` au sommet de cette branche (le commit qui porte cette ligne), et son push est lancé juste après par `artifacts/push-main-remaster.ps1` ; l'état distant se relit par `git ls-remote origin refs/heads/remaster` (relevé après le push : `3e33238`). Relevé au même moment : `origin/main` du moteur est à `164f8d680`, 85 commits devant le `main` local et le pointeur du jeu (`01cdf483f`), poussés depuis un autre poste ; ni le `main` local ni le pointeur ne sont avancés dessus, et le jeu n'a pas été essayé sur ces commits.

- **Deux contrôles versionnés** : `scripts/check_editor_opens_assets.py` ouvre chaque asset du catalogue dans l'éditeur, un lancement par asset ; `RgceAssetCooker --roundtrip` recharge et réenregistre hors de l'éditeur les assets éditables et lit l'en-tête des autres. Leur mode d'emploi est dans `RacingGameCasaEngine/Assets/README.md`, section « Checking the project in the editor ».
- **Mesures** : les 622 assets s'ouvrent ; les 16 composants du jeu proposables le sont ; les 372 assets éditables se réenregistrent sans perte et les 250 autres ont un en-tête lisible ; l'éditeur piloté modifie, enregistre et rétablit un matériau, un son, un écran, la voiture et un monde sans autre écart que ceux déjà admis.
- **Un défaut trouvé et corrigé** : depuis la fusion du moteur du 2026-11-19, un type de script ne se résout plus que par son nom complet ; les neuf `<Écran>.design.json` nommaient leur modèle de vue par son nom court, et l'aperçu des écrans dans l'éditeur n'avait plus ses données de conception. Corrigé dans les neuf fichiers (`14bc77c`). Le contrôle d'ouverture ne l'a montré que par ses avertissements : il faut les lire.
- **Le jeu** : parité identique à la référence de M1 après la correction (76 images, export, audits de voitures).
- **Verrou de lancement** : deux sessions ont travaillé en même temps ; avant tout lancement du jeu ou de l'éditeur, un lanceur prend `D:/development/rgce-run.lock` par création exclusive, le relit, et ne le supprime que s'il porte encore sa ligne.
- **Limites connues des contrôles** : un `.gltf` sans maillage ; l'enregistrement d'une texture, d'un modèle ou d'un sprite depuis l'éditeur lui-même ; un avertissement qui ne nomme pas l'asset.
- **Vérification indépendante de clôture** : CONFIRMED sur les neuf affirmations (contrôles rejoués sur un échantillon de son choix avec ses propres témoins, 76 images recalculées, un genre du banc rejoué), quatre remarques P4 notées dans le plan. La copie de travail `D:/development/rgce-s7/` est supprimée.
- **Avertissements du moteur, à lui signaler** : à l'ouverture de tout projet qui a une DLL de gameplay, « Script assembly context is still alive after unload… » et « The previous script assembly could not be fully unloaded… ».

## 16. Le jeu sur le moteur d'`origin/main` : caméras simples (2026-11-22)

Plan : `ai-agent/tasks/rgce-engine-simple-cameras-tasks.md`, approuvé par l'auteur le 2026-11-22 (mode AUTO), branche `chantier/rgce-engine-simple-cameras` depuis `remaster` `3e33238`. **Rien n'est poussé ; `remaster` n'est pas avancé** : il reste à `3e33238`, égal à `origin/remaster`.

- **Moteur** : le `main` local est avancé, en avance rapide et sans commit, sur `origin/main` `164f8d680` (85 commits arrivés d'un autre poste : caméras simples, sprites dessinés avec leur transformation, politique d'exécution par monde) ; le sous-module est sur la branche `chantier/rgce-on-origin-main-4`, au même commit. Ses tests sur ce poste : 8533, 0 échec.
- **Ce que le moteur a retiré** : `CameraLookAtComponent`, que toutes les caméras du jeu utilisaient (ADR-0149 du moteur). Un fichier qui la nomme encore se charge sans caméra.
- **Le jeu** : toutes ses caméras sont le `PerspectiveCameraComponent` du moteur, posé par sa transformation ; le jeu n'a pas de classe de caméra à lui (ADR-0045 `Accepted`, décision de l'auteur du 2026-11-22). Les quatre mondes à caméra sont recuits ; `GameplayExecutionPolicy` reçoit son nouveau champ obligatoire dans `RacingGameCasaEngineGame`.
- **Mesure en deux étapes**, chacune rejouée deux fois : avec l'ancienne formule de vue gardée dans une classe du jeu (`20e1aff`), les 76 images sont identiques à l'octet à la référence de M1 ; avec la caméra du moteur (`8d31748`), 70 images sur 76 diffèrent, d'un niveau sur 255 pour l'essentiel, sans objet ni ombre déplacés (décalage ajusté de 0,0005 pixel en médiane, 0,028 au plus). Export de scène et audits de voitures identiques à M1 dans les deux étapes. Rapport : `artifacts/engine-simple-cameras/b-measure/report.md`.
- **Banc : nouvelle référence des images**, `artifacts/worlds-as-assets/e2/ref/` (`parity.py <racine> --ref worlds-as-assets/e2/ref`, ou `slice_check.py <tranche> --ref worlds-as-assets/e2/ref`). `m1/ref/` reste en place mais n'est plus atteignable à l'octet ; l'export et les audits de voitures se comparent toujours à M1. **Une branche encore basée sur le moteur `01cdf483f` (celle du rendu) se juge toujours contre `m1/ref`.**
- **Éditeur du nouveau moteur** : les 622 assets s'ouvrent, sans avertissement nouveau ; aller-retour hors éditeur 622 sur 622 ; les 16 composants du jeu proposables le sont ; `Worlds/FrontEnd.world`, modifié, enregistré et rétabli dans l'éditeur, ne diffère du dépôt que par `view_distance` et `viewport` de la caméra.
- **Verrou de lancement** : `scripts/check_editor_opens_assets.py` reprend le verrou aussitôt relâché et peut priver une autre session de créneau pendant tout son rejeu (arrivé le 2026-11-22, une demi-heure) ; une courte attente après chaque relâchement serait utile (non faite).
- **Vérification indépendante de clôture** : CONFIRMED sur les cinq critères (tests du moteur rejoués, empreintes et chiffres des images recalculés, deux genres du banc rejoués identiques à `e2/ref`, six ouvertures et l'aller-retour rejoués, quatre témoins à lui tous détectés), trois remarques P4 notées dans le plan. La copie de travail `D:/development/rgce-e4/` est supprimée.
- **Demandé par l'auteur le 2026-11-22 (« Oui fais tout ca »)** : l'ADR-0045 passe en `Accepted` ; `remaster` est avancé sur `chantier/rgce-engine-simple-cameras` puis poussé (rien à pousser côté moteur : le commit `164f8d680` que le jeu référence est sur `origin/main`) ; la réunion avec les branches de rendu est confiée à la session de rendu.
- **Moteur, constaté au moment du push** : `origin/main` du moteur a reçu 8 commits de plus (`164f8d680` vers `aac8911cf`, la portée de profondeur d'une caméra gardée quand elle rejoint un monde, avec son ADR et une scène d'exemple). Ils ne sont pas intégrés ici : le `main` local du moteur et le sous-module restent à `164f8d680`, et le jeu n'est mesuré que sur ce commit.
- **Reste à faire** : réunir ce travail avec les branches de rendu (`chantier/rgce-render-fidelity` du jeu et `chantier/render-fidelity` du moteur), qui partent du moteur `01cdf483f` : leurs caméras devront suivre le même passage, et leurs images se jugeront alors contre `e2/ref`.

## 17. Le jeu sur le moteur à `aac8911cf` : plans de profondeur des caméras (2026-11-22)

Plan : `ai-agent/tasks/rgce-engine-camera-depth-range-tasks.md`, approuvé par l'auteur le 2026-11-22 (« Approuvé AUTO »), branche `chantier/rgce-engine-camera-depth-range` depuis `remaster` `6e8424d`. **Rien de ce plan n'est poussé ; `remaster` n'est pas avancé.**

- **Moteur** : le `main` local et le sous-module (branche `chantier/rgce-on-origin-main-4`) sont avancés, en avance rapide et sans commit, de `164f8d680` à `aac8911cf` (8 commits arrivés d'un autre poste). Ses tests sur ce poste : 8562, 0 échec.
- **Ce qui change dans le moteur** (ADR-0153 du moteur) : quand une caméra rejoint un monde, elle garde ses plans proche et lointain s'ils sont valides (proche > 0, lointain > proche) ; sinon elle reçoit 1 et 1000, avec un avertissement sauf si les deux valent 0. Avant, ils étaient toujours remis à 1 et 1000. Pas de changement de format.
- **Le jeu ne change pas** : ni code, ni fichier de `Content`. Ses quatre mondes à caméra portent des plans à zéro, donc 1 et 1000 comme avant ; le carrousel et les vues de référence règlent leurs plans par code après l'entrée dans le monde. La recuisson des mondes écrit 0 fichier.
- **Mesures** : banc `slice_check.py e5 --ref worlds-as-assets/e2/ref`, `RESULT: PASS` (76 images identiques à l'octet à `e2/ref`, export et audits de voitures de M1, aucun avertissement) ; éditeur : 22 ouvertures sur 22 (les 7 mondes, la voiture, un asset par autre genre) sans avertissement nouveau, aller-retour 622 sur 622 et cinq témoins, échantillon piloté sur `Worlds/FrontEnd.world` aux cinq mêmes écarts de caméra qu'avant. **La référence du banc reste `artifacts/worlds-as-assets/e2/ref`.** Les 622 ouvertures et le contrôle des composants proposables n'ont pas été rejoués (point P2 du plan).
- **Documents** : `RacingGameCasaEngine/Assets/README.md` et `scripts/RgceAssetCooker/README.md` disent ce que le moteur garde des plans d'un fichier. **La ligne 31 de l'ADR-0042 décrit le moteur d'avant `aac8911cf`** (« the camera's initialization then overwrites the size, the depths and the distance at every load ») : l'ADR n'est pas réécrite ; depuis ce commit, les plans valides d'un fichier sont gardés.
- **Point ouvert, laissé à l'auteur** (O1 du plan) : en course, la caméra du jeu rend entre 1 et 1000, les valeurs par défaut du moteur ; l'original rend entre 0,5 et 1750 (`RacingGameOriginal/Core/Graphics/BaseGame.cs:47-48`), que seuls le carrousel et les vues de référence reprennent. Depuis l'ADR-0153 du moteur, ces plans pourraient s'écrire dans les mondes ; ce serait un changement d'image.
- **Vérification indépendante de clôture** : CONFIRMED sur les cinq critères (tests du moteur rejoués, empreintes des 152 images recalculées, un genre du banc rejoué identique à `e2/ref`, trois témoins à lui tous détectés, dont un monde aux plans non valides qui fait bien sortir l'avertissement du moteur), trois remarques P4 notées dans le plan. La copie de travail `D:/development/rgce-e5/` est supprimée.
- **Demandé par l'auteur le 2026-11-22 (« Avance et pousse »)** : `remaster` est avancé sur `chantier/rgce-engine-camera-depth-range` puis poussé (rien à pousser côté moteur : `aac8911cf` est sur `origin/main`).
- **Reste à l'auteur** : décider du point ouvert ci-dessus.

## 18. Écarts de rendu restants entre le portage et l'original (2026-11-21 et 22), réunis avec le moteur des caméras simples (2026-11-22)

Plans : `ai-agent/tasks/rgce-render-fidelity-tasks.md` (F0 à F8) et, dans le moteur, `CasaEngine/ai-agent/tasks/render-fidelity-tasks.md` (T0 à T6). Approuvés par l'auteur le 2026-11-21, exécutés en mode autonome avec pause sur toute question. Chaque tranche relue avant exécution, chaque réglage choisi par une règle écrite et figée avant sa mesure ; vérifications indépendantes **CONFIRMED** sur les tâches du moteur T1, T4 et T5 et sur les tranches du jeu F2 et F6 (F3, que la règle du plan n'y soumettait pas, est couverte par la vérification finale) ; vérifications finales d'ensemble du moteur (T6) et du jeu (F8), **CONFIRMED**. Rien n'est poussé par ce chantier, qui n'a avancé ni `main` du moteur, ni `master`, ni `remaster` du jeu.

- **Moteur**, branche `chantier/render-fidelity` (depuis `origin/main` `01cdf483f` ; **`origin/main` `aac8911cf` y est fusionné depuis le 2026-11-22**, commit `9e72d34c5`, voir « Réunion » ci-dessous) : trois évolutions optionnelles, sans effet par défaut : clé `ambient_color` de `lit-pbr` (ADR-0154), projection en perspective de l'ombre directionnelle depuis une lumière virtuelle, avec profondeur linéaire et point visé d'exécution (ADR-0155), réglages `brightness`, `contrast`, `color_offset` de la chaîne de couleur (ADR-0156) ; 8458 tests avant la fusion, 8706 après, 0 échec. Les trois ADR sont `Proposed`. Le jeu pointe sur la tête de la branche.
- **Jeu**, branche `chantier/rgce-render-fidelity` (depuis `remaster` ; **`remaster` `4fc96a5` y est fusionné depuis le 2026-11-22**) :
  - ambiant plat de l'original sur le terrain (ADR-0043) et sur cinq familles de matériaux du décor et le sol de la ville (ADR-0044), sans la lumière du ciel ;
  - ombre du monde de course projetée en perspective comme l'original, visée devant la voiture par le composant `RaceShadowFocusComponent` de `RaceRoot` (ADR-0046) : carte de 2048, sans biais de normale, biais de profondeur 0,002, fondu sur le cinquième de la demi-largeur.
- **Mesure contre l'original**, 15 vues en `linear` (`nopost`) : écart moyen par canal **15,039 -> 12,772** (terrain 14,374 ; décor 14,131 ; ombre 12,772) ; vues de tunnel 12,844 -> 12,471 ; sondes tenues 20 / 2 / 27 / 3 -> **27 / 3 / 30 / 3** (critères 1 à 4, sur 34 / 4 / 33 / 3). En `legacy` : 19,793 -> 14,134, sondes 4 / 0 / 27 / 3 -> 19 / 0 / 30 / 3. Contre l'original avec son post-traitement : 31,648 -> 28,920. La fenêtre de l'auteur pour la luminance des tunnels (ADR-0036) est tenue (29,15).
- **Mesuré et non appliqué** : la rotation par pixel du filtre d'ombre (T2 + F4 : ne compile pas en `ps_3_0` sous sa forme à garde, gain nul à la mesure ; décision de l'auteur) ; le glow (F7 : onze candidats de luminosité, de contraste, de décalage de couleur et de bloom contre l'original complet, aucun éligible ; décision de l'auteur). L'option « effets » du joueur reste sans effet.
- **Non fait, reporté par l'auteur** : le soleil et son halo (T3 du moteur, F5 du jeu). Ils attendent un audit du cycle de vie des composants du moteur (34 défauts relevés en lecture seule, rapports dans `artifacts/component-lifecycle/` du worktree du chantier ; brief de la session d'audit : `BRIEF-session-audit.md` au même endroit). Le détail de T3 est écrit et relu dans le plan du moteur.
- **Banc** : référence de l'état réuni `artifacts/render-reunion/r5/ref/` (15 vues et tunnel dans les deux modes, interface, audit ; adoptée par l'auteur le 2026-11-22) ; `artifacts/render-fidelity/f6/ref/` reste la référence du travail de rendu sur l'ancien moteur ; le banc pose maintenant le point visé de l'ombre de chaque vue depuis la voiture du fichier des vues (`car.position`, `car.direction`). Scripts sous `artifacts/render-fidelity/scripts/` (rejeux `slice_runs.sh`, parité `parity.py`, mesures `measure_base.py`, `measure_shadow.py`, `measure_shadow2.py`, `measure_glow.py`, verrou de lancement `lock.sh` et `lock_patient.sh`). Les sorties du chantier sont copiées dans `artifacts/render-fidelity/` du checkout principal, celles de la réunion (scripts `state.sh`, `runs.sh`, `parity.py`, `measure_base.py`, `measure_images.py` sous `artifacts/render-reunion/scripts/`) dans `artifacts/render-reunion/`.
- **Après un changement** des réglages d'ombre ou de couleur du monde de course (`RaceWorldTemplates`) : `RgceAssetCooker --worlds`, puis `--worlds --verify`.
- **Laissés à l'auteur** (points ouverts des deux plans) : validation des ADR 0043, 0044, 0046 du jeu et 0154, 0155, 0156 du moteur ; O9 (une phrase de l'ADR-0043) ; O10 (facteur d'ambiant du décor au bord de sa grille) ; O11 (pénombre en paliers, absente des vues du banc) ; O14 (ombre en perspective non contrôlée en mouvement : un bord d'ombre peut ramper, la carte n'étant pas recalée sur ses texels ; ombre manquante en travers de la route de `Beginner-sector-50`, cause inconnue) ; O15 (glow non reproduit : l'aspect de l'original tient, par hypothèse, au flou radial, au fondu de bord et au flou doux) ; O16 (lens flare après l'audit) ; dans le moteur O7 (test audio instable), O8 (limite de constantes de `LitPbr.fx` en `ps_3_0`), O10 et O11 (remarques mineures des vérifications) ; l'avance de `main` du moteur et de `remaster` et le push sont faits le 2026-11-23 (section 19).
- **Réunion avec le moteur des caméras simples (2026-11-22).** Plans : `ai-agent/tasks/rgce-render-reunion-tasks.md` (R0 à R6) et, dans le moteur, `CasaEngine/ai-agent/tasks/archive/render-fidelity-origin-main-tasks.md` (E0 à E3), approuvés par l'auteur le 2026-11-22. Par fusion, sans rebase :
  - **moteur** : `origin/main` `aac8911cf` (caméras simples, plans de profondeur des caméras) fusionné dans `chantier/render-fidelity` (commit `9e72d34c5`) ; les trois ADR du rendu renumérotées 0146 → 0154, 0147 → 0155, 0148 → 0156 ; seules adaptations à la main : quatre lignes de tests qui nommaient `ArcBallCameraComponent` ; 8706 tests, la liste attendue (celle d'`origin/main` plus les 144 noms ajoutés par le travail de rendu), 0 échec ; aucun shader changé par la fusion ;
  - **jeu** : ADR de l'ombre en perspective renumérotée 0045 → 0046 (`remaster` porte sous 0045 le passage aux caméras du moteur) ; `remaster` fusionné en deux temps, `6e8424d` (le commit mesuré) puis sa tête `4fc96a5` (à la demande de l'auteur) ; conflits : pointeur du moteur, ce fichier, l'index des ADR ; les mondes de course recuits depuis les gabarits fusionnés portent la caméra `PerspectiveCameraComponent` de `remaster`, les réglages d'ombre et le composant `RaceShadowFocusComponent` du travail de rendu ;
  - **preuve en trois temps** : le jeu de `remaster` sur `aac8911cf` rend les 76 images de `worlds-as-assets/e2/ref` à l'octet ; sur le moteur fusionné aussi, avec les shaders du travail de rendu en service (le travail de rendu du moteur est sans effet tant qu'on ne s'en sert pas) ; l'état réuni mesure contre l'original **12,773** sur les 15 vues `linear` (12,772 sur l'ancien moteur), tunnels 12,471, 28,921 contre l'original avec son post-traitement, 14,133 en `legacy`, sondes **27 / 3 / 30 / 3** inchangées, luminance des tunnels 29,15 ;
  - **images** : 70 des 76 images de l'état réuni diffèrent de `render-fidelity/f6/ref`, par le grain fin que le nouveau calcul de vue du moteur donnait déjà au jeu sans travail de rendu (`e2/ref` contre `m1/ref`) : écart moyen par vue de 0,03 niveau, 0,21 au plus (`Beginner-sector-20`, sur le pavé éclairci par l'ambiant) ; sur la planche de cinq vues et les trois feuilles de différences regardées, aucune ombre ni aucun objet déplacé (les autres images n'ont pas été regardées une à une). L'auteur a adopté `artifacts/render-reunion/r5/ref` comme référence (« je mesure, vous décidez ») ;
  - export de scène (enregistrements de dessin), audits de voiture et point visé de l'ombre identiques à ceux de la clôture du travail de rendu ; la boîte englobante de `PlayerCar` dans l'export est celle de `remaster`.

## 19. Le travail de rendu sur le moteur d'`origin/main` `f1676b747` (2026-11-23)

Demande de l'auteur du 2026-11-23 : « Fusionne puis pousse », après le constat que `origin/main` du moteur (`f1676b747`) avait 5 commits absents de la branche de rendu, ce qui empêchait de la pousser en avance rapide.

- **Moteur** : branche `chantier/render-fidelity-on-f1676b747`, `abcb2942b` = fusion sans conflit de `origin/main` `f1676b747` (vitesse gardée aux points de passage de la navigation, démo d'animation squelettique) dans `chantier/render-fidelity` `dab2b7858`. Aucun fichier du travail de rendu ne change ; seuls `CharacterControllerNavigationDriverComponent.cs`, son test et la démo arrivent, que le jeu n'utilise pas.
- **Jeu** : branche `chantier/rgce-render-on-engine-f1676b747`, depuis `chantier/rgce-render-fidelity` `4e6d462` ; `5abc869` ne change que le pointeur du moteur. Ni code ni `Content` du jeu ne change.
- **Mesures** (sorties hors version sous `artifacts/render-on-engine-f1676/` et `artifacts/worlds-as-assets/f1676/`) : shaders régénérés depuis les sources (même méthode que `state.sh` du plan de réunion), 18 shaders aux empreintes de `r5` ; quatre builds à 0 erreur ; tests du moteur 8708 réussis, 0 échec ; recuisson des mondes : 0 fichier écrit, contrôles de l'outil à 0 ; banc : 76 images identiques à l'octet à `artifacts/render-reunion/r5/ref` entre `-a`, `-b` et la référence, sans avertissement ; export de scène identique à celui de `r5` hors l'horodatage ; audits de voitures identiques à ceux de `r5`. **La référence du banc reste `r5/ref`.**

## 20. La caméra de course de l'original (2026-11-23 au 2026-11-30)

Plan `ai-agent/tasks/rgce-original-race-camera-tasks.md`, approuvé par l'auteur le 2026-11-23 (AUTO), ADR-0047 (`Proposed`). Travail dans le worktree `.claude/worktrees/rgce-original-race-camera`, branche `chantier/rgce-original-race-camera`, partie de `remaster` `cb078b6`. **Rien n'est poussé.**

- **Caméra** : champ π/2, plans 0,5 et 1750 dans les mondes de course recuits ; `ChaseCameraRigComponent` suit la poursuite, la descente de départ (rejouée sur le compte à rebours de 3 s) et l'orbite de fin de l'original. Écart d'image moyen contre l'original sur les 18 vues de poursuite : 51,8 → 17,9 (`nopost`).
- **Moteur** : la nouvelle caméra changeait les palmiers des vues de référence. Cause trouvée : la passe d'ombre lisait le masque alpha avec le sampler laissé par le dessin précédent, et les premiers dessins des palmiers laissaient une trace invisible depuis OpenGL (point O6 du plan). La correction, sur décision de l'auteur (« Corriger le moteur »), est le commit `61b7a99b7` sur la branche du moteur `chantier/shadow-mask-sampler`, depuis `origin/main` `1dc1d3ca0`, dans le sous-module du worktree. Le jeu pointe dessus. Il faut que ce commit arrive dans `main` du moteur avant toute fusion du jeu.
- **Banc** : nouvelle référence `c1`, adoptée par l'auteur le 2026-11-30 :
  - vues de référence et tunnels de `r5f` (T1.1 rendu sur le moteur corrigé ; 5 vues sur 15 diffèrent de `r5`, aux bords des ombres de feuilles) ;
  - interface, audits, export et audits de voitures de `t25`.
  `c1` ne vit que dans `artifacts/original-race-camera/` du worktree, hors version. Le juge du checkout principal (`artifacts/render-on-engine-f1676/judge.py`) vise encore `r5`.
- **Laissés pour plus tard** : les effets de choc (O1) ; l'orientation de la voiture du portage, qui garde la direction de la route alors que l'original garde son haut (O5, 6,7 à 13,4 mrad au départ).
- **Clôture (2026-11-30)** : vérification indépendante **CONFIRMED** (E0 à E6). Constats laissés à l'auteur : l'écart de 9,5 et 6,2 mm des vues de descente (F1) ; deux formulations de l'ADR-0047 à préciser quand il la validera (F2, F3). Pour fusionner :
  1. `main` du moteur avance à `61b7a99b7` ;
  2. `remaster` avance à la tête de `chantier/rgce-original-race-camera` ;
  3. on pousse, à la demande de l'auteur ;
  4. `c1` est copié dans `artifacts/` du checkout principal.
- **Fusion et push (2026-11-30)**, à la demande de l'auteur (« Fusionner puis pousser », puis « Adopter et pousser ») :
  - **Moteur** : `origin/main` `756c50a09` (63 commits) fusionné avec la correction, d'où `160c8566c` ; 9100 tests réussis.
  - **Jeu** : `3654299` pointe dessus. Les images changent d'un niveau sur quelques centaines de pixels, à cause de l'échantillonnage « seamless » de l'irradiance arrivé en amont.
  - **Référence du banc** : `c2` (`artifacts/original-race-camera/c2/` du worktree), copie de `m1`, adoptée par l'auteur.
  - **Branches** : `main` du moteur avance à `160c8566c` et `remaster` à la tête de `chantier/rgce-original-race-camera`, puis les deux sont poussés.
  - **Fait le 2026-11-30** : `c2` copiée dans `artifacts/` du checkout principal, et le juge de `artifacts/render-on-engine-f1676/` y a été pointé. La référence a changé depuis (`c3`, puis `c4`).

## 21. Le soleil et son lens flare de l'original, occulté par le moteur (2026-11-30 au 2026-12-02)

Plan `ai-agent/tasks/archive/rgce-lens-flare-tasks.md`, approuvé par l'auteur le 2026-11-30 (AUTO), complété le 2026-12-02 (G7, G8) ; plan du moteur `CasaEngine/docs/tasks/lens-flare-tasks.md` (phases L et M). ADR du jeu 0048 et 0049, du moteur 0261 et 0262 (numérotées 0186 et 0187 jusqu'au 2026-12-02), toutes `Proposed`. Travail dans le worktree `.claude/worktrees/rgce-render-fidelity-bffbce`, branche `chantier/rgce-lens-flare`, partie de `remaster` `8bb5831` et fusionnée avec `chantier/rgce-component-lifecycle` ; moteur sur `chantier/lens-flare` (tête `adb077ad9`). **Rien n'est poussé.**

- **Soleil** : une entité `Sun` dans les trois mondes de course porte le `LensFlareComponent` du moteur avec les 17 éléments, les 7 textures (cuites en `Texture.*`, échantillonneur `LinearClamp`), la position, les tailles et les fondus de `LensFlare.cs` de l'original (ADR-0048). Le flare de l'original n'a pas d'occlusion : il traverse le décor.
- **Tunnels** : la coupure en tunnel de l'original (composant `RaceSunTunnelComponent`) ne s'appliquait pas aux vues du banc, qui ne posent que la caméra. Sur décision de l'auteur (« Occlusion moteur »), le moteur occulte le flare par requêtes d'occlusion GPU (ADR-0262, désactivée par défaut) ; le soleil du jeu l'active (`OcclusionSize` 0,2, `OcclusionFadeSpeed` 6,3), et la coupure est retirée (ADR-0049).
- **Mesure** (`lf-g8`, script figé `artifacts/original-race-camera/scripts/measure_occlusion.py`) : tunnels identiques aux images sans soleil, `E` des tunnels revenu à sa valeur sans soleil (linéaire `full` 14,744) ; flare entier là où le soleil est visible ; effacé là où le décor le cache (palmes, immeubles), contrairement à l'original : `E` en légère hausse contre le flare sans occlusion (15 vues linéaire `full` 28,329 → 28,360), noté, pas compensé.
- **Banc** : nouvelle référence `c3` (`artifacts/original-race-camera/c3/`, hors version), copie de `lf-g8`, adoptée par l'auteur le 2026-12-02 ; les images d'audit de piste y sont jugées par encadrement seulement (l'audit photographie 250 ms après la pose, avant la fin du fondu). Les scripts du banc la prennent par défaut.
- **Clôture (2026-12-02)** : vérification indépendante **CONFIRMED** (rejeu des vues et tunnels `linear`, des poursuites et des vues de coupure identique à `c3` et `lf-g8` à l'octet ; mondes, ADR et chiffres concordants).
- **Fusion (2026-12-02)**, à la demande de l'auteur (« fusionne et pousse, moteur d'abord », plan `ai-agent/tasks/rgce-lens-flare-push-tasks.md`) : `origin/main` du moteur `8aba75973` (restructuration de la documentation : `ai-agent/` passe dans `docs/`, ADR rétro-saisies 0173 à 0247) fusionné dans `chantier/lens-flare` ; nos ADR du cycle de vie et du lens flare renumérotées 0248 à 0262 ; le jeu pointe sur la fusion, banc identique à `c3`. Push par `artifacts/push-main-remaster.ps1`, moteur d'abord (P5 du plan).
- **Poussé le 2026-12-03** par `artifacts/push-main-remaster.ps1`, moteur d'abord, après une vérification indépendante CONFIRMED : `origin/main` du moteur = `52b2af8e5` (48 commits), `origin/remaster` = `8928c33` (16 commits), relevés par `git ls-remote`. La tête du moteur citée plus haut (`adb077ad9`) est celle d'avant la fusion. Puis trois avis mineurs du vérificateur corrigés (lien de l'index des audits du moteur, note datée sur O7 du plan du cycle de vie, script de contrôle de contenu) : moteur `a5503a5df`, poussé avec le jeu qui y pointe.
- **Reste à l'auteur** : valider les ADR 0048, 0049 du jeu et 0248 à 0262 du moteur. Hors périmètre : le flare dans les menus (O2).

## 22. Le jeu sur le moteur d'`origin/main` `2a872be57` (2026-12-23)

Plan `ai-agent/tasks/rgce-engine-2a872be57-tasks.md`, approuvé par l'auteur le 2026-12-23 (AUTO). Travail dans le worktree `.claude/worktrees/rgce-original-race-camera`, branche `chantier/rgce-engine-2a872be57`, partie de `remaster` `0072b12`. **Poussé le 2026-12-23** à la demande de l'auteur : `origin/remaster` = `125b8e2` (`git ls-remote`) ; le moteur `2a872be57` était déjà sur son `origin/main`.

- **Fusion** (`b8795e0`) : `origin/chantier/rgce-render-on-engine-f1676b747` rejoint la ligne de `remaster`, avec la lecture glTF par le lecteur unique du moteur, dans le cuiseur. Son ADR, numérotée 0047 des deux côtés, devient ADR-0050.
- **Moteur** (`2b1238c`) : `a5503a5df` → `2a872be57` (686 commits), MGUI `8e119b83`. Aucun code du jeu à changer au-delà de la fusion ; 12917 tests du moteur réussis.
- **Banc** : nouvelle référence `c4` (`artifacts/original-race-camera/c4/` du worktree, hors version), adoptée par l'auteur le 2026-12-23. Contre `c3` : les lignes pointillées des arêtes du ciel ont disparu, le chrono de `ui-race-hud` affiche un centième de plus, et un grain change ailleurs, presque toujours d'un niveau, jusqu'à 17 sur quelques pixels. Vérification indépendante : code, builds et banc CONFIRMED ; quatre formulations corrigées. Scripts : `artifacts/engine-2a872be57/scripts/`.
- **Suite demandée par l'auteur** : passer le jeu à OpenSpec, comme le moteur.
- `c4` est copiée dans `artifacts/original-race-camera/` du checkout principal.
- **Reste à l'auteur** : validation des ADR `Proposed`.

## 23. Le jeu passe à OpenSpec (2026-12-23)

Plan `ai-agent/tasks/rgce-openspec-adoption-tasks.md`, approuvé par l'auteur le 2026-12-23 (AUTO), ADR-0051. Branche `chantier/rgce-openspec-adoption`, partie de `125b8e2`. **Rien n'est poussé.** Aucun code, asset ni image ne change : la référence du banc reste `c4`.

- Un nouveau chantier est un changement dans `openspec/changes/`. Règles : `AGENTS.md` et `openspec/config.yaml`.
- Quatre specs décrivent le jeu actuel : `race-camera`, `race-rendering`, `screens-and-hud`, `asset-cooking` (71 exigences, contrôlées contre le code par des agents neufs).
- **Reste à l'auteur** : les points ouverts O1 à O5 du plan (défauts du jeu et textes périmés trouvés à la lecture du code), les ADR `Proposed`, le push.

## 24. Défauts trouvés à la lecture du code (2026-12-23)

Changement OpenSpec `openspec/changes/archive/2026-12-23-fix-code-reading-defects/`, approuvé par l'auteur le 2026-12-23 (AUTO). Branche `chantier/rgce-code-reading-fixes`, partie de `chantier/rgce-openspec-adoption` (§23). Recette en jeu validée par l'auteur le 2026-12-23, changement archivé le même jour : `race-camera` et `screens-and-hud` sont à jour. **Branches de chantier poussées** le 2026-12-23 à sa demande, avec `chantier/rgce-openspec-adoption` ; rien n'est fusionné dans `remaster`. Le moteur ne change pas.

- **Corrigé** : direction de la caméra libre à l'activation (F1) ; distance de la caméra en marche arrière, qui reste celle de l'arrêt, écart voulu avec l'original (ADR-0052) ; `front-end-options.json` illisible, qui n'arrête plus le jeu ; aides qui omettaient des commandes ; commentaires et guides périmés.
- **Banc** (`artifacts/engine-2a872be57/f1/`, hors version) contre `c4` : 73 images identiques sur 76 ; `ui-help`, `ui-pause` et `ui-race-finished` changent, dans leurs seules lignes de texte. Export et audits de la voiture identiques, `--smoke-frontend` sort en 0. **Nouvelle référence `c5`** (`artifacts/original-race-camera/c5/` du worktree, hors version), copie de `f1`, adoptée par l'auteur le 2026-12-23 ; les scripts de `artifacts/engine-2a872be57/scripts/` la prennent par défaut. Elle n'est pas copiée dans le checkout principal.
- **Vérification indépendante** : aucun bug ; quatre défauts de texte, tous corrigés (`c048570`, et `a0ea919` pour une formulation de l'ADR-0052, avec l'accord de l'auteur).
- **Panne au démarrage** (`NoSuitableGraphicsDeviceException`, `GL.LoadExtensions`) : très probablement l'épuisement des objets USER de la session Windows (65 536 au plus) par des `testhost` d'autres sessions. 16 lancements sur 16 ont échoué ; 52 243 objets relevés juste après. Aucun échec sur 16 sous 15 000 objets. La cause n'a pas été prouvée en la provoquant. `artifacts/code-reading-fixes/gated_bench.py <tranche>` lance le banc en attendant que ce nombre soit bas.
- **Reste à l'auteur** : fusion des deux branches dans `remaster`. Hors périmètre et non corrigés : le recul presque nul en mode simulation (2,3 mph au plus mesurés), la section « Car paint » de `RacingGameCasaEngine/Assets/README.md`.

## 25. L'échelle de vitesse de l'original (2026-12-23)

Changement OpenSpec `openspec/changes/restore-original-speed-scale/`, approuvé par l'auteur, ADR-0053. Branche `chantier/restore-original-speed-scale`, avec `chantier/rgce-editor-project` fusionnée. **Rien n'est poussé.** Le moteur ne change pas.

- **Corrigé** : les voitures avançaient 2,2 à 2,3 fois moins vite que dans l'original, et toutes plafonnaient à 12 u/s en recul. Un mph affiché vaut maintenant 0,30206 unité du monde par seconde dans les deux modes, en avant comme en recul : 275 mph font 83,07 u/s, et le recul plafonne à 131, 149 et 159 mph selon la voiture. Le mode arcade suit la loi de l'original ; les coefficients de la simulation sont réglés sur ses mesures.
- **Glissières** : la règle de l'original dans les deux modes (arrêt à 45° ou plus, glissement en dessous). La simulation ne les traverse plus.
- **Ligne de départ** : la surface de la piste est fermée. La voiture ne s'arrête plus au dernier point et, en simulation, elle ne glisse plus de 1,8 à 1,9 u vers l'avant au départ.
- **Banc de conduite** : `scripts/RgceDrivingBench` (mode d'emploi dans son README) mesure les voitures par leur déplacement, sans fenêtre. Le compteur ne prouve pas une vitesse : il annonçait 275 mph pour 36 u/s. Dernier passage complet : 1563 contrôles, 0 manqué.
- **Banc d'images contre `c5`**, sur `5a4217a` : 54 images identiques sur 76, dont toutes les vues, les tunnels et les menus. 19 images d'audit de piste diffèrent par les lignes de contrôle cachées jusqu'à F4 ; `ui-race-hud`, `ui-pause` et `ui-race-finished`, par la voiture garée, maintenant 1,90 u plus en arrière, sur le point de départ de l'original. Export identique hors de la date. Les deux audits de voiture changent, comme prévu. **La référence reste `c5`** tant que l'auteur n'adopte pas la nouvelle. Sorties : `artifacts/restore-original-speed-scale/bench/` du worktree, hors version.
- **Essai en jeu** : vitesse acceptée par l'auteur le 2026-12-23 (« vitesse ok »), sur `5a4217a`.
- **Reste à l'auteur** : l'adoption de la référence, l'accord sur la seconde valeur de frein de la simulation (`BrakeForceAtRest`), l'ajout du banc de conduite à `AGENTS.md` §5.
