# Tasks

Une tâche = un commit qui compile. L'icône suit le travail : ⏳ à faire, 🚧 en cours, 🧪 à essayer, ✅ fait, ⚠️ bloqué. Chaque commit met à jour ce fichier.

**Contrôles** : `dotnet build RacingGame.slnx` et `dotnet build scripts/RgceAssetCooker/RgceAssetCooker.csproj` ; `RgceAssetCooker.exe --verify`, `--worlds --verify`, `--check`, `--verify-legacy-import-profile` ; `python scripts/generate_rgce_content_assets.py --check`, `scripts/check_gameplay_type_names.py`, `scripts/check_ui_element_names.py`. Tous sortent en 0.

**Empreinte** : `TrackFingerprint` sort en 0 sur les trois pistes, en Debug et en Release, sans re-figer la référence. Elle fait partie de chaque validation à partir de 1.1.

Toute exécution du jeu ou de l'éditeur se fait sous le verrou `D:/development/rgce-run.lock`, jamais pendant une compilation.

**Lots et dépendances**

| Lot | Tâches | Attend | En parallèle avec |
|---|---|---|---|
| A. Filet | 1.1 à 1.4 | rien ; G1 5.1 pour 1.4 | tout |
| B. Plan partagé | 2.1 à 2.3 | 1.4 ; G1 entier pour 2.3 | 1.3, 3.1, 3.2, lot D |
| C. Conversion | 3.1 à 3.5 | E1 et E2 1.6 pour 3.1 ; 2.1 et G3 2.1 pour 3.2 ; 2.2, 4.2, G3 1.7 et 2.2 pour 3.3 | 2.2, 2.3, 6.1 |
| D. Plugin | 4.1, 4.2 | 3.1, E2 et E3 entiers | 2.1 à 2.3, 3.2, 6.1 |
| E. Direct | 5.1 à 5.3 | 2.3, 3.5 | lot F |
| F. Régénération | 6.1 à 6.3 | 2.2 pour 6.1 ; 3.5 pour 6.2 | lot E |
| G. Partie éditeur | 7.1 | 4.2, 5.1, 6.2 | 5.2, 5.3, 6.3 |
| H. Ensemble | 8.1, 8.2 | tous les lots | rien |

```text
1.1 > 1.4 > 2.1 > 2.2 > 2.3
1.1 > 1.3                      1.2 seule
E1 + E2 1.6      > 3.1 (P1)
3.1 + E2 + E3    > 4.1 (P2) > 4.2
2.1 + 3.1 + G3 2.1 > 3.2
2.2 + 3.2 + 4.2 + G3 1.7, 2.2 > 3.3 > {3.4, 3.5}
2.3 + 3.5        > 5.1 > 5.2 > 5.3
2.2 > 6.1 ; 6.1 + 3.5 > 6.2 > 6.3
4.2 + 5.1 + 6.2  > 7.1
tous les lots    > 8.1 > 8.2
```

**Première tâche, faisable tout de suite : 1.1.** La tâche 1.2 peut partir en même temps. Seules 3.1 et 4.1 déplacent le sous-module `CasaEngine` (design, décision 13). G1 = `restore-original-speed-scale`, G3 = `run-the-game-from-the-editor`, E1 = `add-spline-asset`, E2 = `add-project-plugins`, E3 = `add-viewport-component-handles`, E4 = `add-game-lifecycle-and-full-play`.

Fichiers communs à plusieurs changements (`RacingGame.Gameplay.csproj`, `RacingGame.slnx`, `AssetInfos.json`, index des ADR, `HANDOVER.md`) : ajouts d'une ligne ; le second à intégrer se rebase. Ce fichier est modifié par tous les lots : à l'intégration, garder les cases des deux côtés.

## 1. Lot A : filet de sécurité

- [ ] ⏳ 1.1 Écrire l'outil d'empreinte et figer la référence des trois pistes (design, décision 1).

  Dépend de : rien.
  Fichiers : `scripts/TrackFingerprint/**` (nouveau, `reference/` compris ; un fichier par mode, trouvé sans modifier `Program.cs`, pour que les tâches suivantes ne se gênent pas) ; une ligne `InternalsVisibleTo` dans `RacingGame.Gameplay/RacingGame.Gameplay.csproj`.
  Validation : aucun `.cs` du jeu modifié ; deux passes identiques en Debug et deux en Release ; `--self-test` échoue sur chaque groupe altéré et sur un point décalé d'un ULP, avec le bon nom ; nombres égaux au tableau du design. Contrôles.
  Commit : `test(track): freeze a bit-exact fingerprint of the three tracks`

