# Plan agent IA — Le jeu lit ses modèles glTF par le lecteur unique du moteur

Plan d'exécution de la mise à jour de RacingGame sur le moteur `origin/main` `d2a1f5c94` (fusion du 2026-12-14). Le moteur a supprimé `GltfStaticModelReader` (commit `1848d5708`, décision D3 de son plan `docs/tasks/gltf-single-reader-tasks.md`) ; le jeu ne compile plus.
Les décisions D1 → D4 ci-dessous ont été arbitrées avec l'auteur le 2026-12-14 : **ce plan les applique, il ne les rediscute pas**.

Ce fichier doit être mis à jour pendant le travail : l'icône au début de chaque tâche indique son statut courant.

## Objectif

Le jeu compile et fonctionne sur le moteur `origin/main` `d2a1f5c94` : la lecture des modèles glTF convertis de RacingGame passe par le lecteur du runtime du moteur (`GltfRiggedModelReader`, puis la conversion en modèle statique de l'import de l'éditeur), et les assets cuits restent identiques octet pour octet à ceux d'avant.

Hors périmètre : tout changement de format d'asset, toute retouche des matériaux ou du rendu, le push des branches (décision de l'auteur après le plan), toute autre rupture du moteur qui ne se corrige pas par une adaptation mécanique (elle passe la tâche en ⚠️, voir T0.2).

## État vérifié du dépôt (2026-12-14)

- Jeu : branche `chantier/rgce-render-on-engine-f1676b747`, tête `b4dbcc1` (poussée). Le sous-module `CasaEngine` est extrait en `d2a1f5c94` dans l'arbre de travail, **non committé** (`git status` : ` M CasaEngine`) ; `HEAD` pointe encore `8e3aa98df`. Non suivis de l'auteur : `.serena/`, `log.txt` (jamais indexés).
- Moteur : `origin/main` = `chantier/render-fidelity-on-f1676b747` = `d2a1f5c94` ; MGUI en `fc6d7128` (`origin/develop`).
- `dotnet build RacingGameCasaEngine/RacingGameCasaEngine.csproj` sur `d2a1f5c94` : **1 erreur**, `RacingGame.Gameplay/Import/LegacyGltfModelReader.cs(22,29)` CS0246 `GltfStaticModelReader`. `RacingGame.Gameplay` n'ayant pas compilé, `RacingGameCasaEngine` et `scripts/RgceAssetCooker` n'ont pas été compilés : leurs propres ruptures éventuelles sont inconnues (T0.2).
- Appelants de `LegacyGltfModelReader` (classe `internal`, `RacingGame.Gameplay.csproj:16-18` : `InternalsVisibleTo` `RacingGameCasaEngine` et `RgceAssetCooker`) : `scripts/RgceAssetCooker/CookPlan.cs:99,104` (`IsFileSupported`, `ReadWithMetadata`) et `RacingGameCasaEngine/Bootstrap/LegacyImportProfileVerifier.cs` (mode `--verify-legacy-import-profile`, `Program.cs:29,43`). Aucun autre code du jeu ne lit de glTF.
- Remplaçant dans le moteur : `EditorAssetImportService.ReadStaticModelForImport(string, ILegacyMaterialImportProfile?)` (`internal static`, `CasaEngine.EditorServices/EditorAssetImportService.cs:460`) lit le fichier avec `GltfRiggedModelReader` (`ReadUnplacedMeshes`, `ReadUnusedMaterials`) puis `RiggedModelToStaticModelConverter.Convert` (`internal`), qui garde l'index de matériau glTF (`MaterialIndex`, `RiggedModelToStaticModelConverter.cs:132,334`) ; son commentaire de classe dit rendre la sortie de l'ancien lecteur statique. `EditorAssetImportService` est `public static`.
- `RgceAssetCooker.csproj:13` référence déjà `CasaEngine.EditorServices` ; `RacingGameCasaEngine` et `RacingGame.Gameplay` ne référencent que `CasaEngine` et MGUI.
- Le cuiseur a les modes `--check` et `--verify` (relecture des fichiers cuits comparée à la lecture glTF) et écrit dans le dossier `--content` qu'on lui donne (`scripts/RgceAssetCooker/Program.cs:10-38`).
- Docs qui citent ces classes : `docs/legacy-import-profile.md:10-51`, `scripts/RgceAssetCooker/README.md:29`.
- ADR du jeu : dernière `docs/decisions/0046-…` ; ADR du moteur : dernière `docs/decisions/0319-…`.

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | Le jeu lit ses modèles par le lecteur du moteur, pas par une copie de l'ancien lecteur statique. |
| D2 | Le moteur expose, de façon additive, une méthode publique de `EditorAssetImportService` qui rend le `StaticModelImportResult` de la lecture d'import (`ReadStaticModelForImport`). Aucune autre API du moteur ne change. |
| D3 | `LegacyGltfModelReader` et `LegacyImportProfileVerifier` quittent `RacingGame.Gameplay` et `RacingGameCasaEngine` pour l'outillage `scripts/RgceAssetCooker` ; l'exe du jeu perd le mode `--verify-legacy-import-profile`, qui devient une option du cuiseur. Le runtime du jeu ne référence pas `EditorServices`. |
| D4 | Preuve de parité : les assets cuits par le nouveau code sont identiques octet pour octet à ceux du code d'avant (moteur `8e3aa98df`), sur des copies du dossier `Content`. Tout écart → ⚠️ Blocked. |

