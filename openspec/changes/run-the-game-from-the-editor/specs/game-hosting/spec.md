# Spec Delta

## ADDED Requirements

### Requirement: Le jeu se lance par le lanceur standard

`CasaEngine.Launcher`, avec le fichier de projet `RacingGameCasaEngine.json`, SHALL donner le jeu complet : écran titre, menus, courses, options, sons, ciel et vibration. Il MUST NOT exiger de code propre au jeu hors du plugin `RacingGame.Gameplay`.

Source : `CasaEngine/CasaEngine.Launcher/Program.cs`, `RacingGameCasaEngine/Content/RacingGameCasaEngine.json`, `RacingGame.Gameplay/Plugin.cs` (ADR-0057 et ADR-0058, à écrire)

#### Scenario: Lancement

- **WHEN** le projet est ouvert par le lanceur
- **THEN** l'écran titre s'affiche, à la taille et au mode d'affichage enregistrés par le joueur

#### Scenario: Course complète

- **WHEN** le joueur choisit une voiture et une piste, termine la course et revient au menu
- **THEN** le déroulement est celui de l'ancien exécutable

### Requirement: Play joue le monde de course ouvert

Play du monde ouvert SHALL démarrer la course du monde affiché dans l'éditeur, avec sa piste, son nombre de tours et ses temps, sans passer par les menus.

Source : `RacingGame.Gameplay/Plugin.cs`, `RacingGame.Gameplay/Race/RuntimeRaceSession.cs` (ADR-0058, à écrire)

#### Scenario: Monde Expert ouvert

- **WHEN** l'auteur ouvre `World.Race.TrackExpert` et lance Play du monde ouvert
- **THEN** le compte à rebours part, `RaceHud` s'affiche et la course compte 4 tours

#### Scenario: Retour au menu

- **WHEN** l'auteur choisit de revenir au menu principal pendant cette course
- **THEN** le front-end se charge et le menu principal s'affiche

#### Scenario: Monde sans course

- **WHEN** l'auteur lance Play du monde ouvert sur `Worlds/Editor.world`
- **THEN** ni écran, ni voiture n'est créé, et aucune erreur n'est levée

### Requirement: Play joue le jeu complet

Play du jeu complet SHALL partir de l'écran titre, quel que soit le monde ouvert, et permettre d'enchaîner menus et courses.

Source : `RacingGame.Gameplay/Plugin.cs`, `RacingGameCasaEngine/Content/RacingGameCasaEngine.json` (ADR-0058, à écrire)

#### Scenario: Deux courses de suite

- **WHEN** l'auteur joue une course, revient au menu et en lance une autre
- **THEN** chaque course a sa caméra, son ciel, son HUD et une seule voiture

#### Scenario: Sortie du jeu

- **WHEN** l'auteur choisit Exit dans le menu principal
- **THEN** la session de Play s'arrête et l'éditeur reste ouvert

### Requirement: Play ne laisse pas de trace

Play MUST NOT écrire les fichiers de réglages du joueur, ni modifier les réglages du projet ou le monde ouvert. À l'arrêt, le jeu SHALL rendre à l'éditeur ses volumes, son curseur, ses vues et ses raccourcis.

Source : `RacingGame.Gameplay/Plugin.cs` (ADR-0058, à écrire)

#### Scenario: Options changées dans Play

- **WHEN** l'auteur change le volume et la résolution dans Options, puis arrête Play
- **THEN** les deux fichiers du joueur et le fichier du projet sont inchangés, l'éditeur garde sa taille et son volume d'avant

#### Scenario: Plusieurs sessions

- **WHEN** l'auteur lance et arrête Play plusieurs fois
- **THEN** chaque session part d'un état neuf, sans écran ni ciel de la précédente

### Requirement: L'exécutable du jeu est l'hôte du banc

`RacingGameCasaEngine.exe` SHALL servir seulement aux modes d'automatisation. Il SHALL utiliser le même plugin et le même fichier de projet que le lanceur.

Source : `RacingGameCasaEngine/Program.cs`, `RacingGameCasaEngine/Bootstrap/RacingGameCasaEngineGame.cs` (ADR-0058, à écrire)

#### Scenario: Lancement sans mode

- **WHEN** l'exécutable est lancé sans mode d'automatisation
- **THEN** il sort en erreur, sans ouvrir de fenêtre, avec un message qui donne la commande du lanceur

#### Scenario: Banc complet

- **WHEN** le banc complet est lancé
- **THEN** ses sorties sont identiques à la référence en vigueur