- [ ] ⏳ 1.2 Ajouter les tangentes à l'export de scène et corriger son commentaire périmé.

  Dépend de : rien.
  Fichiers : `RacingGameCasaEngine/Bootstrap/TrackRuntimeSceneExporter.cs`.
  Validation : deux exports identiques d'une piste ; contre un export d'avant, seules les empreintes de sommets changent. Contrôles.
  Commit : `test(racing-casa): hash the tangents in the scene export`

- [ ] ⏳ 1.3 Mesurer sans fenêtre le temps de chaque étape du calcul et des maillages.

  Dépend de : 1.1.
  Fichiers : `scripts/TrackFingerprint/MeasureMode.cs` (nouveau).
  Validation : médiane et 95e centile par étape et par piste, en Release, après chauffe, sur au moins 100 passes ; tableau noté sous cette tâche avec la machine. Empreinte.
  Commit : `perf(track): measure the cost of each track rebuild stage`

- [ ] ⏳ 1.4 Re-figer le seul groupe « Physique » après la fermeture du profil de piste.

  Dépend de : 1.1, et tâche 5.1 de `restore-original-speed-scale`.
  Fichiers : `scripts/TrackFingerprint/reference/`.
  Validation : avant de re-figer, tous les autres groupes sont identiques et seuls les échantillons physiques proches de la ligne de départ changent. Si G1 5.1 est intégrée avant 1.1, la référence la contient déjà et cette tâche est cochée sans commit.
  Commit : `test(track): refreeze the physics fingerprint with the closed profile`

## 2. Lot B : entrée neutre et plan partagé (sans E1)

- [ ] ⏳ 2.1 Donner au calcul une description neutre de la piste, origine comprise ; le lecteur `.Track` la remplit (design, décisions 2 et 5).

  Dépend de : 1.4 (G1 modifie une ligne de `RaceTrackLayout.cs`).
  Fichiers : `RacingGame.Gameplay/Track/RaceTrackLayout.cs`, `RaceTrackLayoutTypes.cs`, `LegacyTrackFileReader.cs`, `LegacyTrackSceneFactory*.cs` ; `ReferenceTrackSpace.cs` et `ReferenceSceneSnapshot.cs` de `RacingGameCasaEngine/Bootstrap/` ; lecture des étapes dans `scripts/TrackFingerprint/`, sans toucher au fichier de 1.3.
  Validation : Empreinte, référence intacte ; un point extrême déplacé en mémoire laisse le terrain identique au bit près. Contrôles.
  Commit : `refactor(track): compute the road from a format-neutral description`

- [ ] ⏳ 2.2 Ajouter le plan partagé par révision ; calculer les décors à la demande ; y brancher les générateurs (design, décision 7).

  Dépend de : 2.1.
  Fichiers : nouveau magasin dans `RacingGame.Gameplay/Track/` ; `RaceTrackLayout.cs`, `LegacyTrackSceneFactory.Generators.cs` ; `Components/RaceTrackGeneratorComponent.cs` et ses quatre dérivés.
  Validation : Empreinte ; un compteur montre un seul calcul au chargement d'un monde pour les générateurs ; deux jeux d'écarts donnent deux plans ; le dernier utilisateur parti, le plan est libéré. Contrôles.
  Commit : `perf(track): share one track layout per revision`

- [ ] ⏳ 2.3 Faire lire le plan partagé à la physique, la rafraîchir et remettre les indices des deux modes de conduite à « inconnu ».

  Dépend de : 2.2 et `restore-original-speed-scale` (mêmes fichiers).
  Fichiers : `Components/RaceTrackPhysicsComponent.cs`, `ArcadeVehicleDynamicsSolver.cs`, `SimulationVehicleDynamicsSolver.cs`.
  Validation : Empreinte ; après passage à une route plus courte, le contact trouvé est celui d'une recherche complète ; la sortie du banc de conduite de G1 (`scripts/RgceDrivingBench`) est identique avant et après. Contrôles.
  Commit : `feat(track): refresh the track physics when the layout changes`

## 3. Lot C : conversion

- [ ] ⏳ 3.1 P1 : avancer le sous-module `CasaEngine` sur E1 complet et la tâche 1.6 de E2.

  Dépend de : E1 et E2 1.6, terminés, relus, contrôles passés, committés sur `chantier/rgce-editor-project` du moteur.
  Fichiers : pointeur `CasaEngine`.
  Validation : Contrôles ; Empreinte si 1.1 est intégrée ; banc d'images complet identique à sa référence.
  Commit : `chore(engine): update CasaEngine for spline assets and exact typed data`

