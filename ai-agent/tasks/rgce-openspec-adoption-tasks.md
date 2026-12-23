# Plan agent IA — Adoption d'OpenSpec dans RacingGame

Demande de l'auteur du 2026-12-23 : « une fois le moteur a jour, il faudra passer a openspec car le moteur l'utilise maintenant ». Modèle suivi : `CasaEngine/docs/tasks/openspec-adoption-tasks.md`. **Approuvé par l'auteur le 2026-12-23 (AUTO).**

## Objectif

Les nouveaux chantiers du jeu se planifient avec OpenSpec, comme ceux du moteur : skills installés, `openspec/config.yaml` écrit, règles des agents dans un `AGENTS.md` court, et quatre specs qui décrivent le jeu actuel.

Hors périmètre : tout changement de code, d'asset ou d'image ; la migration des plans existants ; le moteur et son propre `openspec/` ; le push.

## État vérifié (2026-12-23)

- `origin/remaster` = `125b8e2`, moteur `2a872be57`, qui a `openspec/` et ses skills.
- CLI `openspec` 2.4.2 installé, la version adoptée par le moteur. Sous Windows, il écrit des copies des skills pour Claude Code et non des liens (décision D12 du moteur).
- Le jeu n'a ni `openspec/`, ni `AGENTS.md`, ni `.claude/` ou `.agents/` versionnés ; `.gitignore` n'exclut aucun de ces chemins.
- Ses plans sont dans `ai-agent/tasks/`, ses ADR dans `docs/decisions/` (dernière : 0050), ses règles de travail dans `ai-agent/HANDOVER.md` §5, en partie périmées.

## Décisions de l'auteur (2026-12-23)

| Réf | Décision |
|---|---|
| D1 | Les règles pour les agents vont dans un `AGENTS.md` court, propre au jeu, complété par `openspec/config.yaml`. |
| D2 | Mêmes outils que le moteur : Claude Code, Codex et GitHub Copilot, sans l'agent Copilot cloud. |
| D3 | Specs de base : caméra de course, rendu de la course, écrans et HUD, cuisson des assets. |

## Points proposés, repris du moteur

| Réf | Proposition |
|---|---|
| P1 | OpenSpec 2.4.2, skills installés dans le projet ; artefacts en français, avec les titres de structure et SHALL/MUST en anglais. |
| P2 | Un nouveau chantier est un changement dans `openspec/changes/`. Les plans existants restent dans `ai-agent/tasks/`. |
| P3 | `openspec/` du jeu et du moteur sont indépendants. Un changement du jeu qui dépend du moteur cite l'identifiant du changement du moteur et attend qu'il soit archivé. |
| P4 | Un `CLAUDE.md` d'une ligne importe `AGENTS.md` (`@AGENTS.md`), pour que Claude Code le lise aussi. |
| P5 | Une ADR (0051) enregistre l'adoption. |
| P6 | Les specs décrivent le comportement actuel vu dans le code, y compris ce que portent des ADR encore `Proposed`, qui sont signalées comme telles. Elles ne valident pas ces ADR. |

## Règles

Branche `chantier/rgce-openspec-adoption`, un commit par tâche avec ce plan à jour, `git add` fichier par fichier, aucun push. Rien n'est affirmé dans une spec sans fichier source cité. Une contradiction entre code, ADR et documents : ⚠️ et question à l'auteur.

## Tâches

### ✅ T1 — Initialiser OpenSpec

- `openspec init --tools claude,codex,github-copilot --scope project --language "French (fr-FR)" --no-copilot-cloud --no-animation .`, puis relevé de chaque fichier créé.
- Validation : `openspec validate --all` passe ; aucun fichier existant modifié.
- Commit : `chore(openspec): initialize OpenSpec 2.4.2 for Claude Code, Codex and Copilot`

> Validation (2026-12-23) : 28 fichiers créés sous `openspec/`, `.agents/skills/` et `.claude/skills/` (7 skills, copiés pour Claude Code), aucun fichier existant modifié ; `openspec validate --all` : « No items found to validate. », attendu sans spec.

### ✅ T2 — `AGENTS.md`, `CLAUDE.md` et `config.yaml`

- `AGENTS.md` : builds, contrôles du cuiseur, verrou de lancement, banc et référence, sous-modules, correction dans le moteur, langue, git, plans OpenSpec. `config.yaml` : contexte, règles par artefact, actions de fin (builds et contrôles, revue indépendante, ADR). Index et renvois mis à jour ; ADR-0051.
- Validation : `openspec validate --all` ; `openspec lifecycle actions` liste les actions ; chaque commande citée existe et a été lancée.
- Commit : `docs(agents): make OpenSpec changes the plan format for new work`

> Validation (2026-12-23) : `openspec validate --all` passe ; `openspec lifecycle actions` liste les quatre actions ; les deux builds à 0 erreur ; les quatre contrôles du cuiseur et les trois scripts Python d'`AGENTS.md` §5 à 0 écart. Index, passation et modèle de plan renvoient à `AGENTS.md` et à l'ADR-0051.

### ✅ T3 à T6 — Specs de base

