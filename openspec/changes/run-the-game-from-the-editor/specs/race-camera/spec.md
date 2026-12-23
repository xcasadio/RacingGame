# Spec Delta

## MODIFIED Requirements

### Requirement: Bascule de la caméra libre

La touche F1 SHALL activer ou couper la caméra libre dans un monde de course dont la session est active, dans le lanceur standard comme dans le Play de l'éditeur. Tant qu'elle est active, la poursuite SHALL s'arrêter et le joueur SHALL perdre la conduite.

Source : `RacingGameCasaEngine/Bootstrap/RacingGameCasaEngineGame.cs`, `RacingGame.Gameplay/Race/RuntimeRaceSession.cs`, `RacingGame.Gameplay/Components/RaceFlowCoordinatorComponent.cs`

#### Scenario: Activation

- **WHEN** le joueur appuie sur F1 pendant la course
- **THEN** la poursuite ne modifie plus ni la caméra ni la distance de vue, la voiture ne reçoit plus les commandes du joueur et le curseur est masqué

#### Scenario: Activation pendant le compte à rebours

- **WHEN** le joueur appuie sur F1 pendant le compte à rebours
- **THEN** le compte à rebours continue

#### Scenario: Nouvelle course

- **WHEN** une nouvelle course est chargée
- **THEN** la caméra libre est coupée

#### Scenario: Retour à la poursuite

- **WHEN** le joueur appuie de nouveau sur F1 avant l'arrivée
- **THEN** la poursuite reprend par une pose sans lissage

#### Scenario: Arrêt de Play

- **WHEN** l'auteur arrête Play pendant que la caméra libre est active
- **THEN** le curseur de l'éditeur est de nouveau visible et la session suivante démarre sur la poursuite
