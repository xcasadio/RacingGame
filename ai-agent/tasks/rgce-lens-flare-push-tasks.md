# Plan agent IA — Fusion et push du lens flare (moteur d'abord)

Demande de l'auteur du 2026-12-02, après la clôture de `ai-agent/tasks/archive/rgce-lens-flare-tasks.md` : « fusionne et pousse, moteur d'abord ». Ce fichier doit être mis à jour pendant le travail : l'icône au début de chaque tâche indique son statut courant.

## Objectif

`origin/main` du moteur contient `chantier/lens-flare` (cycle de vie des composants, lens flare, occlusion) et `origin/remaster` du jeu contient `chantier/rgce-lens-flare`, le jeu pointant sur ce moteur ; les images du banc restent celles de `c3`.

Hors périmètre : tout changement de comportement ; la réduction en résumé du plan moteur `lens-flare-tasks.md` (il n'est fini qu'une fois poussé : suite) ; le submodule `MGUI` (ses documents citent encore `ai-agent/`, ADR-0173 d'`origin/main`).

## État vérifié (2026-12-02, après `git fetch`)

- **Moteur** (clone du checkout principal `D:/development/repo/RacingGame/CasaEngine`, `.git/modules/CasaEngine`, sur `chantier/render-fidelity-on-f1676b747`, `main` non extrait) : `main` local = `160c8566c` = base commune ; `origin/main` = `8aba75973`, 48 commits absents de `chantier/lens-flare` ; `chantier/lens-flare` = `adb077ad9`, 45 commits absents d'`origin/main`. **Pas d'avance rapide.** Clone de travail : `W/CasaEngine` (`.git/worktrees/rgce-render-fidelity-bffbce/modules/CasaEngine`), `chantier/lens-flare` extrait.
- **Ce qu'apporte `origin/main`** : restructuration de la documentation (ADR-0173 `documentation-layout` d'`origin/main` : tout sous `docs/`, `ai-agent/` supprimé, un `README.md` par dossier, plans finis réduits en résumé dans `docs/tasks/archive/`, en-tête `Status` / `Verified against` des docs de `docs/engine`, contrôle `bash Tools/check-docs.sh --strict`) ; ADR rétro-saisies **0173 à 0247** ; changements de code : uniquement des chemins `ai-agent/…` → `docs/…` dans des commentaires (`git diff 160c8566c origin/main -- '*.cs' '*.csproj' '*.sh'`) ; `MGUI` (`2f9773d05`) et `NvgSharp` (`9c0da031d`) inchangés des deux côtés.
- **Conflits** (`git merge-tree --write-tree --name-only origin/main chantier/lens-flare`) : `ai-agent/README.md` (supprimé / modifié) ; `docs/README.md`, `docs/decisions/README.md`, `docs/engine/demos-main-menu.md`, `docs/engine/video.md` (contenu) ; `ai-agent/audits/analysis-component-lifecycle.md`, `ai-agent/tasks/archive/component-lifecycle-tasks.md`, `ai-agent/tasks/lens-flare-tasks.md` (ajoutés dans un dossier renommé). `ai-agent/tasks/render-fidelity-tasks.md` se fusionne seul vers `docs/tasks/`.
- **Collision des numéros** : nos ADR 0173 à 0187 (cycle de vie 0173–0185, lens flare 0186–0187) portent les numéros des ADR 0173–0187 d'`origin/main`. À la base `160c8566c`, aucun fichier ne cite 0173–0187 : sur `chantier/lens-flare`, toute citation de ces numéros est à nous. 124 fichiers les citent (code, tests, docs, plans), sous plusieurs formes (`ADR-0182`, `ADR-0180 à ADR-0182`, `ADR 0173 à 0185`, liens `decisions/0186-…`). Un test vérifie le message d'un attribut `[Obsolete]` qui cite `ADR-0182` (`EntityComponentLifecycleApiTests.cs:196`).
- **Jeu** : `remaster` local = `origin/remaster` = `8bb5831` (pointeur `160c8566c`), ancêtre de `chantier/rgce-lens-flare` `7f8f8fd` (14 commits) : avance rapide possible ; `remaster` n'est extrait dans aucun worktree. Sept fichiers du jeu citent des ADR 0173–0187 du moteur (`RaceWorldTemplates.cs`, `CookPlan.cs`, README du cuiseur, ADR-0048, ADR-0049, `HANDOVER.md`, doc de banc) ; le jeu cite aussi `CasaEngine/ai-agent/tasks/lens-flare-tasks.md`.
- **Push** : `artifacts/push-main-remaster.ps1` (checkout principal) exige que `remaster` pointe sur `main` du moteur, pousse `main` puis `remaster`, en avance rapide seulement ; mémoire du projet : `-DryRun`, puis réel, puis `git ls-remote`.

