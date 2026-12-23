# Tasks

Chaque tâche cochée correspond à un commit qui inclut la mise à jour de ce fichier. L'icône donne le statut : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (question écrite sous la tâche, arrêt). Branche `chantier/rgce-code-reading-fixes`, partie de `chantier/rgce-openspec-adoption`, qui n'est pas encore dans `remaster`. Rien n'est poussé.

« Contrôles » désigne les deux builds et les sept contrôles d'`AGENTS.md` §5, à 0 erreur et 0 écart.

## 1. Caméra

- [x] ✅ 1.1 Corriger le lacet initial de `DebugFreeCameraComponent` (design, décision 1).

  Validation : le programme jetable appelle le calcul des angles et compare la direction rebâtie à celle de départ, pour des caps tous les 15° et des tangages de -1,4 à 1,4 rad : écart de 1 mrad au plus. Contrôles.
  Commit : `fix(racing-casa): keep the view direction when the free camera is switched on`

  > Validation (2026-12-23) : 120 directions, écart maximal 0,000 mrad ; le même contrôle échouait avant la correction (vue retournée de 180° à 90° de cap). Contrôles à 0. À essayer en jeu par l'auteur (F1).

- [x] ✅ 1.2 Garder la distance d'arrêt en marche arrière (design, décision 2) : `IsReversing`, rapport nul dans `ChaseCameraRigComponent`, ADR-0052 et sa ligne d'index, notes datées sous le tableau des points P1 à P13 (renvoi à P4) et sous la validation de T2.1 dans `ai-agent/tasks/rgce-original-race-camera-tasks.md`, qui disent que la vitesse signée est utilisée.

  Validation : en recul forcé en arcade, distance relevée dans la poursuite sur le repère de la pose : 3,78 m derrière la voiture à 0,05 m près une fois le lissage fini, et nettement plus sans la correction ; en simulation, `IsReversing` vrai et rapport nul quand la vitesse signée est négative ; en marche avant, la distance suit toujours la formule ; la modification temporaire est retirée avant le commit. Contrôles.
  Commit : `fix(racing-casa): keep the standstill chase distance when the car reverses`

  > Validation (2026-12-23), voiture 1 sur Expert, distance de vue 1, rapport et distance relevés dans la poursuite : recul forcé en arcade jusqu'à 91,7 mph, œil à 3,778 m pendant tout le recul, contre 6,54 m sans la correction (rapport 0,318) ; en simulation, 1094 poses en recul (2,3 mph au plus), `IsReversing` vrai et rapport nul sur toutes ; en marche avant, à la vitesse maximale tenue, 12,440 à 12,449 m pour 12,444 m attendus. Quand la vitesse change, l'écart à la formule atteint 0,77 m : c'est le retard du lissage existant, la formule lissée de 10 % par pose de 1/60 s donne la distance relevée à 8 mm près. Modification temporaire retirée. Contrôles à 0. À essayer en jeu par l'auteur.

## 2. Réglages et aides

- [x] ✅ 2.1 Protéger `FrontEndOptionsPersistence.Load` (design, décision 3).

  Validation : le programme jetable lit, dans un dossier temporaire, un fichier absent, vide, tronqué, une racine qui n'est pas un objet, une valeur « abc » pour un volume et un fichier valide ; état inchangé dans les cas invalides, erreur journalisée, octets du fichier inchangés, puis écriture et relecture correctes. Les fichiers de réglages du joueur gardent leur empreinte SHA-1. Contrôles.
  Commit : `fix(racing-casa): start with the default options when the options file is unreadable`

  > Validation (2026-12-23) : le programme jetable lit un fichier absent, vide, tronqué, deux racines qui ne sont pas un objet (`[1]`, `null`), « abc » pour le dernier volume lu, un booléen nul et un fichier valide, plus une clé seule et un mode de conduite inconnu : état par défaut entier, ligne `[Error]` au journal et contenu du fichier inchangé dans les six cas invalides ; un fichier abîmé réécrit par `Save` se relit. Les six cas invalides échouaient avant la correction. Le jeu n'a pas été lancé avec un fichier abîmé. Empreintes des réglages du joueur inchangées. Contrôles à 0.

