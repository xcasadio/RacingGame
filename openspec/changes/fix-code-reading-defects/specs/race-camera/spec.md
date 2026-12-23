# Spec Delta

## MODIFIED Requirements

### Requirement: Distance de poursuite selon la vitesse

La poursuite SHALL calculer une distance d = (4,25 + 9,75 × vitesse / vitesse maximale) × distance de vue, et SHALL chercher à placer l'œil à d / 1,125 derrière la voiture et à 0,8 m au-dessus de L. La vitesse et la vitesse maximale sont celles de l'état de la voiture, en mph. En marche arrière, la vitesse SHALL compter pour 0 : c'est un écart voulu avec l'original.

Source : `RacingGame.Gameplay/Components/ChaseCameraRigComponent.cs`, `RacingGame.Gameplay/Components/RaceCarStateComponent.cs`, `RacingGame.Gameplay/Cars/CarPerformanceProfile.cs` (ADR-0047, Proposed ; ADR-0052)

#### Scenario: Voiture à l'arrêt

- **WHEN** la course est lancée, la voiture est à l'arrêt et la distance de vue vaut 1
- **THEN** l'œil tend vers un point situé à environ 3,78 m derrière la voiture et 0,8 m au-dessus de L

#### Scenario: Voiture à sa vitesse maximale

- **WHEN** la voiture tient sa vitesse maximale avec une distance de vue de 1
- **THEN** l'œil tend vers un point situé à environ 12,44 m derrière la voiture

#### Scenario: Marche arrière

- **WHEN** la voiture recule, à n'importe quelle vitesse, avec une distance de vue de 1
- **THEN** l'œil tend vers le même point qu'à l'arrêt, à environ 3,78 m derrière la voiture

### Requirement: Déplacement de la caméra libre

La caméra libre SHALL partir de la position courante de la caméra et de la direction où elle regarde. La souris SHALL l'orienter, avec un tangage limité à ±1,45 radian ; les flèches SHALL la déplacer vers l'avant, l'arrière et les côtés, PageUp et PageDown vers le haut et le bas du monde, à 18 unités par seconde au plus. Elle n'agit que si la fenêtre du jeu est active.

Source : `RacingGame.Gameplay/Components/DebugFreeCameraComponent.cs`

#### Scenario: Direction à l'activation

- **WHEN** le joueur active la caméra libre sans bouger la souris, la vue ayant un tangage de moins de 1,45 radian
- **THEN** la caméra regarde dans la même direction qu'avant l'activation, quel que soit le cap

#### Scenario: Monter

- **WHEN** la caméra libre est active et le joueur tient PageUp
- **THEN** la caméra monte le long de l'axe vertical du monde

#### Scenario: Fenêtre inactive

- **WHEN** la caméra libre est active et la fenêtre du jeu perd le focus
- **THEN** la caméra libre ne bouge plus et ne recentre plus la souris