## Décisions verrouillées

| Réf | Décision |
|---|---|
| D1 | **Fusionner puis pousser, moteur d'abord** (demande de l'auteur du 2026-12-02). Push par `artifacts/push-main-remaster.ps1` seulement, sans force. |
| D2 | **Plan approuvé, mode AUTO jusqu'au push** (réponse de l'auteur du 2026-12-02 : « Continue en autonomie je pars me coucher ») ; P1 à P3 approuvés avec le plan. |

## Points à valider par l'auteur

| Réf | Proposition |
|---|---|
| P1 | **Nos ADR renumérotées après celles d'`origin/main`**, décalage fixe +75 : 0173 → 0248 … 0187 → 0262 (comme R4 de la réunion du rendu). Fait sur `chantier/lens-flare` **avant** la fusion, où toute citation de 0173–0187 est à nous ; aucune ADR d'`origin/main` n'est touchée. Le texte de nos ADR ne change que par leur numéro (renvoi de chemin et de numéro permis par ADR-0173 d'`origin/main`). |
| P2 | **Mise en conformité de la disposition d'`origin/main`** dans le commit de fusion : nos fichiers `ai-agent/` déplacés aux emplacements proposés par git (`docs/audits/`, `docs/tasks/`, `docs/tasks/archive/`), lignes d'index reportées dans les `README.md` des dossiers, en-têtes `Status` / `Verified against` ajoutés à `entity-component-lifecycle.md` et `lens-flare-component.md`, chemins `ai-agent/…` de nos fichiers changés en `docs/…` ; puis le plan fini `component-lifecycle-tasks.md` réduit en résumé (règle d'ADR-0173 d'`origin/main`), commit à part. |
| P3 | **Parité exigée avant le push** : banc complet, poursuites et vues de coupure du jeu sur le moteur fusionné, identiques à l'octet à `c3`, `lf-g8-chase-a`, `lf-g8-chase-legacy` et `lf-g8-cut-a`. Une différence : arrêt avant tout push, question à l'auteur. |

## Règles d'exécution pour l'agent

- Moteur : travail dans `W/CasaEngine` sur `chantier/lens-flare` ; jamais de commit sur `main` ; aucune commande git dans `MGUI` ni `NvgSharp`. Jeu : `chantier/rgce-lens-flare` dans W ; jamais de commit sur `remaster` ni `master`. `main` et `remaster` ne bougent qu'en P5, par avance rapide (`git branch -f` après contrôle `merge-base --is-ancestor`).
- Un commit par tâche, plan mis à jour dans le même commit ; messages anglais `type(area): summary` terminés par `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>` ; commandes de commit commençant par `cd D:/...` ; `git add` fichier par fichier ; jamais `.serena/`, `.codegraph/`, `log.txt` ; pas de `--no-verify`.
- Verrou `D:/development/rgce-run.lock` pour `dotnet test` du moteur et tout lancement du jeu ; réglages de l'utilisateur contrôlés avant et après (`84abb0c0…`, `18eafcb4…`).
- **Retour arrière** avant P5 : rien n'est poussé. Têtes de départ relevées dans la note de P0 (moteur `adb077ad9`, jeu `7f8f8fd`). **Aucun `git revert` pour P1, P2 ni P3** (un revert de la fusion garderait `origin/main` comme ancêtre en retirant son contenu, et le push l'effacerait sur le remote sans qu'aucun contrôle d'ancêtre échoue) : une tâche moteur réfutée met le chantier en ⚠️, et la reprise se fait sur une branche neuve créée depuis la tête de départ relevée (`git switch -c chantier/lens-flare-merge-2 <sha>`), sur décision de l'auteur. Côté jeu (P4), un `git revert` simple est permis. **Après tout retour arrière, P5 est interdit jusqu'à la décision de l'auteur.** `git reset` n'est jamais utilisé. Après P5 : aucun retour arrière automatique (push), arrêt et question.
- **Contrôle d'`origin/main`** : avant P1 et avant P2, `git fetch origin` puis `origin/main` = `8aba75973` exigé ; sinon ⚠️ et question (ses nouveaux commits peuvent ajouter des ADR 0248+ et rendre le décalage +75 faux).
- Ne rien inventer ; ⚠️, question dans « Points ouverts », arrêt.

