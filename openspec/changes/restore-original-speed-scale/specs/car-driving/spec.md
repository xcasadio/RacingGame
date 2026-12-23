# car-driving Specification

## ADDED Requirements

### Requirement: Échelle de vitesse de l'original

Dans les deux modes de conduite, 275 mph affichés SHALL correspondre à 83,07 unités du monde par seconde, en marche avant et en marche arrière. Les vitesses maximales nominales des trois voitures SHALL être 288,75, 275 et 242 mph.

Source : `RacingGameOriginal/Core/GameLogic/CarPhysics.cs`, `RacingGameOriginal/Core/GameScreens/CarSelection.cs`, `RacingGame.Gameplay/Cars/CarPerformanceProfile.cs` (ADR-0053)

#### Scenario: Compteur et déplacement

- **WHEN** une voiture roule à vitesse stable sur une ligne droite, dans l'un ou l'autre mode
- **THEN** la distance parcourue dans le monde par seconde, convertie avec cette échelle, égale la vitesse affichée à 1 % près

### Requirement: Accélération et freinage arcade

En arcade, l'accélération, la roue libre et le freinage SHALL suivre la formule de l'original, avec la masse et l'accélération d'origine de chaque voiture, à 2 % près sur la vitesse et 3 % près sur les distances et les temps à partir de 2 s. Le rapport de boîte MUST NOT modifier la force.

Source : `RacingGameOriginal/Core/GameLogic/CarPhysics.cs`, `RacingGame.Gameplay/Components/ArcadeVehicleDynamicsSolver.cs` (ADR-0053)

#### Scenario: Départ arrêté de la voiture 2

- **WHEN** la voiture 2 accélère à fond sur une ligne droite plate
- **THEN** elle affiche environ 108 mph après 3 s et 45 unités, 242 mph après 10 s et 444 unités, et atteint 275 mph vers 14,6 s

#### Scenario: Voiture 1 à fond

- **WHEN** la voiture 1 accélère à fond pendant 60 s
- **THEN** sa vitesse se stabilise vers 281 mph, sans atteindre ses 288,75 mph nominaux

#### Scenario: Freinage

- **WHEN** le joueur tient Bas depuis 275 mph avec la voiture 2
- **THEN** la vitesse tombe de moitié en environ 1,10 s et 67 unités

### Requirement: Accélération et freinage en simulation

En simulation, la voiture SHALL garder son modèle à pneus et à boîte de vitesses, et SHALL atteindre les mêmes vitesses et distances que l'original à 10 % près à partir de 3 s d'accélération, et à 10 % près pour le freinage depuis la vitesse maximale.

Source : `RacingGame.Gameplay/Components/SimulationVehicleDynamicsSolver.cs` (ADR-0053)

#### Scenario: Départ arrêté de la voiture 3

- **WHEN** la voiture 3 accélère à fond sur une ligne droite plate
- **THEN** elle a parcouru environ 140 unités après 5 s et affiche environ 178 mph, à 10 % près

### Requirement: Marche arrière

Dans les deux modes, la marche arrière SHALL plafonner à 131, 149 et 159 mph pour les voitures 1, 2 et 3, à 3 % près. Sa montée SHALL suivre celle de l'original, à la tolérance de l'accélération en arcade et à 15 % près en simulation à partir de 2 s. Le frein SHALL agir seulement contre le mouvement.

Source : `RacingGameOriginal/Core/GameLogic/CarPhysics.cs`, les deux solveurs de `RacingGame.Gameplay/Components/`

#### Scenario: Recul depuis l'arrêt

- **WHEN** le joueur tient Bas pendant 5 s avec la voiture 2 arrêtée
- **THEN** elle a reculé d'environ 104 unités et affiche environ 121 mph

#### Scenario: Passage de l'avant à l'arrière

- **WHEN** le joueur tient Bas alors que la voiture avance
- **THEN** la voiture freine, s'arrête, puis recule sans autre commande

### Requirement: Direction arcade

En arcade, le taux de rotation à fond SHALL être de 1,625 rad/s au-dessus de 20 mph avec la sensibilité par défaut, pour les trois voitures, et SHALL être atteint progressivement.

Source : `RacingGameOriginal/Core/GameLogic/CarPhysics.cs`, `RacingGame.Gameplay/Components/ArcadeVehicleDynamicsSolver.cs`, `RacingGame.Gameplay/GameFramework/RacingPlayerController.cs` (ADR-0053)

#### Scenario: Rayon selon la vitesse

- **WHEN** la voiture tourne à fond à 100 mph, puis à 275 mph
- **THEN** son rayon est d'environ 19 unités, puis 51

#### Scenario: Sensibilité modifiée

