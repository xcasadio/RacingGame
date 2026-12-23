# Tasks

Chaque tâche cochée correspond à un commit qui inclut la mise à jour de ce fichier. L'icône donne le statut : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (question écrite sous la tâche, arrêt). Branche `chantier/rgce-code-reading-fixes`, partie de `chantier/rgce-openspec-adoption`, qui n'est pas encore dans `remaster`. Rien n'est poussé.

« Contrôles » désigne les deux builds et les sept contrôles d'`AGENTS.md` §5, à 0 erreur et 0 écart.

## 1. Caméra

- [x] ✅ 1.1 Corriger le lacet initial de `DebugFreeCameraComponent` (design, décision 1).

  Validation : le programme jetable appelle le calcul des angles et compare la direction rebâtie à celle de départ, pour des caps tous les 15° et des tangages de -1,4 à 1,4 rad : écart de 1 mrad au plus. Contrôles.
  Commit : `fix(racing-casa): keep the view direction when the free camera is switched on`

  > Validation (2026-12-23) : 120 directions, écart maximal 0,000 mrad ; le même contrôle échouait avant la correction (vue retournée de 180° à 90° de cap). Contrôles à 0. À essayer en jeu par l'auteur (F1).

- [ ] ⏳ 1.2 Garder la distance d'arrêt en marche arrière (design, décision 2) : `IsReversing`, rapport nul dans `ChaseCameraRigComponent`, ADR-0052 et sa ligne d'index, notes datées sous le tableau des points P1 à P11 (renvoi à P4) et sous la validation de T2.1 dans `ai-agent/tasks/rgce-original-race-camera-tasks.md`, qui disent que la vitesse signée est utilisée.

  Validation : en recul forcé en arcade, distance relevée dans la poursuite sur le repère de la pose : 3,78 m derrière la voiture à 0,05 m près une fois le lissage fini, et nettement plus sans la correction ; en simulation, `IsReversing` vrai et rapport nul quand la vitesse signée est négative ; en marche avant, la distance suit toujours la formule ; la modification temporaire est retirée avant le commit. Contrôles.
  Commit : `fix(racing-casa): keep the standstill chase distance when the car reverses`

## 2. Réglages et aides

- [ ] ⏳ 2.1 Protéger `FrontEndOptionsPersistence.Load` (design, décision 3).

  Validation : le programme jetable lit, dans un dossier temporaire, un fichier absent, vide, tronqué, une racine qui n'est pas un objet, une valeur « abc » pour un volume et un fichier valide ; état inchangé dans les cas invalides, erreur journalisée, octets du fichier inchangés, puis écriture et relecture correctes. Les fichiers de réglages du joueur gardent leur empreinte SHA-1. Contrôles.
  Commit : `fix(racing-casa): start with the default options when the options file is unreadable`

- [ ] ⏳ 2.2 Compléter les textes des aides (design, décision 4), dans le code, `Pause.xaml` et les fichiers `.design.json` de `Help` et `RaceHud`.

  Validation : `--capture-ui-screens`, deux passes identiques ; contre `c4`, seules `ui-help`, `ui-pause` et `ui-race-finished` changent, dans les seules zones de texte ; aucun débordement ; images montrées à l'auteur. Contrôles.
  Commit : `fix(racing-casa): name every accepted control in the help texts`

## 3. Textes périmés

- [ ] ⏳ 3.1 Corriger les textes sans toucher au comportement :
  - commentaires de `RaceMaterialRecipe.cs`, `RaceMaterialRecipes.cs` (panneaux et tunnel), `ChaseCameraRigComponent.cs` (bornes, centre de l'orbite, fin de la descente, `PinScreenAnimations`), `RacingGameImportProfiles.cs`, `RaceFrontEndState.cs` et `RaceGameMode.cs` (`PinScreenAnimations`), `RacingGame.Gameplay.csproj` ;
  - aide de `--check` dans `scripts/RgceAssetCooker/Program.cs`, et message sur les matériaux dans `LegacyGltfModelReader.cs` ;
  - `scripts/RgceAssetCooker/README.md` (ambiante, occlusion, `--check`), `RacingGameCasaEngine/Assets/README.md` (bornes, matériaux `lit-pbr`, entité `Sun`, textures du halo du soleil), `docs/legacy-import-profile.md`, note de l'étape 11 de `docs/racinggame-casaengine-migration-plan.md` ;
  - statut des points O1 à O5 dans `ai-agent/tasks/rgce-openspec-adoption-tasks.md`.

  Validation : le diff des `.cs` et du `.csproj` ne contient que des commentaires et des textes de message ; chaque nouvelle phrase est relue contre le code. Contrôles.
  Commit : `docs(racing-casa): correct the comments and guides the code has outgrown`

## 4. Contrôle d'ensemble

- [ ] ⏳ 4.1 Vérifier l'ensemble et mettre à jour `ai-agent/HANDOVER.md` : `--smoke-frontend` sort en 0 ; banc complet contre `c4`, où seules les trois images de 2.2 changent ; exports et audits de la voiture identiques ; réglages du joueur intacts ; revue par un agent neuf.

  Commit : `docs(ai-agent): record the fixes of the code reading`

## Workflow follow-up

- L'auteur essaie F1 et la marche arrière en jeu, et décide de la nouvelle référence du banc.
- Archiver le changement (`openspec-archive-change`) après son accord : les deltas rejoignent les specs.
- Push seulement à sa demande.