| Tâche | Spec | Sources principales |
|---|---|---|
| ✅ T3 | `race-camera` | `ChaseCameraRigComponent`, `RaceWorldTemplates`, ADR-0047 |
| ✅ T4 | `race-rendering` | mondes de course, ombre, ambiant, ciel, soleil ; ADR-0043, 0044, 0046, 0048, 0049 |
| ✅ T5 | `screens-and-hud` | écrans, view models, options et leur enregistrement ; ADR des écrans |
| ✅ T6 | `asset-cooking` | `scripts/RgceAssetCooker`, catalogue, mondes, profil d'import ; ADR-0042 et 0050 |

- Les quatre rédactions se font en parallèle, une spec par agent ; je relis chacune contre le code.
- Validation : `openspec validate --all` ; chaque exigence cite sa source.
- Commits : `docs(openspec): add the baseline spec of <sujet>`, un par spec.

> T3 (2026-12-23) : 17 exigences écrites depuis le code, contrôlées par un agent neuf qui a corrigé 3 fautes, relues ; `openspec validate --all` passe.

> T4 (2026-12-23) : 18 exigences écrites depuis le code, contrôlées par un agent neuf qui a corrigé 6 fautes, relues ; `openspec validate --all` passe.

> T5 (2026-12-23) : 18 exigences écrites depuis le code, contrôlées par un agent neuf qui a corrigé 2 fautes, relues ; `openspec validate --all` passe.

> T6 (2026-12-23) : 18 exigences écrites depuis le code, contrôlées par un agent neuf qui a corrigé 3 fautes, relues ; `openspec validate --all` passe.

### ✅ T7 — Vérification indépendante et clôture

- Un vérificateur neuf contrôle les exigences contre le code et les commandes d'`AGENTS.md`. Passation et index à jour.
- Commit : `docs(ai-agent): close the OpenSpec adoption`

> Validation (2026-12-23) : quatre agents neufs ont contrôlé les specs (14 fautes corrigées), un cinquième les règles : les deux builds et les sept contrôles d'`AGENTS.md` §5 rejoués, à 0 erreur et 0 écart. Trois formulations corrigées : captures dans `RacingGameOriginal/` (ADR-0015), sous-modules du moteur, modèle de plan. Non rejoués, car rien d'exécutable ne change : le jeu, le banc et les tests du moteur.

## Points ouverts

Trouvés à la lecture du code, vérifiés par un agent neuf, sans lancer le jeu. Hors du périmètre de ce plan, ils sont repris par le changement OpenSpec `fix-code-reading-defects` (colonne « Suite »).

| Réf | Sujet | Preuve | Suite |
|---|---|---|---|
| O1 | Caméra libre (F1) : la vue part en miroir gauche-droite à l'activation, le lacet initial ayant le mauvais signe. | `DebugFreeCameraComponent.InitializeFromCamera` ; formule rejouée sur la DLL de MonoGame | Corrigé par `fix-code-reading-defects`, tâche 1.1. |
| O2 | Un `front-end-options.json` illisible arrête le jeu à chaque démarrage. | `FrontEndOptionsPersistence.Load`, appelé sans protection par le constructeur du jeu ; `display-settings.json` est protégé | Corrigé par `fix-code-reading-defects`, tâche 2.1. |
| O3 | En marche arrière, la caméra s'éloigne (5 à 7 m d'écart) alors que celle de l'original se rapproche. P4 du plan de la caméra demandait la vitesse signée, et sa note de la ligne 214 dit à tort que c'est fait. | `CarPerformanceProfile.cs:125-131` ; `RacingGameOriginal/Core/GameLogic/CarPhysics.cs:1218-1220` | Corrigé par `fix-code-reading-defects`, tâche 1.2, note de la ligne 214 comprise : en marche arrière, la caméra garde la distance d'arrêt, écart voulu avec l'original. |
| O4 | Textes d'aide incomplets : Échap en fin de course, Back de la manette pour la pause, molette pour la distance de la caméra. | `RaceHudScreen.cs:92`, `Pause.xaml:13`, `RaceFrontEndCatalog.cs` | Corrigé par `fix-code-reading-defects`, tâche 2.2. |
| O5 | Textes périmés : commentaires de `RaceMaterialRecipe.cs`, `RaceMaterialRecipes.cs`, `ChaseCameraRigComponent.cs` et `RacingGameImportProfiles.cs`, `docs/legacy-import-profile.md`, README du cuiseur et des assets, et des détails de plusieurs ADR (0018, 0021, 0024, 0026, 0028, 0042, 0044, 0045, 0047). | Rapports des vérificateurs des specs | Corrigé par `fix-code-reading-defects`, tâche 3.1, sauf deux restes ouverts : les détails des ADR, qui ne se réécrivent pas, et la section « Car paint » du README des assets, qui dit que la peinture se choisit par le nom de l'emplacement alors que le jeu teste le vernis (`LegacyCarVisualFactory.cs:144`). |

Déjà connus et voulus, ou prévus : l'option Post Screen Effects sans effet (D14 du plan des écrans), la musique non jouée et les meilleurs temps non enregistrés (`docs/racinggame-casaengine-migration-plan.md`, étapes 15.1 et 14).
