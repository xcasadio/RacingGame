# Plan agent IA — Le soleil et son lens flare de l'original (F5)

Reprise de la tranche F5 de [rgce-render-fidelity-tasks.md](rgce-render-fidelity-tasks.md) (reportée le 2026-11-22 après l'audit du cycle de vie des composants du moteur), sur le jeu de `remaster` d'aujourd'hui (caméra de course de l'original, référence du banc `c2`). Le moteur fournit le composant par son plan `CasaEngine/ai-agent/tasks/lens-flare-tasks.md` (L0 à L3), écrit et relu avec celui-ci.
Les décisions D1 → D6 ci-dessous ont été arbitrées avec l'auteur le 2026-11-21, le 2026-11-22 et le 2026-11-30 : **ce plan les applique, il ne les rediscute pas**.

Ce fichier doit être mis à jour pendant le travail : l'icône au début de chaque tâche indique son statut courant.

## Objectif

Les trois courses montrent le soleil et son lens flare de l'original (17 éléments, 7 textures, positions, tailles, fondus de `RacingGameOriginal/Core/Graphics/LensFlare.cs`), par le composant du moteur, avec la coupure en tunnel du jeu original ; l'effet est mesuré contre les captures de l'original sur les vues où elles le montrent, puis l'auteur décide de la référence du banc.

