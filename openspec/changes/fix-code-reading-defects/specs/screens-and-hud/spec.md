# Spec Delta

## ADDED Requirements

### Requirement: Un fichier d'options illisible n'empêche pas le démarrage

Si `front-end-options.json` est illisible ou contient une valeur impossible à convertir, le jeu SHALL démarrer avec toutes les options par défaut et SHALL écrire l'erreur dans le journal. Il MUST NOT modifier ce fichier avant que le joueur quitte l'écran Options.

Source : `RacingGameCasaEngine/Persistence/FrontEndOptionsPersistence.cs`, `RacingGameCasaEngine/Bootstrap/RacingGameCasaEngineGame.cs`

#### Scenario: Fichier tronqué

- **WHEN** le jeu démarre avec un `front-end-options.json` vide ou tronqué
- **THEN** il s'ouvre sur l'écran titre avec les options par défaut, l'erreur est dans le journal et le fichier est inchangé

#### Scenario: Valeur impossible à convertir

- **WHEN** une seule valeur du fichier ne peut pas être convertie, comme « abc » à la place d'un volume
- **THEN** aucune valeur du fichier n'est appliquée

#### Scenario: Fichier remplacé

- **WHEN** le joueur quitte ensuite l'écran Options
- **THEN** le fichier est réécrit avec les options courantes et se relit sans erreur

### Requirement: Les aides nomment les commandes acceptées

Le texte du panneau de fin SHALL nommer toutes les commandes qui le ferment ; l'écran de pause et l'aide SHALL nommer Échap, Start et Back pour la pause ; l'aide SHALL nommer PageUp et PageDown, X et Y de la manette et la molette pour la distance de la caméra.

Source : `RacingGameCasaEngine/Screens/RaceHudScreen.cs`, `RacingGameCasaEngine/Content/UI/Screens/Pause/Pause.xaml`, `RacingGame.Gameplay/Race/RaceFrontEndCatalog.cs`

#### Scenario: Fin de course

- **WHEN** le panneau de fin de course s'affiche
- **THEN** son texte nomme Espace, Entrée, Échap, le clic, et A, B, X, Start et Back de la manette

#### Scenario: Aide et pause

- **WHEN** le joueur ouvre l'aide ou met la course en pause
- **THEN** le texte sur la pause nomme Échap, Start et Back
