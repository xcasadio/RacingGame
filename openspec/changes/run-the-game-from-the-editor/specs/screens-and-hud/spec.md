# Spec Delta

## MODIFIED Requirements

### Requirement: Lecture et enregistrement des réglages

Le jeu SHALL lire au démarrage `display-settings.json` (taille, plein écran, VSync) et `front-end-options.json` (nom, options, volumes, sensibilité, mode de conduite) dans `%LOCALAPPDATA%/CasaEngine/RacingGameCasaEngine`. Lancé par le lanceur standard, il SHALL écrire ces deux fichiers uniquement quand le joueur quitte l'écran Options, quelle que soit la façon (Échap, B, Back ou B BACK) ; un chargement de monde réapplique les options sans rien écrire. Dans Play, il MUST NOT les écrire.

Source : `RacingGame.Gameplay/Persistence/FrontEndOptionsPersistence.cs`, `RacingGame.Gameplay/Screens/OptionsScreen.cs` (après déplacement), `CasaEngine/CasaEngine/Framework/Application/DisplaySettingsPersistence.cs`

#### Scenario: Sortie des options

- **WHEN** le joueur quitte l'écran Options par Échap
- **THEN** les réglages sont appliqués, les deux fichiers sont écrits et le menu principal s'ouvre

#### Scenario: Départ de course sans passer par les options

- **WHEN** le monde d'une course se charge, ou celui du front-end quand le joueur la quitte
- **THEN** les options sont réappliquées et aucun des deux fichiers n'est écrit

#### Scenario: Premier lancement

- **WHEN** les fichiers de réglages n'existent pas
- **THEN** le jeu démarre avec ses valeurs par défaut et ne crée pas ces fichiers

#### Scenario: Fichiers d'une version précédente

- **WHEN** le jeu est lancé par le lanceur avec les deux fichiers écrits par l'ancien exécutable
- **THEN** tous les réglages sont repris, sans conversion ni réécriture

#### Scenario: Sortie des options dans Play

- **WHEN** l'auteur quitte l'écran Options pendant une session de Play
- **THEN** les options s'appliquent à cette session et aucun des deux fichiers n'est écrit

### Requirement: Navigation entre les écrans

Le jeu complet SHALL s'ouvrir sur l'écran titre, qui mène au menu principal ; celui-ci mène à la sélection de voiture, aux highscores, aux options, à l'aide ou à la sortie du jeu, et la sélection de voiture mène à la sélection de piste, qui lance la course. Un retour SHALL mener au menu principal, sauf depuis la sélection de piste, qui revient à la sélection de voiture.

Source : `RacingGame.Gameplay/Flow/RaceFrontEndFlow.cs` (après déplacement)

#### Scenario: Départ de course

- **WHEN** le joueur confirme une piste
- **THEN** le monde de course de cette piste est chargé et l'écran `RaceHud` s'affiche ensuite

#### Scenario: Retour depuis une course

- **WHEN** le joueur quitte la course par la pause ou par le panneau de fin
- **THEN** le monde du front-end est chargé et le menu principal s'affiche, sans repasser par l'écran titre

#### Scenario: Monde de course ouvert directement

- **WHEN** un monde de course se charge sans avoir été demandé par la sélection de piste
- **THEN** la piste sélectionnée devient celle de ce monde et `RaceHud` s'affiche

### Requirement: Les modes d'automatisation sont isolés du joueur

Dans les huit modes d'automatisation (`--smoke-frontend`, `--capture-ui-screens`, `--capture-track-audit`, `--capture-car-profile-audit`, `--capture-car-top-speed-audit`, `--export-track-runtime-scene`, `--capture-reference-views`, `--capture-chase-views`) de `RacingGameCasaEngine.exe`, le jeu SHALL ignorer la souris, le clavier, la manette et le texte saisi, interdire le redimensionnement de la fenêtre par l'utilisateur et garder sa cadence quand la fenêtre est inactive. Il MUST NOT écrire les fichiers de réglages du joueur, et un seul mode SHALL être accepté par lancement.

Source : `RacingGameCasaEngine/Program.cs`, `RacingGameCasaEngine/Bootstrap/RaceLaunchOptions.cs`, `RacingGameCasaEngine/Bootstrap/AutomationPlayerInput.cs`, `RacingGameCasaEngine/Bootstrap/RacingGameCasaEngineGame.cs`

#### Scenario: Clic réel pendant une capture

- **WHEN** l'utilisateur clique, dans la fenêtre ou ailleurs, pendant que le panneau de fin est affiché en automatisation
- **THEN** le panneau reste ouvert

#### Scenario: Résolution changée par le contrôle du front-end

- **WHEN** `--smoke-frontend` applique une autre résolution
- **THEN** l'affichage change pour ce lancement et `display-settings.json` et `front-end-options.json` ne sont pas écrits

#### Scenario: Deux modes demandés

- **WHEN** le jeu est lancé avec deux modes d'automatisation
- **THEN** il s'arrête avec une erreur avant de créer le jeu