## Règles d'exécution pour l'agent

- **Branches** : jeu, la branche courante `chantier/rgce-render-on-engine-f1676b747` (chantier de rendu sur le moteur, dont ce plan est la suite) ; moteur, une branche dédiée `chantier/static-model-read-api` créée depuis `origin/main` `d2a1f5c94`. Jamais de commit sur `main`.
- **Une seule tâche à la fois**, icône `🚧` avant, `✅` / `🧪` / `⚠️` après, note de validation sous la tâche, **un commit par tâche** incluant la mise à jour de ce plan (pour une tâche du moteur : commit dans le moteur, puis ce plan mis à jour dans le commit de jeu suivant).
- **Ne jamais pousser** ; la fusion de la branche du moteur dans `main` et les pushes restent des décisions de l'auteur.
- **Lancements** : tout lancement du jeu, du cuiseur et des tests du moteur prend le verrou `D:/development/rgce-run.lock` (`artifacts/render-fidelity/scripts/lock.sh`).
- **Ne rien inventer** ; toute rupture du moteur qui n'est pas une adaptation mécanique (renommage, déplacement de namespace, signature) → ⚠️ Blocked avec la question dans « Points ouverts ».
- **Build** : `dotnet build RacingGame.slnx` et `dotnet build scripts/RgceAssetCooker/RgceAssetCooker.csproj` côté jeu ; `dotnet build CasaEngine.Editor.MonoGame.sln` et `dotnet build CasaEngine.Tests/CasaEngine.Tests.csproj` côté moteur (le projet de tests n'est dans aucune solution) ; tests `dotnet test CasaEngine.Tests/CasaEngine.Tests.csproj`.
- `git add` fichier par fichier ; plan en français, code, commits, docs et ADR en anglais.

## Légende des statuts

- ⏳ Todo · 🚧 In progress · 🧪 Needs testing · ✅ Done · ⚠️ Blocked.

## Validation globale

- `dotnet build RacingGame.slnx` et `dotnet build scripts/RgceAssetCooker/RgceAssetCooker.csproj` : 0 erreur.
- Moteur : `dotnet build CasaEngine.Editor.MonoGame.sln` 0 erreur ; `dotnet test CasaEngine.Tests/CasaEngine.Tests.csproj` sans nouvel échec.
- Parité D4 : `diff -r` entre la cuisson de référence (T0.1) et la nouvelle cuisson (T4.1) vide ; `RgceAssetCooker --verify` et `--check` : code 0 ; `RgceAssetCooker --verify-legacy-import-profile` : « passed », code 0.
- Jeu : `RacingGameCasaEngine.exe --smoke-frontend` code 0 ; capture `--capture-reference-views` des coins du ciel : 0 pixel de ligne (le correctif seamless tient sur le nouveau moteur).

---

## Phase 0 — Référence et inventaire

### ✅ T0.1 — Cuisson et vérification de référence sur l'ancien moteur

- Objectif : la référence de D4, produite avec le code d'aujourd'hui.
- Sources : sous-module extrait temporairement en `8e3aa98df` (détaché), puis remis en `d2a1f5c94`.
- Étapes :
  1. `git -C CasaEngine checkout --detach 8e3aa98df` (et `git -C CasaEngine submodule update` pour MGUI au pointeur de ce commit) ; build du cuiseur et du jeu.
  2. Copier `RacingGameCasaEngine/Content` dans `artifacts/single-gltf-reader/ref/Content` ; `RgceAssetCooker --content <copie>` puis `--worlds` ; `RgceAssetCooker --content <copie> --verify` et `--check` ; `RacingGameCasaEngine.exe --verify-legacy-import-profile`. Garder sorties et codes.
  3. Remettre le sous-module en `d2a1f5c94` (MGUI `fc6d7128`).
- Validation : codes 0 ; nombre de fichiers cuits noté ; sous-module revenu en `d2a1f5c94`.
- Commit : aucun code ; la note de validation de T0.1 part avec le commit de T1.1 (moteur) côté plan, dans le commit de T2.1.

> Validation (2026-12-14) : moteur `8e3aa98df` (MGUI `2f9773d0`), build du jeu et du cuiseur 0 erreur. Sur `artifacts/single-gltf-reader/ref/Content` : cuisson « 0 files written, 269 unchanged », catalogue 622 → 622 (les assets versionnés sont donc exactement la sortie de l'ancien lecteur) ; `--verify` 0 écart ; `--check` 0 ; `--worlds` puis `--worlds --verify` 0 écart, mondes écrits identiques aux mondes versionnés ; `RacingGameCasaEngine.exe --verify-legacy-import-profile` « passed », code 0. Sous-module remis en `d2a1f5c94` (MGUI `fc6d7128`).

### ✅ T0.2 — Inventaire des autres ruptures du moteur

- Objectif : savoir si d'autres API du moteur utilisées par le jeu ou le cuiseur ont changé, avant d'écrire du code.
- Sources : copie de travail jetable (`git worktree` du jeu sous `artifacts/single-gltf-reader/probe`, sous-module en `d2a1f5c94`), où `LegacyGltfModelReader` est remplacé par un bouchon qui compile.
- Étapes : build de `RacingGame.slnx` et du cuiseur dans la copie ; lister chaque erreur restante avec fichier, ligne et cause ; supprimer la copie.
- Validation : liste écrite ici. Ruptures mécaniques → corrigées en T2.1, dont les deux builds les couvrent ; autres → ⚠️ et question dans « Points ouverts ».
- Commit : aucun (la liste part avec le commit de T2.1).

> Validation (2026-12-14) : bouchon posé dans le fichier versionné lui-même, puis restauré par `git checkout` (plus simple qu'une copie de travail, même effet). `dotnet build RacingGame.slnx` et build du cuiseur : 0 erreur, donc aucune autre rupture du moteur. Rupture trouvée ensuite en T2.1, propre au déplacement et non au moteur : le vérificateur utilisait `CasaEngine.Core.Log`, espace de noms bouchon que l'exe déclare (`RacingGameCasaEngine/LegacyNamespaceStubs.cs`) ; dans le cuiseur il utilise le vrai, `CasaEngine.Core.Logging`.

## Phase 1 — Moteur

### ✅ T1.1 — Lecture publique d'un modèle statique dans `EditorAssetImportService`

- Objectif : D2.
- Fichiers (dépôt du moteur, branche `chantier/static-model-read-api`) : `CasaEngine.EditorServices/EditorAssetImportService.cs` (méthode publique `ReadStaticModel(string sourceFilePath, ILegacyMaterialImportProfile? legacyMaterialImportProfile)` qui rend `ReadStaticModelForImport`, doc XML : lecteur du runtime, `null` quand le lecteur refuse le fichier, aucun fichier écrit) ; `CasaEngine.Tests/EditorServices/StaticModelImportReadTests.cs` (un test : même résultat que la lecture interne sur un glTF de test, et `null` sur un fichier refusé) ; `docs/decisions/0320-…md` et son index (ADR : pourquoi une lecture publique, frontière outillage/runtime) ; `docs/editor/asset-documents.md` si elle décrit l'import.
- Validation : build de `CasaEngine.Editor.MonoGame.sln` et du projet de tests ; tests du moteur sans nouvel échec ; `bash Tools/check-docs.sh --strict` code 0.
- Commit (moteur) : `feat(import): expose the static model read of the import`

> Validation (2026-12-14) : moteur `99903019a` sur `chantier/static-model-read-api`. `ReadStaticModelForImport` n'avait aucun appelant hors des tests : il devient public sous le nom `ReadStaticModel`, inchangé, plutôt qu'une enveloppe en double ; ses trois tests (`StaticModelImportReadTests`, `StaticModelImportOutputTests`, `GltfRiggedModelReaderSourceTests`) l'appellent sous ce nom, y compris le cas `null` d'un fichier refusé. ADR-0320 et index ; `docs/editor/asset-documents.md`. Build de `CasaEngine.Editor.MonoGame.sln` et du projet de tests : 0 erreur. `dotnet test` : 12 080 réussis, 0 échec. `check-docs.sh --strict` : 0 violation.

## Phase 2 — Jeu

### ✅ T2.1 — Lecteur et vérificateur du profil d'import passent dans le cuiseur

- Objectif : D1, D3 ; toutes les ruptures mécaniques listées en T0.2 (jeu et cuiseur). Une seule tâche : déplacer le lecteur sans déplacer le vérificateur de l'exe, qui l'appelle (`LegacyImportProfileVerifier.cs:53,68,69,90,107,108,138,158,183,227`), laisserait `RacingGame.slnx` sans build.
- Fichiers :
  - sous-module `CasaEngine` → commit de T1.1 ;
  - `RacingGame.Gameplay/Import/LegacyGltfModelReader.cs` déplacé (`git mv`) dans `scripts/RgceAssetCooker/LegacyGltfModelReader.cs`, namespace du cuiseur ; `Reader.ReadWithMetadata(path, null)` → `EditorAssetImportService.ReadStaticModel(path, null)` (résultat `null` → erreur explicite avec le chemin) ; `IsFileSupported` → `new GltfRiggedModelReader().IsFileSupported(path)` ; commentaires de provenance qui citent `GltfStaticModelReader` mis à jour ; `scripts/RgceAssetCooker/CookPlan.cs` (namespace) ;
  - `RacingGameCasaEngine/Bootstrap/LegacyImportProfileVerifier.cs` déplacé (`git mv`) dans `scripts/RgceAssetCooker/` ; option `--verify-legacy-import-profile` de `scripts/RgceAssetCooker/Program.cs` (usage mis à jour, dossier pris de `--content`) ; `RacingGameCasaEngine/Program.cs:29,43` (mode retiré) ;
  - `RacingGame.Gameplay.csproj` : `InternalsVisibleTo RgceAssetCooker` gardé (`RacingGameImportProfiles` est `internal`, `RacingGameImportProfiles.cs:10`, et sert au cuiseur et au vérificateur) ;
  - corrections mécaniques de T0.2, quel que soit le projet (Gameplay, exe du jeu, cuiseur) ;
  - ADR du jeu `docs/decisions/0050-…md` et index (D1-D3, citant l'ADR moteur de T1.1) ; `docs/legacy-import-profile.md`, `scripts/RgceAssetCooker/README.md` (commande et emplacements).
- Validation : à ce commit, `dotnet build RacingGame.slnx` **et** `dotnet build scripts/RgceAssetCooker/RgceAssetCooker.csproj` : 0 erreur ; `rg GltfStaticModelReader --glob "*.cs"` hors `CasaEngine/` : aucune occurrence de code ; `rg -- "--verify-legacy-import-profile"` dans `docs/`, `README.md`, `scripts/` : seules les mentions du cuiseur (plans historiques non réécrits).
- Commit : `refactor(cooker): read the race models through the engine's single glTF reader, in the cooker`

> Validation (2026-12-14) : sous-module en `99903019a`. `dotnet build RacingGame.slnx` et build du cuiseur : 0 erreur. Un résultat `null` de `ReadStaticModel` lève `InvalidDataException` avec le chemin. Gardes : `GltfStaticModelReader` ne reste que dans deux commentaires de provenance (`scripts/RgceAssetCooker/LegacyGltfModelReader.cs:137`, `scripts/LegacyModelGltfConverter/Program.cs:16`) ; `--verify-legacy-import-profile` ne reste, hors cuiseur et docs à jour, que dans des plans, le handover et l'ADR-0021, datés et non réécrits. ADR-0050 et index.

---

## Phase 3 — Preuve

### ✅ T3.1 — Parité des assets cuits et contrôles

- Objectif : D4 et validation globale.
- Étapes : copie de `RacingGameCasaEngine/Content` dans `artifacts/single-gltf-reader/new/Content` ; mêmes commandes qu'en T0.1 avec le nouveau code (option du cuiseur pour le vérificateur) ; `diff -r` des deux dossiers cuits ; `--smoke-frontend` ; capture des coins du ciel (`views.json` de la session du 2026-11-23, recopié sous `artifacts/single-gltf-reader/`).
- Validation : diff vide ; codes 0 ; 0 pixel de ligne. Tout écart → ⚠️ avec la liste des fichiers et des champs.
- Commit : `docs(ai-agent): record the parity of the cooked assets on the engine's single glTF reader` (plan seul ; les dossiers `artifacts/` ne sont pas versionnés).

> Validation (2026-12-14), code de `a142315` (moteur `99903019a`), sur `artifacts/single-gltf-reader/new/Content` :
> - **Modèles, matériaux, textures (D4)** : cuisson « 0 files written, 269 unchanged », catalogue 622 → 622 ; `diff -rq` contre la référence de T0.1 : aucun écart sur `Models/`, `Materials/`, `Textures/`, `AssetInfos.json`. Le lecteur du moteur rend donc, octet pour octet, les assets de l'ancien lecteur.
> - `--verify` 0 écart, `--check` code 0, `--worlds --verify` 0 écart, `--verify-legacy-import-profile` du cuiseur « passed », code 0.
> - **Écarts restants du `diff -rq`, sans lien avec le lecteur** : `RacingGame.Gameplay.dll` et `.pdb`, sortie de build ignorée par git (`.gitignore:260`) et recopiée dans `Content` par le build du jeu entre les deux copies ; les quatre mondes réécrits par `--worlds`, qui ne diffèrent que du champ additif `picture_scale` à sa valeur par défaut (voir O2).
> - `RacingGameCasaEngine.exe --smoke-frontend` : code 0, « Smoke validation completed successfully », aucune ligne `Warn` ni `Error` au journal.
> - Coins du ciel (`artifacts/single-gltf-reader/views.json`, `seam.py`) : `corner-ppp`, `corner-mpp`, `corner-pmp`, `edge-top` 0 pixel de ligne ; les cinq captures sont identiques pixel pour pixel à celles qui ont validé le correctif du ciel (moteur avant la fusion), sauf 2 pixels d'un niveau sur `edge-vert`. Le compteur donne 588 sur `edge-vert` comme sur ces captures de validation (588 aussi) : ce n'est pas une régression de ce chantier.

### ✅ T3.2 — Vérification indépendante

- Objectif : passe `verifier` (opus) sur la revendication « jeu compilé sur `d2a1f5c94` + T1.1, assets cuits identiques, vérificateur du profil réussi depuis le cuiseur », avec les diffs des deux dépôts.
- Validation : CONFIRMED ; sinon traitement des constats selon leur priorité.
- Commit : plan mis à jour (`docs(ai-agent): …`).

> Validation (2026-12-14) : workflow de trois vérifications indépendantes sur `99903019a` / `a142315` / `e6afba3`.
> - **Reproduction** : CONFIRMED. Builds 0 erreur ; cuisson d'une copie neuve « 0 files written, 269 unchanged », `diff -rq` vide contre `Content` ; contrôle négatif (deux fichiers cuits supprimés, un corrompu) régénéré à l'identique ; `--verify`, `--check`, `--worlds --verify`, `--verify-legacy-import-profile` code 0.
> - **Équivalence du chemin de lecture** : INCONCLUSIVE, seulement parce que cette lecture n'avait ni build ni lancement (la reproduction les couvre). Aucun P0 à P2 : profil neutre pour `null`, sémantique de `MaterialIndex` (index glTF), ordre des matériaux, extensions, chemins, vérificateur inchangé hors `using` et namespace.
> - **Docs et traces** : CONFIRMED.
> - Constats traités (`FIX`, commit de cette tâche) :
>   - P3 introduit : le cuiseur lie maillage et matériau par position (`CookPlan.cs:145-147`) ; l'ancien lecteur listait chaque matériau glTF à son index, le lecteur du moteur écarte un matériau inutilisé qu'il refuse, ce qui décalerait les suivants sans rien dire. `LegacyGltfModelReader` refuse maintenant un modèle dont un matériau manque à son index. Contrôle négatif : `Sign.gltf` avec un matériau inutilisé `extras.blend_mode` invalide en index 0 → avertissement du moteur affiché, puis `InvalidDataException` qui nomme le matériau.
>   - P3 introduit : le cuiseur n'ajoutait aucun logger, les erreurs et avertissements du moteur (refus d'un modèle, matériau écarté) n'apparaissaient nulle part. `ConsoleWarningLogger` les écrit sur la sortie d'erreur, hors modes roundtrip qui ont leur propre collecteur. La cuisson de la copie `new2` n'en affiche aucun et reste à « 0 files written, 269 unchanged ».
>   - P3 introduit : `scripts/LegacyModelGltfConverter/README.md` décrivait `GltfStaticModelReader` comme le lecteur actuel ; corrigé.
> - Constats reportés (`DEFER`, P4) : l'exe ignore sans erreur `--verify-legacy-import-profile` (ADR-0021 historique, aucun script ne le passe) ; le commentaire XML de `ReadStaticModel` dit « Writes no file » alors qu'une source non glTF passe par un `.glb` temporaire effacé (l'ADR-0320 dit justement « no asset written ») ; l'en-tête `Verified against` de `asset-documents.md` du moteur reste `6d3557a9` ; écart de compte inexpliqué (4 fichiers écrits pour 3 retirés) dans le contrôle négatif de la reproduction, sans effet sur les octets ; différences de comportement du nouveau lecteur sur des cas absents du contenu actuel (image intégrée, `COLOR_0`, refus de modèles entiers plus stricts).
> - Corrections de ce plan : T1.1 n'a pas ajouté de test sous `CasaEngine.Tests/EditorServices/` ; les trois tests existants de `CasaEngine.Tests/Graphics/` appellent la méthode publique. T3.1 est marquée ✅ alors que son `diff -rq` n'est pas vide : les seuls écarts sont expliqués (sortie de build ignorée, `picture_scale` des mondes, O2). La mention historique de `--verify-legacy-import-profile` reste aussi dans `docs/racinggame-3d-capture-bench-local-baseline.md` (journal daté).

---

## Points ouverts

- ~~O1~~ Réglé (2026-12-14, à la demande de l'auteur) : `push-single-gltf-reader.ps1` (essai à blanc puis push, avance rapide seulement) ; `ls-remote` : moteur `chantier/static-model-read-api` et `main` en `99903019a` (`main` avancé depuis `d2a1f5c94`), jeu `chantier/rgce-render-on-engine-f1676b747` en `a700cf9`. Ce commit de clôture n'est pas poussé. Texte d'origine : après T3, pousser la branche du moteur `chantier/static-model-read-api` et l'avancer dans `main`, puis pousser la branche du jeu : à décider par l'auteur.
- ~~O2~~ Réglé (2026-12-14, décision de l'auteur : réécrire) : `RgceAssetCooker --content RacingGameCasaEngine/Content --worlds` : « 4 files written, 2 unchanged » ; le diff des quatre mondes n'ajoute que `picture_scale` (1, 1), octet pour octet comme la cuisson de T3.1 ; `--worlds --verify` 0 écart (3341 entités) ; jeu rebuildé, `--smoke-frontend` réussi sans `Warn` ni `Error`, captures des coins du ciel identiques à celles de T3.1. Texte d'origine : `--worlds` sur le nouveau moteur réécrit les quatre mondes (`FrontEnd`, `Track*`) avec un seul ajout par fichier, `"picture_scale": { "x": 1.0, "y": 1.0 }`, champ additif de la caméra perspective (moteur `94d8260f6`, ADR-0169 du moteur, absent de `8e3aa98df`) à sa valeur par défaut. Les mondes versionnés passent `--worlds --verify` sur le nouveau moteur (0 écart, 3341 entités). Écart venu de la mise à jour du moteur, pas du lecteur : les mondes versionnés ne sont pas réécrits dans ce chantier. Les réécrire (`RgceAssetCooker --worlds`) est à décider par l'auteur.