## Légende des statuts

⏳ Todo · 🚧 In progress · 🧪 Needs testing · ✅ Done · ⚠️ Blocked.

---

### ✅ P0 — Plan

- Fichiers : ce plan (`ai-agent/tasks/rgce-lens-flare-push-tasks.md`), `ai-agent/README.md` (ligne d'index).
- Commit (jeu) : `docs(ai-agent): plan the merge and push of the lens flare`
- **Note (2026-12-02)** : plan relu par `plan-verifier` : REVISE (le revert d'une fusion aurait effacé `origin/main` au push ; un `origin/main` avancé aurait pu prendre les numéros 0248+), repris ; relecture neuve : READY. Têtes de départ : moteur `chantier/lens-flare` = `adb077ad9`, jeu `chantier/rgce-lens-flare` = `7f8f8fd`.

### ✅ P1 — Renumérotation des ADR du moteur (avant la fusion)

- Objectif (P1) : sur `chantier/lens-flare`, nos ADR 0173–0187 deviennent 0248–0262.
- Prérequis : `git fetch origin` ; `origin/main` = `8aba75973` et le plus haut numéro de `git ls-tree --name-only origin/main docs/decisions/` est 0247 ; sinon ⚠️.
- Étapes : `git mv` des 15 fichiers (`NNNN-slug` → `NNNN+75-slug`), titres `# ADR-NNNN:` ; lignes de `docs/decisions/README.md` ; dans tout l'arbre, chaque citation de 0173–0187 (formes `ADR-0182`, plages `ADR-0180 à ADR-0182`, `ADR 0173 à 0185`, liens `decisions/0186-…`), y compris le message `[Obsolete]` et son test ; script de remplacement gardé dans `artifacts/lens-flare/push/` ; puis `git grep -nE "\b01(7[3-9]|8[0-7])\b"` relu à la main : chaque reste est un nombre qui n'est pas un numéro d'ADR (relevé dans la note).
- Validation : `dotnet build` de la solution du moteur 0 erreur ; `dotnet test` complet sous le verrou (`artifacts/lens-flare/scripts/engine_test.sh`), 0 échec (un échec connu instable, `VideoSpriteComponentGpuTests` ou `OpenAlCallbackDeviceLossTests`, est relancé une fois) ; `git grep -nE "ADR-?0?1(7[3-9]|8[0-7])\b"` vide.
- Commit (moteur) : `docs(decisions): renumber the life cycle and lens flare ADRs after those of origin/main`
- **Note (2026-12-02)** : `origin/main` = `8aba75973`, plus haut numéro 0247. Commit moteur `10af4dddd` : 15 fichiers renommés, 580 citations dans 124 fichiers (`artifacts/lens-flare/push/renumber.py`, journal `renumber-run.txt`), dont le message `[Obsolete]` et son test ; restes relus à la main : une liste « ADR-0255, 0181 et 0182 » corrigée en 0256 et 0257 ; mentions historiques gardées (« renumérotées 0173 à 0185 le 2026-11-30 », premier numéro libre 0186 de la base du plan, notes « numbered ADR-0173 until 2026-12-02 » ajoutées à l'index et paragraphe « Renumbering of 2026-12-02 »). Builds des deux solutions 0 erreur ; `dotnet test` 9843 réussis, 0 échec.

### ✅ P2 — Fusion d'`origin/main` dans le moteur

- Objectif (P2) : `chantier/lens-flare` contient `origin/main` `8aba75973`, disposition de la documentation conforme.
- Étapes : `git fetch origin` ; `origin/main` = `8aba75973` exigé, sinon ⚠️ et question (quel que soit le contenu des nouveaux commits) ; `git merge --no-ff origin/main` dans `W/CasaEngine` ; conflits résolus : `ai-agent/README.md` supprimé, ses lignes à nous reportées dans `docs/tasks/README.md`, `docs/tasks/archive/README.md`, `docs/audits/README.md` ; nos trois fichiers placés comme git le propose ; `docs/README.md`, `docs/decisions/README.md`, `demos-main-menu.md`, `video.md` : les deux côtés gardés ; en-têtes des deux docs nouvelles ; chemins `ai-agent/` de nos fichiers → `docs/`. Tout conflit dans du code : `git merge --abort`, ⚠️.
- Validation : `git rev-parse HEAD^2` = `origin/main` ; **contrôle de contenu** (script gardé dans `artifacts/lens-flare/push/`) : `git diff --diff-filter=D --name-only origin/main HEAD` vide (aucun fichier d'`origin/main` supprimé) et chaque fichier que `git diff --name-only origin/main HEAD` montre modifié est dans la liste attendue : fichiers de nos chantiers (`git diff --name-only 160c8566c adb077ad9`, aux renommages `ai-agent/` → `docs/` près, et ceux de P1) plus les index `README.md` de `docs/` ; aucun fichier de `docs/decisions/` d'`origin/main` modifié hormis `README.md` ; **aucun préfixe à quatre chiffres en double** dans `docs/decisions/` ; `bash Tools/check-docs.sh --strict` : aucune violation de plus qu'`origin/main` seul (compte relevé avant) ; build 0 erreur ; `dotnet test` complet sous le verrou, 0 échec.
- Commit (moteur) : `merge: integrate origin/main into the lens flare branch`
- **Note (2026-12-02)** : `origin/main` toujours `8aba75973` ; fusion `21c5bc4c1` (`HEAD^2` = `8aba75973`). Conflits : `ai-agent/README.md` supprimé (lignes reportées dans `docs/tasks/README.md`, `docs/tasks/archive/README.md`, `docs/audits/README.md`) ; nos trois fichiers placés par git dans `docs/` ; `docs/README.md` d'`origin/main` ; index des ADR : lignes d'`origin/main` puis les nôtres ; `demos-main-menu.md` : noms d'`origin/main` plus « Lens flare demo » ; `video.md` : ligne d'`origin/main` plus `StopSound`. En-têtes `Status` / `Verified against` ajoutés aux deux docs (`66f47ef97`, `adb077ad9`) et entrées dans `docs/engine/README.md`. `check-docs.sh --strict` : 0 violation (comme `origin/main` seul) ; contrôle de contenu (`artifacts/lens-flare/push/content_check.py`) PASS : aucun fichier d'`origin/main` supprimé, 82 modifiés tous dans la liste attendue, 262 ADR sans préfixe en double. Builds 0 erreur ; `dotnet test` : 9842 réussis, un échec connu instable (`OpenAlCallbackDeviceLossTests`), relancé seul : réussi.

### ✅ P3 — Résumé du plan fini du cycle de vie

- Objectif : `docs/tasks/archive/component-lifecycle-tasks.md` réduit en résumé d'environ quarante lignes au format des résumés d'`origin/main` (sujet, dates, branche, commits, ADR 0248–0260, résultat, travail restant et points ouverts recopiés en entier, commande `git show <sha>:<chemin>`).
- Validation : `check-docs.sh --strict` comme en P2 ; aucun point ouvert du plan perdu (comparaison des sections « Points ouverts »).
- Commit (moteur) : `docs(tasks): reduce the component life cycle plan to a summary`
- **Note (2026-12-02)** : `52b2af8e5`, résumé de 53 lignes ; points ouverts O4 à O7 et « Hors périmètre » recopiés à l'identique (comparés) ; version complète par `git show 21c5bc4c1:docs/tasks/archive/component-lifecycle-tasks.md`. `check-docs.sh --strict` 0 ; contrôle de contenu PASS.

### ✅ P4 — Le jeu sur le moteur fusionné, parité

- Objectif (P3) : pointeur `CasaEngine` du jeu sur la tête de P3 ; références du jeu aux ADR et au plan du moteur mises à jour ; aucune image ne change.
- Fichiers : pointeur ; les sept fichiers du relevé (numéros 0173–0187 du moteur → +75, `CasaEngine/ai-agent/tasks/` → `CasaEngine/docs/tasks/`), y compris les ADR-0048 et 0049 du jeu (renvoi de numéro seulement) ; `ai-agent/HANDOVER.md` (section 21 : fusion faite, push à suivre) ; ce plan.
- Validation : `dotnet build RacingGame.slnx` 0 erreur ; cuiseur `--worlds --verify`, `--verify`, `--check`, générateur `--check` à 0 ; `artifacts/lens-flare/scripts/g_series.sh lf-p4 lf-g8` : banc `judge_full` **PASS** contre `c3` (référence par défaut ; le script passe `lf-g8`, identique), poursuites et vues de coupure identiques à l'octet à `lf-g8-*` ; réglages inchangés.
- Arrêt (P3) : une différence d'image.
- Commit (jeu) : `chore(casaengine): point CasaEngine at the merge of origin/main`
- **Note (2026-12-03)** : pointeur `CasaEngine` sur `52b2af8e5` (P3). Références du jeu aux ADR du moteur renumérotées dans les sept fichiers (ADR-0186 et 0187 → 0261 et 0262), plan du moteur cité à `CasaEngine/docs/tasks/lens-flare-tasks.md` ; `HANDOVER.md` section 21 (fusion, ADR à valider). `dotnet build RacingGame.slnx` 0 erreur ; cuiseur `--worlds --verify` 0 écart (6 fichiers, 3344 entités, 3370 composants), `--verify` 0, `--check` 0, générateur `--check` 0 ; `bin` à 95 `.xnb`. Série `g_series.sh lf-p4 lf-g8` : toutes les passes à 0, aucun avertissement ; `judge_full` contre `lf-g8` et contre `c3` (`A/lf-p4/judge_c3.txt`) : **PASS** ; poursuites `-a` = `-b` = `lf-g8-chase-a`, `-legacy` = `lf-g8-chase-legacy`, vues de coupure `-a` = `-b` = `lf-g8-cut-a` (18, 18, 2 images) ; réglages de l'utilisateur inchangés. Aucune image ne change.

### ✅ P5 — Vérification indépendante, avance des branches et push

- Étapes : 1. `verifier` frais sur l'état de P4 (renumérotation complète des deux dépôts, fusion, conformité, parité) : CONFIRMED exigé ; 2. dans le clone du checkout principal : `git fetch <clone de W> chantier/lens-flare`, contrôle `merge-base --is-ancestor origin/main <tête>`, `git branch -f main <tête>` ; jeu : contrôle `merge-base --is-ancestor origin/remaster <tête>`, `git branch -f remaster <tête de chantier/rgce-lens-flare>` ; contrôle de contenu de P2 rejoué sur la tête moteur à pousser (aucun fichier d'`origin/main` supprimé ni hors liste, aucun préfixe d'ADR en double), et `git fetch origin` : `origin/main` = `8aba75973` et `origin/remaster` = `8bb5831`, sinon arrêt ; 3. `push-main-remaster.ps1 -DryRun`, puis sans `-DryRun` ; 4. `git ls-remote origin main` / `remaster` égaux aux têtes.
- Arrêt : verifier non CONFIRMED ; un contrôle d'ancêtre échoue (un remote a avancé) ; le script échoue.
- Pas de commit après le push ; le résultat est rapporté à l'auteur.
- **Note (2026-12-03)** : `verifier` frais : **CONFIRMED** sur sept volets (historique du moteur, renumérotation contrôlée ADR par ADR et sur 254 citations du code, contenu de la fusion comparé indépendamment, `check-docs --strict` 0, builds 0 erreur, 9843 tests réussis, jeu, parité : 152 images du banc égales à `c3` et son propre rejeu `lf-p5v` égal à `c3`, réglages inchangés). Branches avancées en avance rapide (`main` du moteur `52b2af8e5`, `remaster` `8928c33`, contrôle de contenu rejoué : PASS) ; `push-main-remaster.ps1 -DryRun` puis réel : 48 et 16 commits poussés ; `git ls-remote` : `main` = `52b2af8e5`, `remaster` = `8928c33`. Avis du vérificateur (P3, P3, P4), corrigés après le push à la demande de l'auteur (« Oui, corriger ») : A1 lien de `docs/audits/README.md` du moteur ; A2 le contrôle « hors liste » de `content_check.py` ne pouvait pas échouer (liste prise de `OURS..HEAD`, qui contient la fusion) : liste prise de `BASE..OURS` et du commit de renumérotation, contrôle tenu sur la tête et en échec sur un arbre muté ; A3 note datée sur O7 du résumé du cycle de vie, note de `HANDOVER.md`. Moteur `a5503a5df`, pointé par le jeu dans ce commit, poussé ensuite.

## Points ouverts

| Réf | Point | Tâche |
|---|---|---|
| O1 | Réduction en résumé du plan moteur `lens-flare-tasks.md` et des plans du jeu une fois poussés : suite, hors de ce plan. | — |