- **WHEN** le joueur change la sensibilité dans les options
- **THEN** le taux de rotation change dans la même proportion qu'avant

### Requirement: Direction arcade à l'arrêt et en recul

En arcade, la voiture MUST NOT pivoter à l'arrêt. En marche arrière, elle SHALL tourner dans le sens d'une vraie voiture. Ce sont deux écarts voulus avec l'original.

Source : `RacingGame.Gameplay/Components/ArcadeVehicleDynamicsSolver.cs` (ADR-0053)

#### Scenario: Braquage à l'arrêt

- **WHEN** le joueur braque sans accélérer, voiture arrêtée
- **THEN** la voiture ne change pas de cap

#### Scenario: Braquage en reculant

- **WHEN** la voiture recule et que le joueur braque à droite
- **THEN** son cap tourne dans le sens opposé à celui de la marche avant pour la même commande

### Requirement: Tenue de route en simulation

En simulation, la voiture SHALL suivre, à une vitesse affichée donnée, le même rayon qu'avant le changement d'échelle, à 15 % près, et un pilote qui freine avant les virages SHALL pouvoir finir les trois pistes.

Source : `RacingGame.Gameplay/Components/SimulationVehicleDynamicsSolver.cs` (ADR-0053)

#### Scenario: Course complète

- **WHEN** le pilote automatique du banc court sur chaque piste, boucles comprises
- **THEN** il finit tous les tours sans quitter la surface de la piste

### Requirement: Contact avec les glissières

Dans les deux modes, la voiture MUST NOT traverser une glissière, à aucune vitesse. Un contact à moins de 45° SHALL la ralentir et la faire glisser le long de la glissière ; un contact à 45° ou plus SHALL l'arrêter.

Source : `RacingGameOriginal/Core/GameLogic/CarPhysics.cs`, `RacingGame.Gameplay/Components/`

#### Scenario: Choc de face à la vitesse maximale

- **WHEN** la voiture atteint une glissière à 90° à sa vitesse maximale
- **THEN** elle s'arrête du côté de la route et peut repartir en marche arrière

#### Scenario: Contact rasant

- **WHEN** la voiture touche la glissière à 20°
- **THEN** elle continue le long de la glissière avec une vitesse réduite

### Requirement: Piste continue à la ligne de départ

La surface de la piste SHALL être continue entre son dernier et son premier point, dans les deux sens et dans les deux modes.

Source : `RacingGame.Gameplay/Track/RaceTrackPhysicsProfile.cs`, `RacingGame.Gameplay/Track/RaceTrackLayout.cs`

#### Scenario: Début du deuxième tour

- **WHEN** la voiture passe la fin de la piste à n'importe quelle vitesse
- **THEN** elle continue sur le début de la piste sans arrêt ni saut, et le tour suivant se compte

### Requirement: Conduite indépendante de la cadence

La dynamique de la voiture SHALL être calculée par pas de 1/60 s au plus. À 30, 60 et 144 images par seconde, les vitesses et les distances d'un même essai SHALL être égales à 2 % près.

Source : `RacingGame.Gameplay/Components/VehicleDynamicsComponent.cs`

#### Scenario: Image longue

- **WHEN** une image dure 0,5 s alors que la voiture roule à fond vers une glissière
- **THEN** la voiture s'arrête à la glissière et ne saute pas de virage

### Requirement: Rotation visible des roues

Les roues SHALL tourner à l'écran à la vitesse en unités par seconde divisée par 1,75, en radians par seconde, comme dans l'original. Cette rotation MUST NOT changer le régime du moteur.

Source : `RacingGameOriginal/Core/GameLogic/CarPhysics.cs`, `RacingGame.Gameplay/Components/VehicleWheelVisualComponent.cs`

#### Scenario: Vitesse maximale

- **WHEN** la voiture 2 roule à 275 mph
- **THEN** ses roues tournent d'environ 0,8 rad par image à 60 images par seconde, toujours dans le sens de la marche

### Requirement: Mesure répétable de la conduite

Un banc sans fenêtre SHALL mesurer le déplacement en unités du monde pour l'accélération, la vitesse maximale, le freinage, la marche arrière, la roue libre, les virages, les chocs et des courses complètes, pour les trois voitures et les deux modes. Deux passes SHALL donner la même sortie à l'octet près. Il SHALL sortir avec un code d'erreur quand une cible est manquée, et MUST NOT lire ni écrire les réglages du joueur.

Source : `scripts/RgceDrivingBench/`

#### Scenario: Compteur juste, monde faux

- **WHEN** le compteur affiche la bonne vitesse mais que la voiture parcourt 15 % de moins dans le monde
- **THEN** le banc sort en erreur et nomme la voiture, le mode et l'essai
