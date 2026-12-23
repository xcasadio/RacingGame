# AGENTS.md — RacingGame

Règles pour les agents IA qui travaillent dans ce dépôt. Claude Code les lit par `CLAUDE.md`, qui importe ce fichier. Le sous-module `CasaEngine/` est un dépôt séparé, avec son propre `AGENTS.md`.

## 1. Le dépôt

- `RacingGameOriginal/` : sources du jeu d'origine, référence du portage. À ne pas modifier, sauf ses modes de capture pour le banc, à la demande de l'auteur (ADR-0015).
- `RacingGame/`, `RacingGame.Shared/`, `RacingGame.PipelineExtension/` : portage MonoGame historique.
- `RacingGameCasaEngine/` (exécutable, écrans, contenu) et `RacingGame.Gameplay/` (code de jeu, aussi chargé par l'éditeur) : portage sur CasaEngine, où se fait le travail courant.
- `scripts/` : outils, dont le cuiseur d'assets `RgceAssetCooker`, hors de la solution.
- `artifacts/` : sorties et scripts de banc, ignorés par git, propres à chaque copie de travail.

## 2. Principes

- **Ne rien inventer, ne rien supposer, demander.** Un comportement affirmé a été vu dans le code, mesuré, ou vient de l'auteur. Séparer les faits des hypothèses.
- Faire uniquement la tâche demandée ; une amélioration hors tâche se documente.
- **Pas de contournement côté jeu** : un défaut ou un manque du moteur se corrige dans le moteur, selon `CasaEngine/AGENTS.md`.
- L'original fait référence pour l'aspect et le comportement ; ses comportements accidentels se tranchent avec l'auteur.

## 3. Travail

1. Poser en une fois toutes les questions dont la réponse change le travail.
2. Au-delà d'un commit, un plan approuvé par l'auteur avant tout changement de code. Depuis le 2026-12-23 (ADR-0051), ce plan est un changement OpenSpec dans `openspec/changes/<id>/`, créé avec le skill `openspec-propose` et exécuté avec `openspec-apply-change`. Les plans déjà écrits restent dans `ai-agent/tasks/`.
3. Une tâche à la fois, statut à jour dans le commit de la tâche : ⏳ Todo · 🚧 In progress · 🧪 Needs testing · ✅ Done · ⚠️ Blocked. Pas de 🚧 en fin de session.
4. Information manquante ou contradiction : ⚠️, question écrite dans le plan, arrêt.
5. Une vérification indépendante avant de clore un chantier non trivial.

`openspec/config.yaml` porte les règles par artefact. Les skills `openspec*` de `.claude/skills/` sont des copies de `.agents/skills/`, régénérées par `openspec update` : ne pas les modifier à la main. L'`openspec/` du moteur est indépendant : un changement du jeu qui en dépend cite l'identifiant du changement du moteur, et sa tâche reste ⚠️ tant que celui-ci n'est pas terminé, relu, contrôlé et présent sur la branche d'intégration du moteur (décision de l'auteur du 2026-12-23 ; l'archivage n'est plus attendu). La règle de push du §4 ne change pas.

## 4. Git

- Une branche par chantier, depuis `master`, seule branche permanente du jeu. Jamais de commit direct sur `master`, ni sur `main` du moteur.
- Un commit par tâche, message en anglais `type(area): summary`. `git add` fichier par fichier.
- Jamais de push ni de fusion sans demande explicite de l'auteur. Le moteur se pousse avant le jeu, qui doit pointer sur un commit présent sur `origin/main` du moteur.
- Ne jamais indexer `.serena/`, `.codegraph/` ni `log.txt`. Ne pas écraser ni indexer les modifications de l'auteur.
- `CasaEngine/MGUI` et `CasaEngine/NvgSharp` sont des sous-modules du moteur : ne pas les déplacer hors d'une mise à jour du moteur demandée par l'auteur. Une correction du moteur qui les touche suit `CasaEngine/AGENTS.md` §1.

## 5. Build et contrôles

```powershell
dotnet build RacingGame.slnx
dotnet build scripts/RgceAssetCooker/RgceAssetCooker.csproj
```

Contrôles sans carte graphique, tous à 0 écart. L'exécutable du cuiseur est dans `scripts/RgceAssetCooker/bin/Debug/net9.0-windows/` :

```powershell
RgceAssetCooker.exe --verify
RgceAssetCooker.exe --worlds --verify
RgceAssetCooker.exe --check
RgceAssetCooker.exe --verify-legacy-import-profile
python scripts/generate_rgce_content_assets.py --check
python scripts/check_gameplay_type_names.py
python scripts/check_ui_element_names.py
```

- Après un changement de `RaceWorldTemplates`, recuire les mondes (`RgceAssetCooker.exe --worlds`), puis vérifier.
- Le jeu n'a pas de projet de tests. Si le moteur change : builder `CasaEngine/CasaEngine.Tests/CasaEngine.Tests.csproj`, puis lancer ses tests par groupes sous le chien de garde, selon `CasaEngine/AGENTS.md` §6. Jamais la suite complète en un seul processus.
- Dans une copie de travail neuve, vérifier que `Content/Shaders/*.xnb` existe dans le dossier de build : sans ces fichiers, le jeu s'arrête au démarrage.

## 6. Lancer le jeu et le banc

- Un seul lancement à la fois sur la machine, toutes sessions confondues (jeu, éditeur, démos, tests du moteur), sous le verrou `D:/development/rgce-run.lock` : création exclusive, jamais volé, relâché seulement par son propriétaire. Jamais pendant un build.
- `RacingGameCasaEngine.exe --smoke-frontend` contrôle le démarrage et les menus. Les modes `--capture-*` et `--export-track-runtime-scene` produisent les sorties du banc ; un seul mode par lancement.
- Un mode d'automatisation ne doit jamais modifier les réglages du joueur (`%LOCALAPPDATA%/CasaEngine/RacingGameCasaEngine/`).
- Tout changement visuel se mesure contre la référence du banc, nommée dans la section la plus récente de `ai-agent/HANDOVER.md` qui en parle. Un écart est expliqué et montré ; seul l'auteur adopte une nouvelle référence.

## 7. Langue et documents

- Français : ce fichier, les plans, les artefacts OpenSpec (titres de structure et SHALL/MUST en anglais), les réponses à l'auteur. Anglais : code, commentaires, commits, `docs/` et ADR.
- `openspec/specs/` : comportement actuel. `docs/decisions/` : ADR, jamais réécrites, index dans `docs/decisions/README.md`. `ai-agent/HANDOVER.md` : passation. `ai-agent/README.md` : index des plans antérieurs à OpenSpec.
- Toute décision d'architecture, de format, d'API publique ou de backend donne une ADR.

## 8. Rapport de fin de tâche

`Changed files`, `Validation` (commandes et résultats), `Assumptions`, `Risks`, `Next useful step`.