Hors périmètre : occlusion (le flare de l'original traverse la géométrie) ; soleil dans les menus et le carrousel (l'original l'y dessine : `UIRenderer.cs:424-431, 509-513`) ; lissage de l'intensité dans le temps (écart 4 du moteur) ; les autres écarts de rendu.

## État vérifié du dépôt (2026-11-30)

Relevés en lecture seule dans `.claude/worktrees/rgce-original-race-camera` (`remaster` `8bb5831`, moteur `160c8566c`) ; rapports bruts copiés dans `artifacts/lens-flare/discovery/` en G0.

- **Branches** : `origin/remaster` = `8bb5831` ; `chantier/rgce-component-lifecycle` = `1e1b803` (base `cb078b6` ; deux commits : `fc482ac`, morceaux générés de la route entrés par le moteur, `RaceTrackGeneratorComponent.cs` ; `1e1b803`, pointeur `6a84475a5`). `git merge-tree --write-tree --name-only origin/remaster chantier/rgce-component-lifecycle` : un seul conflit, le sous-module `CasaEngine`. Moteur : la tête vérifiée de `chantier/component-lifecycle`, `66f47ef97` (sur la fusion `f3257d3dc` : documents et correction du son des vidéos), contient `160c8566c` et `6a84475a5`.
- **Données de l'original** (`LensFlare.cs`) : soleil relatif à la caméra en `DefaultSunPos = (2500, -22500, 15000)` (`:38-39`), soit `(2500, 15000, 22500)` dans les axes du portage `(x, z, -y)` (convention de `RaceWorldTemplates.cs:20-25`) ; 17 éléments `:164-222` (table dans `artifacts/render-fidelity/t3/facts/game.md` §1) ; taille de référence `250 * largeur / 1024` ; fondu à `hauteur / 1,75` ; `Sun` et `Glow` à l'intensité lissée, les autres à `fondu × intensité²` ; intensité établie 0,75.
- **Textures** : `Sun`, `Glow`, `Lens`, `Streaks`, `Ring`, `Halo`, `Circle` en `RacingGameCasaEngine/Content/Textures/*.png`, 128 × 128 RGBA, alpha 255 partout, identiques aux `.tga` de l'original à l'octet près après conversion ; catalogués `Image.*` (`Content/AssetInfos.json`) ; **aucun asset `Texture.*`** pour eux. Le cuiseur ne crée un `Texture.<nom>` que pour une image qu'un matériau cuit nomme (`scripts/RgceAssetCooker/CookPlan.cs:283-310`) et `--check` refuse un `.texture` hors du plan (`Program.cs:266-306`).
- **Mondes** : `RaceWorldTemplates.CreateRaceEntities` (ordre `:134-156` : caméra, `RaceRoot`, `Light.Key`, route, décor, points de passage, départ) ; lumière clé `:312-330`, politique `StaticDecoration` (`TickPolicy.Never`). Seul le cuiseur appelle les gabarits (`WorldWriter.cs:57-73`) ; identifiants uuid5 du nom (`:118-151`). Écriture par `EditorEntityJsonSerializer` du moteur. `WorldVerifier` : comptes d'entités en dur (`:40-47` : 661, 916, 1757), membres `[SerializedProperty]` comparés un à un (`:314-341`), cas propres pour modèle, lumière, caméra, départ (`:343-371`).
- **Tunnels** : `RaceTrackTunnelSpan(StartIndex, EndIndex)`, points de route inclus (`RaceTrackLayoutTypes.cs:35-36`), construits depuis les aides de l'original (`RaceTrackLayout.cs:208-216`) ; aucun drapeau « dans un tunnel » à l'exécution. Segment de la voiture : `RaceTrackPhysicsProfile` (point le plus proche, recherche ±16 autour d'un indice) ; `RaceTrackPhysicsComponent` (sur `RaceRoot`) garde le profil, pas les tunnels. Modèle de composant de `RaceRoot` qui trouve la voiture par son nom : `RaceShadowFocusComponent.cs:60-73`. Original : test toutes les 10 trames sur le segment de la voiture (`Track.cs:1491-1494, 1514-1528`).
- **Où l'original montre son flare dans les captures du banc** (projection par `LensFlare.cs` + `BaseGame.cs:1253-1284`, contrôlée sur les pixels) : vues de référence `Beginner-sector-20` (fondu 0,68) et `Advanced-sector-20` (flare entier), `Advanced-start` à peine (fondu 0,05) ; tunnels `Advanced-tunnel` (entier) et `Expert-tunnel` (faible) ; poursuite `Beginner-chase-sector-20`, `Beginner-chase-sector-50` (faible), `Advanced-chase-sector-20` (entier), `Advanced-chase-start` à peine. Ailleurs : rien.
- **Point O4 du plan de fidélité, tranché** : les captures de tunnel de l'original montrent le flare, parce que la capture téléporte la voiture et que la recherche de segment (100 pas au plus, `Track.cs:1460, 1486`) ne la suit pas ; en jeu, la voiture entre dans le tunnel et le flare est coupé.
- **Intensité de l'original dans ses captures** : elle part de 0 au début de la capture et monte de 10 % par trame (`LensFlare.cs:296`) : 0,43 (`full`) / 0,62 (`nopost`) à `Advanced-tunnel`, 0,70 / 0,73 à `Beginner-sector-20` et `Expert-tunnel`, 0,75 ailleurs ; confirmé par l'ajustement des pixels (amplitude 0,93 à 1,06 du modèle). Le flare de l'original est dessiné après le post-traitement : même couche dans `full` et `nopost`.
- **Banc** (`artifacts/original-race-camera/scripts/` du worktree de la caméra de course) : `bench_runs.py` (76 images par passe, deux passes) puis `judge_full.py` (identité à l'octet contre `c2`) ; `chase_runs.py` + `measure_chase.py` (18 vues de poursuite contre `orig-chase-a`, qui n'existe que dans ce worktree) ; `render-reunion/scripts/measure_base.py` (`E` des 15 vues et des 3 tunnels, sondes). Chemins en dur à changer pour un autre worktree : liste dans le rapport du banc. Recalcul de `c2` : `E` 12,772 (15 vues `linear` `nopost`), 12,471 (tunnels) ; aucune capture de poursuite sur l'état `c2`. Le banc s'arrête si un shader de `Content/Shaders` change (`bench_runs.py:74-81`) : le composant du moteur n'en ajoute pas.
- Dernière ADR du jeu : 0047 ; la suivante est **0048**.

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | **Soleil et halo par un composant du moteur**, sans occlusion, comme l'original (D3 du plan de fidélité, 2026-11-21). |
| D2 | **Données de l'original, pas un calage** : un écart restant est noté, pas compensé (F5 du plan de fidélité, approuvé le 2026-11-21). |
| D3 | **Base du jeu : `remaster` `8bb5831` fusionné avec `chantier/rgce-component-lifecycle`** ; moteur : la branche de l'audit intégrée à `origin/main` (tête vérifiée `66f47ef97`), puis la tête de `chantier/lens-flare` (réponses de l'auteur du 2026-11-30 : « Intégrer, par l'audit » et mode d'exécution). |
| D4 | **Inscription du composant par `OnEnable` / `OnDisable`** (réponse de l'auteur du 2026-11-30 à O9). |
| D5 | **Mode AUTO** après approbation de ce plan et de celui du moteur (réponse de l'auteur du 2026-11-30), arrêt sur tout ⚠️ et à la porte de G5. |
| D6 | **Rien n'est poussé** ; `remaster`, `master` et `main` du moteur ne sont pas avancés par ce chantier. |

## Points à valider par l'auteur

| Réf | Proposition |
|---|---|
| P1 | **Coupure en tunnel comme le jeu original** : un composant de `RaceRoot` coupe le flare (`Intensity` 0) quand le segment de la voiture du joueur est dans un tunnel, testé à chaque trame (l'original : toutes les 10 trames). Conséquence sur le banc : les vues de tunnel ne déplacent pas la voiture, le flare y reste allumé, comme dans les captures de l'original (O4) ; la coupure est contrôlée par une capture de poursuite ajoutée (G4). |
| P2 | **Pas de lissage** (écart 4 du moteur) : le portage dessine l'intensité établie 0,75. Contre les captures de l'original, prises en cours de montée, `Advanced-tunnel` sera plus clair (0,75 contre 0,43 et 0,62) ; noté, pas compensé (D2). |
| P3 | **Mesure et règle** (script figé `measure_flare.py`, écrit et committé avant la mesure de G4) : (1) **contrôle de forme** : entre G2 (G3 ne change aucune image) et G4, une image qui change ne gagne que de la lumière (aucun canal d'aucun pixel ne baisse, le flare est additif), et sur les vues dont la caméra est connue (15 vues, 3 tunnels, 18 poursuites), les pixels changés sont dans les boîtes des éléments prédites par les formules de l'original, à 2 pixels près ; une vue sans flare prédit reste identique à l'octet ; (2) **écart des boîtes** : écart moyen par canal contre l'original (`nopost` et `full`), dans l'union des boîtes prédites, sur les vues où l'original montre le flare (liste de l'état vérifié) ; (3) **`E`** des 15 vues, des 3 tunnels et des 18 poursuites. **Retenu si l'écart des boîtes baisse (somme sur les vues listées) et si aucun `E` ne monte** ; sinon arrêt et décision de l'auteur. |
| P4 | **Textures du flare cuites en assets `Texture`** : le cuiseur gagne une liste de textures hors matériaux (les sept du flare, échantillonneur `LinearClamp`, celui du `SpriteBatch` de l'original), pour que `--check` reste à 0. |
| P5 | **Banc de ce chantier, même disposition que celui de la caméra de course** (W = ce worktree, `D:/development/repo/RacingGame/.claude/worktrees/rgce-render-fidelity-bffbce` ; S = `.claude/worktrees/rgce-original-race-camera`) : (1) les `.py` de `S/artifacts/original-race-camera/scripts/` copiés dans `W/artifacts/original-race-camera/scripts/` (les `.sh` d'expérience ne sont pas copiés), **seules les constantes qui nomment S changées**, de S à W : `bench_runs.py:27` (`WT`), `benchlib.py:18` (`WT`) et `:20` (référence par défaut, `…/c2`), `chase_runs.py:18` (`WT`), `diff_vs_r5.py:17` (`WT`) et `:18` (référence par défaut), `engine_tests.py:10` (`WT`), `orig_runs.py:16` (`WT`, script non lancé) ; contrôle : `grep rgce-original-race-camera` dans les copies ne trouve plus que les docstrings ; les autres constantes en découlent (`c2` lu en `WT/artifacts/original-race-camera/c2`, sorties en `WT/artifacts/original-race-camera/<tranche>`, `bin` de W) ; `bench_runs.py:28-30` lit toujours les fichiers de vues du checkout principal, en lecture seule ; (2) `c2` copié depuis le checkout principal (`artifacts/original-race-camera/c2`, identique à celui de S) et `orig-chase-a` depuis S, dans `W/artifacts/original-race-camera/` ; (3) `measure_base.py` est pris tel quel dans `W/artifacts/render-reunion/scripts/` (son `WT` est déjà W, ses outils `W/artifacts/render-reunion/tools/` existent) ; (4) noms de tranche préfixés `lf-` (`lf-g1`, `lf-g2`, `lf-g4`). « Je mesure, vous décidez » pour la référence (comme D3 de la réunion) : G5 s'arrête pour la décision de l'auteur. |

## Règles d'exécution pour l'agent

- **Branche dédiée `chantier/rgce-lens-flare`**, créée depuis `origin/remaster` `8bb5831` dans ce worktree (`.claude/worktrees/rgce-render-fidelity-bffbce`, arbre propre). Jamais de commit sur `master` ni `remaster`.
- **Ordre, moteur compris** (le même que celui du plan du moteur) : L0 (moteur) ; G0 ; G1 ; L1, L2, L3 (moteur) ; G2 ; G3 ; G4 ; G5 ; G6. Une étape démarre quand la précédente est ✅ ; un ⚠️ met le chantier en pause.
- **Clone du moteur** : celui du sous-module de ce worktree ; la branche `chantier/lens-flare` y est extraite par L0 et le reste (plan du moteur). **Aucune tranche de ce plan ne lance `git submodule update` sur `CasaEngine`** et aucune n'y change de branche : changer de branche dans W (`git switch`, sans `--recurse-submodules`) ne touche pas au clone du sous-module ; `git status` montre alors ` M CasaEngine` tant que le pointeur enregistré diffère du commit extrait. Le pointeur `CasaEngine` du jeu désigne le commit de L0 en G1 et la tête de L3 en G2.
- **Retour arrière** : rien n'est poussé. Une tranche réfutée se défait par `git revert` de son commit (`git revert -m 1` pour la fusion de G1), la tranche repasse en ⚠️ avec sa note. État de départ à restaurer si le chantier est abandonné : `git switch chantier/rgce-render-fidelity` dans W (`cb078b6`) et `git -C CasaEngine switch chantier/render-fidelity` (`1dc1d3ca0`, le pointeur de `cb078b6`) ; les branches locales `chantier/rgce-lens-flare` et `chantier/lens-flare` ne sont supprimées que sur demande de l'auteur ; les sorties de `artifacts/` restent.
- **Une seule tâche à la fois**, `⏳` → `🚧` → `✅`/`🧪`/`⚠️`, note de validation sous la tâche, **un commit dédié** avec la mise à jour de ce fichier ; message anglais `type(area): summary` terminé par `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>` ; commandes de commit commençant par `cd D:/...`.
- **Ne jamais pousser** (D6). `git add` fichier par fichier ; jamais `.serena/`, `.codegraph/`, `log.txt`.
- **Verrou** `D:/development/rgce-run.lock` pour tout lancement du jeu, de l'original, de l'éditeur, d'une démo et pour `dotnet test` du moteur ; une passe de banc à la fois.
- **Réglages de l'utilisateur** sous `%LOCALAPPDATA%/CasaEngine/RacingGameCasaEngine/` jamais écrits ; empreintes contrôlées avant et après chaque série (`front-end-options.json` `84abb0c0…`, `display-settings.json` `18eafcb4…`).
- **Build** : `dotnet build RacingGame.slnx` et le cuiseur à 0 erreur ; mondes recuits (`--worlds`), `--worlds --verify`, `--verify`, `--check` à 0 ; contenu généré du `bin` complet (copie depuis le `bin` du checkout principal si un `.xnb` manque, mémoire du projet).
- **Ne rien inventer** ; ⚠️, question dans « Points ouverts », arrêt.
- Langue : ce plan en français ; code, commits, docs et ADR en anglais.

## Légende des statuts

- ⏳ Todo · 🚧 In progress · 🧪 Needs testing · ✅ Done · ⚠️ Blocked.

## Validation commune (chaque tranche qui rejoue le banc)

Commandes lancées depuis W (les chemins relatifs se lisent depuis W ; `measure_base.py` lance aussi ses outils avec `cwd` = W), scripts de P5 ; `<t>` est le nom de la tranche (`lf-g1`…), `A` = `artifacts/original-race-camera`.
1. Build et contrôles du cuiseur à 0 (règles ci-dessus) ; empreintes des shaders du `bin` égales à `A/c2/shaders.sha256` (contrôle fait par `bench_runs.py`).
2. `python -I -B A/scripts/bench_runs.py <t>` (deux passes, sorties dans `A/<t>`), sortie 0 et aucun avertissement nouveau dans `run.log` ; passes `-a` et `-b` identiques à l'octet ; `python -B A/scripts/judge_full.py <t>` contre la référence nommée par la tranche.
3. Poursuite : `python -I -B A/scripts/chase_runs.py <t>-chase-a linear orig-chase-a`, puis `<t>-chase-b linear`, puis `<t>-chase-legacy legacy` ; `-a` et `-b` identiques ; `python -B A/scripts/measure_chase.py A/<t>-chase-a A/orig-chase-a A/<t>/chase-measure.md`.
4. `python -B artifacts/render-reunion/scripts/measure_base.py A/<t>/ref A/<t>/base-measure` : `E` des 15 vues et des 3 tunnels, sondes, `M`.
5. Réglages de l'utilisateur inchangés ; verrou rendu.

---

## Phase G — Soleil et lens flare

### ✅ G0 — Branche et plan

- Objectif : la branche existe avec ce plan ; les rapports de la découverte sont gardés.
- Fichiers : `ai-agent/tasks/rgce-lens-flare-tasks.md`, `ai-agent/README.md` (ligne d'index), `ai-agent/tasks/rgce-render-fidelity-tasks.md` (F5 : « repris par `rgce-lens-flare-tasks.md` »), rapports sous `artifacts/lens-flare/discovery/` (hors version).
- Prérequis : L0 du moteur ✅ (le clone du sous-module est sur `chantier/lens-flare`, au commit de L0).
- Étapes : `git switch -c chantier/rgce-lens-flare origin/remaster` dans W (arbre propre hors ` M CasaEngine` ; **pas de `git submodule update`** : le clone reste sur `chantier/lens-flare`) ; écriture des fichiers.
- Validation : `git rev-parse HEAD~1` = `8bb5831` ; `git status --short` ne montre que ` M CasaEngine` (pointeur enregistré `160c8566c`, clone au commit de L0) ; `git -C CasaEngine symbolic-ref HEAD` = `refs/heads/chantier/lens-flare`.
- État d'échec et retour arrière : rien n'est fusionné à ce stade ; retour par `git switch chantier/rgce-render-fidelity`.
- Commit : `docs(ai-agent): plan the sun and lens flare of the original`
- **Note de validation (2026-11-30)** : L0 du moteur ✅ (`7010d2b84`, documents seuls sur `66f47ef97`, 9684 tests). Branche créée depuis `origin/remaster` `8bb5831` (suivi amont retiré : rien n'est poussé) ; pas de `git submodule update` : le pointeur enregistré reste `160c8566c`, le clone est sur `chantier/lens-flare` `7010d2b84` (` M CasaEngine`). Rapports et planches de la découverte copiés dans `artifacts/lens-flare/discovery/` (hors version).

### ✅ G1 — Fusion du cycle de vie, parité sur le moteur du contrat

- Prérequis : G0 ✅ ; L0 du moteur ✅ ; `git -C CasaEngine symbolic-ref HEAD` = `refs/heads/chantier/lens-flare` et `git -C CasaEngine rev-parse HEAD` = le commit de L0 (documents seuls sur `66f47ef97`), sinon ⚠️.
- Objectif : la branche contient `chantier/rgce-component-lifecycle` et pointe sur le commit de L0 ; le banc dit si ce moteur change les images de `c2`.
- Étapes :
  1. Banc préparé selon P5 (copies, constantes changées) ; la différence de chaque script copié avec sa source, limitée à la constante nommée, est gardée dans `A/lf-g1/bench-copy.diff`.
  2. `git merge --no-ff --no-commit chantier/rgce-component-lifecycle` ; conflit attendu : `CasaEngine` seulement, résolu, après le contrôle des prérequis refait juste avant, par `git add CasaEngine` (le clone est sur le commit de L0) ; `git -C CasaEngine submodule status` doit montrer `MGUI` et `NvgSharp` sans `+` ni `-` (leurs pointeurs sont les mêmes à `1dc1d3ca0` et à `66f47ef97` : `2f9773d05`, `9c0da031d`) ; sinon ⚠️ et question, aucune commande git dans ces dossiers. Tout autre conflit : `git merge --abort`, ⚠️, rien d'autre.
  3. Contrôles avant le commit : `git diff --cached --name-only HEAD` liste exactement `CasaEngine` et `RacingGame.Gameplay/Components/RaceTrackGeneratorComponent.cs` (le changement de `fc482ac`), rien d'autre ; build ; cuiseur `--worlds --verify`, `--verify`, `--check` à 0 sans recuisson.
  4. **Commit de la fusion**, puis seulement le banc complet (validation commune 1 à 5) sur cet état, tranche `lf-g1`, `judge_full.py lf-g1` contre `A/c2`.
  5. Note de validation, commit de la note.
- Validation (écrite dans la note) : `git rev-parse <fusion>^2` = `1e1b803` ; `git ls-tree <fusion> CasaEngine` = le commit de L0 ; `git -C CasaEngine rev-parse HEAD` = ce commit pendant le build et le banc ; `git submodule status --recursive` sans `+` ni `-` ; `judge_full` **PASS** (76 images, export et audits identiques à `c2`). Les poursuites et `measure_base` de cet état donnent les valeurs de départ de la mesure (`E` des poursuites sur le moteur de `c2` n'a jamais été pris).
- État d'échec : si `judge_full` n'est pas PASS, la fusion reste committée, la note est committée avec la tranche en ⚠️, les différences sont mesurées (comme R5 de la réunion : `diff_vs_r5.py`, planche) et l'auteur décide (adopter `lf-g1` comme référence, ou un retour arrière : `git revert -m 1 <fusion>`). Rien n'est remis à zéro.
- Commits : `chore(racing-casa): merge the component life cycle work into the lens flare branch` (la fusion), puis `docs(ai-agent): record the parity of the component life cycle engine` (la note).
- **Note de validation (2026-12-01)** : fusion `f70eed8` ; `git rev-parse f70eed8^2` = `1e1b8034f` ; `git ls-tree f70eed8 CasaEngine` = `7010d2b84` (commit de L0), clone sur `refs/heads/chantier/lens-flare` à ce commit pendant le build et les bancs ; `git submodule status --recursive` sans `+` ni `-` (`MGUI` `2f9773d05`, `NvgSharp` `9c0da031d`). Avant le commit : `git diff --cached --name-only HEAD` = `CasaEngine` et `RacingGame.Gameplay/Components/RaceTrackGeneratorComponent.cs` ; `dotnet build RacingGame.slnx` 0 erreur ; cuiseur `--worlds --verify` 0 écart (6 fichiers), `--verify` 0, `--check` 0. Copies du banc (P5) : `A/lf-g1/bench-copy.diff`.
  - Première tranche `lf-g1` **non retenue** : toutes ses passes sortent à 0, mais à partir de 15:00:13 le jeu s'est fermé proprement avant la fin de chaque passe (`tunnel-legacy-b` 2 images sur 3, `ui-a` 1 sur 10, `audit-a`/`-b` 0 sur 30, export sans `scene.json`), une fermeture venue de l'extérieur (pendant l'interruption de la session par l'auteur), pas du moteur. `judge_full lf-g1` : FAIL sur les noms d'images et l'export manquant, aucune image présente différente. Gardée telle quelle sous `A/lf-g1`.
  - Tranche **`lf-g1r`** (même état, banc relancé entier) : toutes les passes à 0, aucun avertissement, 15 + 15 + 3 + 3 + 10 + 30 images par passe ; `python -B A/scripts/judge_full.py lf-g1r` contre `A/c2` : **PASS** (76 images, `-a` = `-b` = `c2` à l'octet, mesures de scène, export et audits de voiture identiques). Le moteur du contrat du cycle de vie ne change aucune image de `c2`.
  - Poursuites `lf-g1r-chase-a`, `-b` (linéaire), `-legacy` : sortie 0, 18 images chacune, aucun avertissement ; `-a` = `-b` à l'octet. `measure_chase` (`A/lf-g1r/chase-measure.md`) : `E_nopost_all` 17,8545, `E_full_all` 32,5231, `E_nopost_chase` 22,8760, `E_nopost_zoom` 7,8115, œil 0,0095 m au plus.
  - `measure_base` (`A/lf-g1r/base-measure`) : linéaire `E` 15 vues nopost 12,772 / full 28,919, 3 tunnels 12,471 / 14,744, `M` 29,150, sondes 27/34 3/4 30/33 3/3 ; legacy 14,134 / 28,312, tunnels 13,471 / 15,171, `M` 33,979, sondes 19/34 0/4 30/33 3/3. Valeurs de départ de la mesure de G4.
  - Réglages de l'utilisateur inchangés (empreintes attendues), verrou rendu. Les tranches suivantes s'appuient sur `lf-g1r` là où le plan écrit `lf-g1`.

### ✅ G2 — Le jeu sur le moteur du lens flare

- Prérequis : L3 du moteur ✅ (vérification CONFIRMED).
- Objectif : pointeur sur la tête de `chantier/lens-flare` ; rien ne change à l'image tant que le jeu n'a pas de composant de flare.
- Validation : validation commune, tranche `lf-g2` ; `judge_full.py lf-g2` contre `A/c2` (ou contre `A/lf-g1` si l'auteur l'a adoptée en G1) : PASS ; poursuites identiques à l'octet à celles de `lf-g1`. Sinon : règle « Parité réfutée » du plan du moteur (L1 en ⚠️, arrêt, décision de l'auteur).
- Commit : `chore(casaengine): point CasaEngine at the lens flare component`
- **Note de validation (2026-12-01)** : L3 du moteur ✅ (`e750a9c74`, verifier CONFIRMED). Pointeur `CasaEngine` sur `e750a9c74`, tête de `chantier/lens-flare` (L1 `daf91454d`, L2 `5dec4fafc`, L3 `e750a9c74`) ; `MGUI` et `NvgSharp` inchangés. `dotnet build RacingGame.slnx` 0 erreur ; cuiseur reconstruit, `--worlds --verify` 0 écart (6 fichiers, 3341 entités, 3367 composants), `--verify` 0, `--check` 0 ; `bin` à 95 `.xnb`.
  - Banc `lf-g2` : toutes les passes à 0, aucun avertissement, réglages inchangés ; `judge_full.py lf-g2` contre `A/c2` : **PASS** (76 images, export et audits identiques). Poursuites `lf-g2-chase-a`, `-b`, `-legacy` : 18 images chacune, `-a` = `-b`, et **identiques à l'octet à celles de `lf-g1r`** ; `measure_chase` et `measure_base` donnent exactement les mêmes chiffres que `lf-g1r` (note de G1). Le moteur du lens flare ne change rien tant que le jeu n'a pas de composant de flare : la parité n'est pas réfutée.

### ✅ G3 — Textures du flare

- Objectif (P4) : sept assets `Texture.Sun`, `Texture.Glow`, `Texture.Lens`, `Texture.Streaks`, `Texture.Ring`, `Texture.Halo`, `Texture.Circle`, cuits par le cuiseur, échantillonneur `LinearClamp`.
- Fichiers : `scripts/RgceAssetCooker/CookPlan.cs` (liste des textures hors matériaux), les sept `Content/Textures/*.texture` cuits, `Content/AssetInfos.json` (entrées ajoutées par l'outil du dépôt), README du cuiseur.
- Validation : cuiseur `--check`, `--verify`, `--worlds --verify` à 0 ; générateur `--check` à 0 ; build ; le banc n'est pas rejoué (aucun monde ne nomme ces textures) : `git diff --stat` ne montre que ces fichiers.
- Commit : `feat(racing-casa): cook the textures of the original's lens flare`
- **Note de validation (2026-12-01)** : `CookPlanner.LensFlareTextureStems` (les sept noms de `flareTextureNames` de `LensFlare.cs`) passe par le registre des textures avec l'échantillonneur `LinearClamp` après les matériaux de piste ; aucune de ces images n'était nommée par un matériau (aucun conflit d'échantillonneur). Les images étaient déjà au catalogue (`Image.Sun`…`Image.Circle`). Cuisson : plan 121 textures (114 + 7), « 7 files written, 269 unchanged ; catalogue 622 -> 629 », `.texture` à `generate_mipmaps` true comme toutes les autres (règle du cuiseur) ; second passage : 0 fichier écrit, 0 entrée changée.
  - Validation : cuiseur `--check` 0 (« 0 glTF models, images or cooked files without a cooked asset »), `--verify` 0 écart (121 textures, 629 entrées), `--worlds --verify` 0 écart (6 fichiers) ; `python scripts/generate_rgce_content_assets.py --check` : 0 fichier non catalogué ; `dotnet build RacingGame.slnx` 0 erreur (les `.texture` copiés dans le `bin`). Banc non rejoué (aucun monde ne nomme ces textures) ; `git diff --stat` : `CookPlan.cs`, README du cuiseur, `AssetInfos.json`, les sept `.texture`, ce plan et l'index.

### ⚠️ G4 — Soleil, coupure en tunnel, mesure

- Objectif : le soleil et son flare dans les trois mondes de course, coupés en tunnel (P1), mesurés (P3).
- Fichiers : `RacingGame.Gameplay/Race/RaceWorldTemplates.cs` (entité `Sun` après `Light.Key` : racine `LensFlareComponent`, `CameraRelative`, position locale `(2500, 15000, 22500)`, `Size` 250 / 1024, `EdgeFadeStart` 1 / 1,75, les 17 éléments dans l'ordre de l'original, `Sun` et `Glow` à `Intensity` 0,75 sans fondu, les autres à 0,5625 avec fondu, textures `Texture.*` de G3 ; politique d'entité sans mise à jour) ; un composant de `RaceRoot` pour la coupure (P1 : trouve la voiture et l'entité `Sun` par leur nom, comme `RaceShadowFocusComponent`, garde les tunnels de la disposition de la piste, échantillonne le segment de la voiture avec son propre indice, met `Intensity` à 0 ou 1) ; `scripts/RgceAssetCooker/WorldVerifier.cs` (comptes 662, 917, 1758 et un cas `LensFlareComponent` qui compare les éléments un à un) ; les trois mondes de course recuits ; ADR-0048 (`Proposed`, skill `adr`) ; `docs/racinggame-3d-capture-bench-findings.md`.
- Étapes :
  1. `measure_flare.py` écrit dans `A/scripts/` (hors version) **avant** toute capture de G4 ; son empreinte SHA-256 dans la note.
  2. Code, recuisson, contrôles.
  3. Banc complet et poursuites (validation commune) ; `measure_flare.py lf-g2 lf-g4` (référence de forme : les sorties du banc de G2, puisque G3 ne change aucune image ; tranche de G4 : `lf-g4`).
  4. **Contrôle de la coupure** : une vue de poursuite ajoutée, au format de `orig-chase-a/views.json`, qui pose la voiture sur un point de route de la plage de tunnel d'`Advanced` (562-757) où la projection du soleil tombe dans l'image, et une vue témoin hors du tunnel où elle y tombe aussi ; capturée sur G2 et sur G4 : dans le tunnel, image G4 = image G2 à l'octet ; hors du tunnel, le flare est là. Si un tel point n'existe pas ou si la capture ne sait pas poser la voiture ainsi : ⚠️, question.
- Validation : P3 (forme, boîtes, `E`) ; coupure ; validation commune ; ADR et doc de banc avec les chiffres.
- Arrêts : un contrôle de forme échoue ; la règle de P3 n'est pas tenue (décision de l'auteur) ; le composant ne peut pas reproduire un élément de la table (retour au plan du moteur).
- Commit : `feat(racing-casa): draw the sun and its lens flare of the original`
- **Note de validation (2026-12-01) — ⚠️ arrêt pour la décision de l'auteur (O3)** :
  - Étape 1 : `A/scripts/measure_flare.py` écrit avant toute capture de G4, hors version, **SHA-256 `b0d18f3b153396ccf4b3db74ddbaf4f8666475a4a5491a7b2a9482d3af7903f7`** (inchangé jusqu'à la mesure). Ses choix d'interprétation sont dans sa docstring : forme sur les vues, tunnels et poursuites (linéaire et legacy), lumière seule sur `ui` et `audit` ; écart des boîtes sommé par pipeline et par variante (quatre sommes, toutes doivent baisser) ; `E` de chaque ensemble par pipeline et par variante (douze valeurs, aucune ne doit monter). Essai à blanc `lf-g1r` contre `lf-g2` : les neuf vues à flare prédit sont exactement la liste de l'état vérifié.
  - Étape 2 : entité `Sun` (`RaceWorldTemplates.CreateSunEntity`, après `Light.Key`, `StaticDecoration`, les 17 éléments de `flareTypes`, `Sun`/`Glow` 0,75 sans fondu, les autres 0,5625 avec fondu) ; `RaceSunTunnelComponent` sur `RaceRoot` (disposition calculée depuis les assets de `RaceTrackPhysicsComponent`, tunnels et profil gardés, voiture et `Sun` trouvés par leur nom, `Intensity` 0 ou 1 à chaque trame) ; `RaceWorldNames.SunEntityName` ; `WorldVerifier` (662, 917, 1758 ; cas `LensFlareComponent` élément par élément) ; README du cuiseur ; mondes recuits (`--worlds` : 4 fichiers écrits, second passage 0). La recuisson ajoute aussi `picture_scale` (1, 1) aux caméras des quatre mondes : clé écrite par le sérialiseur du moteur depuis le moteur de `remaster` (`94d8260f6`, dans `160c8566c`), mondes jamais recuits depuis, valeur par défaut (`_pictureScale = Vector2.One`) : rien ne change au chargement. Contrôles : `--worlds --verify` 0 écart (3344 entités, 3373 composants), `--verify` 0, `--check` 0, générateur `--check` 0, `dotnet build RacingGame.slnx` 0 erreur, `bin` à 95 `.xnb`.
  - **Défaut trouvé et corrigé pendant l'étape 4** : la première série (`lf-g4-first*`, gardée) a montré la vue de coupure du tunnel avec le flare. Trace temporaire : la recherche autour du dernier segment (fenêtre ±16 de `RaceTrackPhysicsProfile.TrySample`) suit une voiture qui roule, mais une voiture posée par l'outil de capture la laisse sur un minimum local (segment 319 au lieu de 680). Correctif : si le segment trouvé est à plus de 30 m de la voiture, recherche sur toute la route. Trace retirée ; série complète rejouée (`lf-g4`) : images du banc et des poursuites identiques à la première série (aucune vue de poursuite du banc n'est dans un tunnel).
  - Étape 3, banc `lf-g4` : toutes les passes à 0, aucun avertissement (la première série avait un « OpenAL audio device was lost » dans `car-top-speed`, absent de la seconde), réglages inchangés, `-a` = `-b` partout, poursuites `-a` = `-b`. `judge_full lf-g4` contre `c2` : seules diffèrent les vues à flare (3 vues, 2 tunnels) et 9 images d'audit ; interface, export de scène et audits de voiture identiques.
  - `measure_flare.py lf-g2 lf-g4` (`A/lf-g4/flare-measure.md`) : **(1) forme tenue** (aucun canal ne baisse, aucun pixel changé hors des boîtes à 2 px, vues sans flare prédit identiques, `ui`/`audit` en lumière seule) ; **(2) écart des boîtes en baisse** sur les quatre sommes (linéaire 199,4 → 166,3 `nopost`, 298,0 → 255,0 `full` ; legacy 204,6 → 162,4 et 313,6 → 270,2) ; **(3) `E`** : dix valeurs baissent (15 vues linéaire 12,772 → 12,597 / 28,919 → 28,329 ; tunnels `nopost` 12,471 → 9,909 ; poursuites 17,855 → 17,606 / 32,523 → 31,825…), **deux montent : tunnels contre `full`, linéaire 14,744 → 15,700 et legacy 15,171 → 16,999**, par `Advanced-tunnel` (`full` 16,241 → 19,168 en linéaire) : la capture `full` de l'original y a été prise en cours de montée (intensité 0,43), le portage dessine 0,75 (P2, écart annoncé). Résultat : **NOT RETAINED**. Moyenne des médianes des tunnels `M` : 29,150 → 37,532 (linéaire). Sondes inchangées.
  - Étape 4, coupure : vues ajoutées `A/cut-views/views.json` (point de route 680 d'`Advanced`, dans le tunnel 562-757, soleil projeté en (980, 167) ; témoin au point 434, soleil en (406, 98)), capturées sur l'état de G3 (images de G2 ; `lf-g3-cut-a`, `-b`) et sur G4 (`lf-g4-cut-a`, `-b`) : **dans le tunnel, G4 = G3 à l'octet** ; témoin : flare présent, lumière seule. Pour la capture sur l'état de G3, les changements de G4 ont été mis de côté dans un commit WIP temporaire, défait par `git reset --soft` avant ce commit ; ce commit WIP a été fait par erreur avec `--no-verify`.
  - ADR-0048 `Proposed` (chiffres compris) ; section « Update after the sun and its lens flare » de `docs/racinggame-3d-capture-bench-findings.md` ; planche `A/lf-g4/sheet.jpg` (original `nopost`/`full`, G2, G4 sur `Beginner-sector-20`, `Advanced-sector-20`, `Advanced-tunnel`, `Advanced-chase-sector-20`, et la coupure).
  - Arrêt : la règle de P3 n'est pas tenue sur deux valeurs ; question O3 ci-dessous. Le travail est committé (rien n'est remis à zéro) ; retour arrière possible par `git revert` de ce commit.

### ⏳ G5 — Décision de l'auteur sur la référence

- Objectif : l'auteur adopte, ou non, `A/lf-g4` comme référence `c3` du banc, au vu des chiffres et d'une planche (`Beginner-sector-20`, `Advanced-sector-20`, `Advanced-tunnel`, `Advanced-chase-sector-20`, la capture de la coupure).
- Arrêt pour la réponse (D5). Rien d'autre ne s'exécute avant.
- Commit : `docs(ai-agent): adopt the bench reference with the lens flare` (ou la note du refus).

### ⏳ G6 — Vérification indépendante et clôture

- Objectif : `verifier` frais sur l'état final (rejeu d'une passe des vues `linear` et des poursuites contre la référence adoptée, comptes de mondes, ADR, chiffres) ; constats dispositionnés ; `ai-agent/HANDOVER.md` (section nouvelle), `ai-agent/README.md`, plan de fidélité (F5 ✅ par renvoi), ce plan archivé dans `ai-agent/tasks/archive/` ; sorties `artifacts/original-race-camera/lf-*` et `artifacts/lens-flare/` copiées dans le checkout principal.
- Validation : CONFIRMED.
- Commit : `docs(ai-agent): close the sun and lens flare of the original`

---

## Points ouverts

| Réf | Point | Tâche |
|---|---|---|
| O1 | Avance de `main` du moteur (`chantier/lens-flare`, qui contient le cycle de vie) puis de `remaster`, push, moteur d'abord : à l'auteur (D6). ADR-0048 du jeu `Proposed`. | G6 |
| O2 | Le flare de l'original apparaît aussi dans ses menus ; le portage ne l'y met pas (hors périmètre). | — |
| O3 | **Règle de P3 non tenue en G4** : tout baisse sauf l'`E` des tunnels contre `full` (linéaire 14,744 → 15,700, legacy 15,171 → 16,999), par `Advanced-tunnel`, dont la capture `full` de l'original a été prise flare en montée (0,43 ; le portage dessine 0,75, P2). Choix à l'auteur : (a) accepter G4 tel quel (écart noté, pas compensé, D2) et passer à G5 ; (b) autre chose (par exemple reproduire la montée de l'intensité, écart 4 du moteur) : nouvelle tranche à planifier ; (c) retour arrière de G4. | G4 |