- [x] ✅ 2.2 Compléter les textes des aides (design, décision 4), dans le code, `Pause.xaml` et les fichiers `.design.json` de `Help` et `RaceHud`.

  Validation : `--capture-ui-screens`, deux passes identiques ; contre `c4`, seules `ui-help`, `ui-pause` et `ui-race-finished` changent, dans les seules zones de texte ; aucun débordement ; images montrées à l'auteur. Contrôles.
  Commit : `fix(racing-casa): name every accepted control in the help texts`

  > Validation (2026-12-23), 1920×1080 : `--capture-ui-screens`, deux passes identiques au pixel sur les 10 images ; contre `c4`, sept images identiques et trois changées, dans les seules lignes de texte : `ui-help` (lignes 584 à 605 et 710 à 731), `ui-pause` (502 à 550), `ui-race-finished` (640 à 729). Aucun débordement : la pause et la fin de course restent sur deux lignes dans leur cadre. La ligne de la caméra dans l'aide est désormais la plus longue et finit à x = 1883 sur 1920 ; sa position et son échelle suivent la largeur de la fenêtre, elle tient donc de même aux autres résolutions (déduit du code, non capturé). Images dans `artifacts/engine-2a872be57/t22/ref/ui-a/`, à montrer à l'auteur. Contrôles à 0.

## 3. Textes périmés

- [x] ✅ 3.1 Corriger les textes sans toucher au comportement :
  - commentaires de `RaceMaterialRecipe.cs`, `RaceMaterialRecipes.cs` (panneaux et tunnel), `ChaseCameraRigComponent.cs` (bornes, centre de l'orbite, fin de la descente, `PinScreenAnimations`), `RacingGameImportProfiles.cs`, `RaceFrontEndState.cs` et `RaceGameMode.cs` (`PinScreenAnimations`), `RacingGame.Gameplay.csproj` ;
  - aide de `--check` dans `scripts/RgceAssetCooker/Program.cs`, et message sur les matériaux dans `LegacyGltfModelReader.cs` ;
  - `scripts/RgceAssetCooker/README.md` (ambiante, occlusion, `--check`), `RacingGameCasaEngine/Assets/README.md` (bornes, matériaux `lit-pbr`, entité `Sun`, textures du halo du soleil), `docs/legacy-import-profile.md`, note de l'étape 11 de `docs/racinggame-casaengine-migration-plan.md` ;
  - statut des points O1 à O5 dans `ai-agent/tasks/rgce-openspec-adoption-tasks.md`.

  Validation : le diff des `.cs` et du `.csproj` ne contient que des commentaires et des textes de message ; chaque nouvelle phrase est relue contre le code. Contrôles.
  Commit : `docs(racing-casa): correct the comments and guides the code has outgrown`

  > Validation (2026-12-23) : dans les `.cs` et le `.csproj`, seuls des commentaires, l'aide de `--check` et un message d'erreur changent ; chaque phrase est tirée du code (preuves par fichier relevées par l'exécutant). Contrôles à 0. Laissé, car hors de la liste : la section « Car paint » de `RacingGameCasaEngine/Assets/README.md` dit que la peinture se choisit par le nom de l'emplacement, alors que le jeu teste le vernis (`LegacyCarVisualFactory.cs:144`). Les détails périmés des ADR restent ouverts (O5).

## 4. Contrôle d'ensemble

- [x] ✅ 4.1 Vérifier l'ensemble et mettre à jour `ai-agent/HANDOVER.md` : `--smoke-frontend` sort en 0 ; banc complet contre `c4`, où seules les trois images de 2.2 changent ; exports et audits de la voiture identiques ; réglages du joueur intacts ; revue par un agent neuf.

  Commit : `docs(ai-agent): record the fixes of the code reading`

  > Validation (2026-12-23) : `--smoke-frontend` sort en 0 ; banc complet (`artifacts/engine-2a872be57/f1/`), passes a et b identiques, 73 images sur 76 identiques à `c4`, seules `ui-help`, `ui-pause` et `ui-race-finished` changent ; export et audits de la voiture identiques ; empreintes des réglages du joueur inchangées. Un premier banc, arrêté 16 fois sur 16 par la panne graphique, n'est pas compté. Revue par un agent neuf : aucun bug, quatre défauts de texte, trois corrigés dans `c048570` (non relu par cet agent), le quatrième (formulation de l'ADR-0052) laissé à l'auteur. Contrôles à 0.

## Workflow follow-up

- L'auteur essaie F1 et la marche arrière en jeu, et décide de la nouvelle référence du banc.
- Archiver le changement (`openspec-archive-change`) après son accord : les deltas rejoignent les specs.
- Push seulement à sa demande.