- [ ] ⏳ 3.2 Définir la donnée de piste : lecture et écriture exactes, et son schéma dans la fonction unique d'inscription (design, décision 4).

  Dépend de : 2.1, 3.1, et 2.1 de `run-the-game-from-the-editor`.
  Fichiers : nouveaux fichiers dans `RacingGame.Gameplay/Track/Data/` ; une ligne dans la fonction d'inscription de G3 ; `scripts/TrackFingerprint/TrackDataMode.cs` (nouveau, contrôle de relecture).
  Validation : les données des trois pistes, écrites dans un dossier temporaire et relues par le moteur, ont les mêmes bits, `-0` compris ; un champ absent donne une erreur qui nomme le fichier et le champ ; une seconde inscription échoue. Contrôles.
  Commit : `feat(track): add the track data asset`

- [ ] ⏳ 3.3 Écrire le convertisseur, convertir les trois pistes et basculer la lecture du jeu ; écrire l'ADR-0054.

  Dépend de : 2.2, 3.2, 4.2, et 1.7 et 2.2 de G3 (inscription dans l'exécutable et le cuiseur).
  Fichiers : `scripts/LegacyTrackConverter/**` (nouveau) ; `RacingGameCasaEngine/Content/Tracks/*` et `Content/AssetInfos.json` ; `LegacyTrackSceneFactory.Generators.cs`, nouveau lecteur de courbe ; `scripts/TrackFingerprint/` (contrôles source et contenu) ; `scripts/RgceAssetCooker/RoundTripChecker.cs` ; appel de l'inscription dans `scripts/RgceDrivingBench/` si G3 3.3 ne l'a pas fait ; `docs/decisions/0054-*.md` et `README.md`.
  Validation : contrôles source et contenu identiques à la référence ; identifiants des trois données inchangés ; un second lancement du convertisseur refuse d'écrire ; `--roundtrip` sur une copie rend les courbes et les données identiques ; export des trois scènes identique à celui de 1.2 ; les trois mondes montrent leur route dans l'éditeur. Contrôles.
  Commit : `feat(track): convert the three tracks to spline assets`

- [ ] ⏳ 3.4 Retirer les `.Track` du contenu et leur lecteur du jeu ; le lecteur passe dans le convertisseur. La lecture des `.CombiModel` reste.

  Dépend de : 3.3.
  Fichiers : `Content/Tracks/*.Track`, `Track/LegacyTrackFileReader.cs`, `Race/RaceBootstrapAssets.cs`, `scripts/LegacyTrackConverter/`, documents et validateurs qui citent les `.Track`.
  Validation : sortie de compilation neuve sans `.Track` ; aucune mention du format dans le code du jeu ; contrôle source toujours identique ; banc d'images identique à sa référence. Contrôles.
  Commit : `refactor(track): stop shipping and reading the .Track files`

- [ ] ⏳ 3.5 Ajouter l'entité `RaceCurve` et `RaceTrackComponent` aux trois mondes de course (design, décisions 6 et 7).

  Dépend de : 3.3.
  Fichiers : `Components/RaceTrackComponent.cs` (nouveau, classe partielle), `Race/RaceWorldTemplates.cs`, `scripts/RgceAssetCooker/WorldVerifier.cs`, les trois mondes de course.
  Validation : 663, 918 et 1 759 entités ; diff des mondes réduit à l'entité ajoutée ; `RaceCurve` enregistrée en `EveryFrame`, politiques des autres entités inchangées ; export de scène identique ; avertissement si l'entité est déplacée. Contrôles.
  Commit : `feat(track): place the track curve in the race worlds`

## 4. Lot D : RacingGame devient un plugin

- [ ] ⏳ 4.1 P2 : avancer le sous-module `CasaEngine` sur E2 et E3 complets.

  Dépend de : 3.1 ; E2 et E3, terminés, relus, contrôles passés, committés sur `chantier/rgce-editor-project` du moteur.
  Fichiers : pointeur `CasaEngine`.
  Validation : Contrôles ; Empreinte ; banc d'images complet identique à sa référence ; l'éditeur ouvre le projet, encore en `GameplayDllName`, et recharge les scripts.
  Commit : `chore(engine): update CasaEngine for project plugins and viewport handles`

- [ ] ⏳ 4.2 Convertir RacingGame en plugin, partie jeu seule (design, décision 12).

  Dépend de : 4.1, et 2.1 de G3.
  Fichiers : `RacingGameCasaEngine/Content/Plugins/RacingGame/RacingGame.casaplugin` (nouveau), `Content/RacingGameCasaEngine.json`, `RacingGame.Gameplay/RacingGame.Gameplay.csproj` (dossier de copie), `RacingGame.Gameplay/Plugin.cs` (appel de l'inscription par `PluginContext.Assets`, si G3 3.3 ne l'a pas fait), `RacingGameCasaEngine/RacingGameCasaEngine.csproj` (exclusions), `.gitignore`, `scripts/generate_rgce_content_assets.py` (fichiers de projet non catalogués), `AGENTS.md` et README qui citent l'ancien chemin.
  Validation : ancienne DLL supprimée de `Content/` ; l'éditeur ouvre un monde de course sans composant inconnu, compile et recharge deux fois sans doublon de schéma ni contexte retenu ; Play et l'exécutable se comportent comme avant la tâche ; sortie neuve sans manifeste, DLL de `Content` ni binaire d'éditeur, prouvé avec un faux fichier dans `Binaries/Editor` ; un manifeste au chemin faux échoue avec un message. Banc d'images identique. Contrôles.
  Commit : `feat(racing-casa): turn the gameplay assembly into a project plugin`

## 5. Lot E : reconstruction en direct

- [ ] ⏳ 5.1 Lire la courbe au tick de `RaceCurve` et reconstruire route, bords et physique une fois l'édition fermée (design, décisions 7 et 8). Annoncer la reconstruction validée par un événement du jeu.

  Dépend de : 2.3, 3.5.
  Fichiers : magasin de plans, `Components/RaceTrackComponent.cs`, `Components/RaceTrackGeneratorComponent.cs`.
  Validation : rien n'est construit pendant `Changed` ; un point déplacé par code dans un monde de course donne les mêmes maillages, au bit près, qu'un monde rechargé ; retour en arrière : Empreinte ; 200 modifications de suite ne laissent aucun tampon graphique de trop ; sans changement, le tick n'alloue rien. Banc d'images identique. Contrôles.
  Commit : `feat(track): rebuild the track when its curve changes`

- [ ] ⏳ 5.2 Mesurer la reconstruction dans l'éditeur, carte graphique comprise, et choisir l'aperçu ; écrire l'ADR-0055.

  Dépend de : 1.3, 5.1.
  Fichiers : `docs/decisions/0055-*.md` et `README.md`, renvois dans les ADR 0023 et 0042. Le code de mesure est temporaire et retiré.
  Validation : tableau par étape pour les trois pistes, sous verrou ; choix obtenu par la règle de la décision 8 et noté dans l'ADR, avec la règle des retouches (décision 9) et les deux parties du plugin (décisions 11 et 12).
  Commit : `docs(decisions): record the live track rebuild and the hand edit rules`

- [ ] ⏳ 5.3 Faire l'aperçu choisi pendant le geste.

  Dépend de : 5.2.
  Fichiers : magasin de plans, `Components/RaceTrackComponent.cs`, `Components/RaceTrackGeneratorComponent.cs` et ses dérivés.
  Validation : sur Expert, 95e centile dans le budget retenu ; nombre d'entités constant pendant le geste ; abandon : maillages de départ au bit près. Contrôles.
  Commit : `feat(track): preview the road while a point is dragged`

## 6. Lot F : régénération

- [ ] ⏳ 6.1 Créer `RacingGame.Editor` avec le moteur de régénération : liste de génération, reconnaissance des retouches, filtrage, différence (design, décision 9).

  Dépend de : 2.2.
  Fichiers : `RacingGame.Editor/**` (nouveau), `RacingGame.slnx`, `scripts/TrackRegenerationCheck/**` (nouveau, contrôle sans fenêtre), une ligne `InternalsVisibleTo` par projet dans `RacingGame.Gameplay.csproj`.
  Validation : zéro faux « modifié » sur les 3 298 décors après un aller-retour d'enregistrement ; courbe inchangée : aucune différence ; cas déplacé, renommé, copié, ajouté, supprimé et retouche annulée ; une entité retirée puis reprise est la même instance ; un test négatif prouve que chaque cas peut échouer. Contrôles.
  Commit : `feat(track-editor): regenerate track objects around hand edits`

- [ ] ⏳ 6.2 Enregistrer la liste de génération dans `RaceTrackComponent` et l'écrire dans les trois mondes.

  Dépend de : 3.5, 6.1.
  Fichiers : `Components/RaceTrackComponent.Generation.cs` (nouveau, pour ne pas gêner le lot E), `scripts/RgceAssetCooker/WorldWriter.cs`, `WorldVerifier.cs` et `RgceAssetCooker.csproj`, les trois mondes de course.
  Validation : diff des mondes réduit à la liste ; tailles avant et après notées ; un monde sans liste se charge encore ; liste absente de l'inspecteur. Contrôles.
  Commit : `feat(track): store the last generation in the race worlds`

- [ ] ⏳ 6.3 Faire garder les retouches par `--worlds`, et les lister par `--worlds --verify`.

  Dépend de : 6.2.
  Fichiers : `scripts/RgceAssetCooker/WorldWriter.cs`, `WorldVerifier.cs`, `Program.cs`, `README.md`.
  Validation : sur une copie du contenu, un décor déplacé, un ajouté et un supprimé survivent à deux `--worlds` ; la vérification les liste et sort en 0 ; une entité générée altérée par le constructeur sort en 1 ; contenu non retouché : aucun octet changé. Contrôles.
  Commit : `feat(asset-cooker): keep hand edits when the race worlds are cooked`

## 7. Lot G : partie éditeur du plugin

- [ ] ⏳ 7.1 Déclarer la partie éditeur et régénérer décors, checkpoints et départ à la fin d'un geste (design, décision 11).

  Dépend de : 4.2, 5.1, 6.2.
  Fichiers : `RacingGame.Editor/` (entrée du plugin, dossier de copie), section `Editor` de `RacingGame.casaplugin`, `.gitignore`.
  Validation : par commandes distantes, un geste donne une seule entrée d'annulation, écrite avant la régénération ; annuler puis rétablir rendent les entités attendues, et « rétablir » reste possible après la régénération ; rien ne change dans le monde pendant Play ; un repère de tunnel déplacé avec l'outil de courbe déplace le tunnel ; deux rechargements sans double abonnement ; sortie neuve sans `RacingGame.Editor`, jeu lancé sans elle. Contrôles.
  Commit : `feat(track-editor): regenerate the track objects after an edit`

## 8. Contrôle d'ensemble

- [ ] ⏳ 8.1 Vérifier l'ensemble par commandes distantes, sur une copie du projet, et mettre à jour `ai-agent/HANDOVER.md` et le guide d'édition des pistes.

  Dépend de : tous les lots. Pour rouler : Play si la tâche 4.6 de G3 est faite ; sinon enregistrer la copie du projet et lancer l'exécutable actuel sur elle. G3 5.2, qui réduit l'exécutable, vient après 4.6 : l'un des deux moyens existe toujours.
  Validation : ouvrir `TrackBeginner`, déplacer un palmier, tirer un point de la courbe, capturer pendant et après le geste, rouler, enregistrer, rouvrir ; route changée, palmier à sa place, trois checkpoints, voiture en contact avec la nouvelle route. Sur le vrai contenu : Empreinte, banc d'images complet identique à sa référence. Contrôles. Revue par un agent neuf.
  Commit : `docs(ai-agent): record the editable tracks`

- [ ] ⏳ 8.2 Scénario de l'auteur, à essayer dans l'éditeur :

  1. Ouvrir le projet, puis `Worlds/Race/TrackBeginner.world`.
  2. Déplacer un palmier proche de la route.
  3. Choisir l'entité `RaceCurve`, cliquer un point de la courbe et le tirer : la route suit la souris.
  4. Relâcher : glissières, colonnes, décors et checkpoints se remettent en place ; le palmier déplacé n'a pas bougé.
  5. Rouler sur la partie modifiée : la voiture suit la nouvelle route. Avec Play si G3 4.6 est faite ; sinon, essai sur une copie du projet, enregistrée puis lancée avec l'exécutable actuel.
  6. Revenir à l'éditeur et faire Ctrl+Z : la route et les décors reprennent leur forme.
  7. Fermer sans enregistrer, ou enregistrer si la nouvelle piste plaît. Dans ce cas, l'empreinte du contenu et le banc sont re-figés pour cette piste, avec son accord.

  Dépend de : 8.1.
  Validation : accord de l'auteur, noté ici.
  Commit : `docs(openspec): record the author's track editing trial`

## Workflow follow-up

- Archiver le changement (`openspec-archive-change`) après l'accord de l'auteur : les deltas rejoignent les specs.
- Push seulement à sa demande, le moteur avant le jeu.
