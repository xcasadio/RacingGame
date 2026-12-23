# race-camera Specification

## Purpose

Décrire ce que la caméra de course de RacingGameCasaEngine fait aujourd'hui : sa projection, la poursuite de la voiture, la descente de départ, l'orbite de fin, le repère de la voiture qu'elle suit, la distance de vue réglée par le joueur, la caméra libre de débogage, et ce qui met la pose à jour. Dans ce document, L est le point situé 2 m au-dessus de la position de la voiture, le long de son haut ; « derrière la voiture » et « au-dessus de L » suivent l'avant et le haut de la voiture, pas les axes du monde.

## Requirements

### Requirement: Projection de la caméra

La caméra des trois mondes de course SHALL avoir un champ vertical de π/2, un plan proche à 0,5 et un plan lointain à 1750. Le monde du front-end SHALL avoir la même projection, sans poursuite ni caméra libre.

Source : `RacingGame.Gameplay/Race/RaceWorldTemplates.cs`, `RacingGameCasaEngine/Content/Worlds/Race/*.world`, `RacingGameCasaEngine/Content/Worlds/FrontEnd.world`, `CasaEngine/CasaEngine/Framework/Scene/Entities/Components/PerspectiveCameraComponent.cs` (ADR-0047, Proposed)

#### Scenario: Chargement d'une course

- **WHEN** un monde de course est chargé
- **THEN** sa caméra a un champ vertical de π/2 et des plans à 0,5 et 1750, et non les plans par défaut du moteur

#### Scenario: Fenêtre plus large

- **WHEN** la fenêtre devient plus large à hauteur égale
- **THEN** le champ vertical reste π/2 et l'image montre davantage sur les côtés

### Requirement: Pose par la transformation

La poursuite et la caméra libre SHALL poser la caméra de perspective du moteur en écrivant sa position et son orientation locales ; la poursuite SHALL orienter la caméra vers le point visé avec le haut qu'elle a choisi, sans imposer le haut du monde.

Source : `RacingGame.Gameplay/Components/ChaseCameraRigComponent.cs`, `RacingGame.Gameplay/Components/DebugFreeCameraComponent.cs`, `CasaEngine/CasaEngine/Framework/Scene/Entities/Components/PerspectiveCameraComponent.cs`

#### Scenario: Voiture inclinée

- **WHEN** la poursuite pose la caméra derrière une voiture inclinée par la route
- **THEN** la vue découle de la transformation de la caméra et son horizon s'incline avec la voiture

### Requirement: Repère de voiture suivi

La poursuite SHALL prendre la position, le haut et l'avant du composant racine de la voiture du joueur, et non ceux d'une ancre de caméra ou du modèle visuel. Sans voiture ou sans état de voiture, elle SHALL laisser la caméra en place.

Source : `RacingGame.Gameplay/Components/ChaseCameraRigComponent.cs` (ADR-0047, Proposed)

#### Scenario: Racine de la voiture déplacée

- **WHEN** le composant racine de la voiture change de position ou d'orientation
- **THEN** la pose suivante de la poursuite est calculée sur ce nouveau repère

#### Scenario: Pas de voiture

- **WHEN** la session de course n'a pas de voiture
- **THEN** la poursuite ne modifie pas la pose de la caméra

### Requirement: Moment de la mise à jour

La poursuite SHALL recalculer la pose à chaque mise à jour du monde de course. L'entité de la caméra SHALL passer avant le compte à rebours et la voiture : la pose utilise l'état de la mise à jour précédente.

Source : `RacingGame.Gameplay/Race/RaceWorldTemplates.cs`, `RacingGameCasaEngine/Bootstrap/RuntimeRaceWorldBinder.cs`, `CasaEngine/CasaEngine/Framework/Scene/World/World.cs`

#### Scenario: Voiture en mouvement

- **WHEN** le monde de course se met à jour pendant que la voiture roule
- **THEN** la caméra est posée sur la position de la voiture avant son déplacement de cette mise à jour

### Requirement: Visée de la poursuite

Pendant le compte à rebours et la course, la caméra SHALL viser L et SHALL garder le haut de la voiture, sans lissage de l'un ni de l'autre.

Source : `RacingGame.Gameplay/Components/ChaseCameraRigComponent.cs` (ADR-0047, Proposed)

#### Scenario: Changement d'inclinaison

- **WHEN** le haut de la voiture change d'une mise à jour à l'autre
- **THEN** la caméra prend aussitôt ce haut et vise le point L correspondant

### Requirement: Distance de poursuite selon la vitesse

La poursuite SHALL calculer une distance d = (4,25 + 9,75 × vitesse / vitesse maximale) × distance de vue, et SHALL chercher à placer l'œil à d / 1,125 derrière la voiture et à 0,8 m au-dessus de L. En marche arrière, la vitesse SHALL compter pour 0.

Source : `RacingGame.Gameplay/Components/ChaseCameraRigComponent.cs`, `RacingGame.Gameplay/Components/RaceCarStateComponent.cs`, `RacingGame.Gameplay/Cars/CarPerformanceProfile.cs` (ADR-0047, Proposed ; ADR-0052)

#### Scenario: Voiture à l'arrêt

- **WHEN** la course est lancée, la voiture est à l'arrêt et la distance de vue vaut 1
- **THEN** l'œil tend vers un point situé à environ 3,78 m derrière la voiture et 0,8 m au-dessus de L

#### Scenario: Voiture à sa vitesse maximale

- **WHEN** la voiture tient sa vitesse maximale avec une distance de vue de 1, les deux vitesses étant celles de l'état de la voiture, en mph
- **THEN** l'œil tend vers un point situé à environ 12,44 m derrière la voiture

#### Scenario: Marche arrière

- **WHEN** la voiture recule, à n'importe quelle vitesse, avec une distance de vue de 1
- **THEN** l'œil tend vers le même point qu'à l'arrêt, à environ 3,78 m derrière la voiture ; c'est un écart voulu avec l'original

### Requirement: Lissage indépendant de la cadence

La poursuite SHALL lisser le vecteur qui va de L à l'œil, en rattrapant un dixième de l'écart par soixantième de seconde ; ce rythme par seconde SHALL être le même à toute cadence d'images. La position de L n'est pas lissée.

Source : `RacingGame.Gameplay/Components/ChaseCameraRigComponent.cs` (ADR-0047, Proposed)

#### Scenario: Deux cadences

- **WHEN** la cible du vecteur reste fixe pendant une même durée, à 30 puis à 60 images par seconde
- **THEN** l'écart restant est le même dans les deux cas

#### Scenario: Première pose

- **WHEN** la poursuite pose la caméra pour la première fois dans un monde de course
- **THEN** l'œil est placé sur sa cible sans lissage

### Requirement: Descente de départ

Pendant le compte à rebours de 3 s, tant qu'il reste plus de 0,9 s, la cible de l'œil SHALL être à d derrière la voiture et 0,6 m au-dessus de L, plus un écart qui vaut 100 m en arrière et 80 m en hauteur à 3 s et qui décroît linéairement jusqu'à zéro à 1,8 s.

Source : `RacingGame.Gameplay/Components/ChaseCameraRigComponent.cs`, `RacingGame.Gameplay/GameFramework/RaceGameMode.cs` (ADR-0047, Proposed)

#### Scenario: Début du compte à rebours

- **WHEN** il reste 3 s, la voiture est à l'arrêt et la distance de vue vaut 1
- **THEN** l'œil est à 104,25 m derrière la voiture et 80,6 m au-dessus de L

#### Scenario: Fin de la descente

- **WHEN** il reste entre 1,8 s et 0,9 s
- **THEN** la cible de l'œil est à d derrière la voiture et 0,6 m au-dessus de L

### Requirement: Passage de la descente à la poursuite

La descente SHALL être posée sans lissage tant que le compte à rebours, diminué de la durée de la mise à jour, reste à 1,8 s ou plus. Ensuite le lissage SHALL s'appliquer, et la cible SHALL devenir celle de la poursuite normale dès qu'il reste 0,9 s ou moins, avant le départ de la course.

Source : `RacingGame.Gameplay/Components/ChaseCameraRigComponent.cs` (ADR-0047, Proposed)

#### Scenario: Première partie de la descente

- **WHEN** il reste 2,5 s de compte à rebours
- **THEN** l'œil est exactement sur sa cible de descente

#### Scenario: Seuil de 0,9 s

- **WHEN** le compte à rebours passe sous 0,9 s
- **THEN** l'œil rejoint la cible de la poursuite normale avec lissage, sans saut

### Requirement: Orbite de fin de course

Quand la course est finie, la caméra SHALL viser la position de la voiture avec le haut de la voiture, et l'œil SHALL tourner dans un plan horizontal du monde sur un cercle de 30 m de rayon. Le centre de ce cercle est décalé de la position de la voiture de 20 m le long de l'axe Y du monde et de 5 m le long de son axe Z.

Source : `RacingGame.Gameplay/Components/ChaseCameraRigComponent.cs` (ADR-0047, Proposed)

#### Scenario: Arrivée

- **WHEN** le joueur termine son dernier tour
- **THEN** la caméra quitte la poursuite sans transition et se place sur l'orbite, tournée vers la voiture

### Requirement: Angle de l'orbite de fin

L'angle de l'orbite SHALL partir de 0 à l'arrivée et SHALL avancer de 1/2593 radian par milliseconde, soit un tour en 16,3 s environ.

Source : `RacingGame.Gameplay/Components/ChaseCameraRigComponent.cs` (ADR-0047, Proposed)

#### Scenario: Un tour d'orbite

- **WHEN** environ 16,3 s se sont écoulées depuis l'arrivée, voiture immobile
- **THEN** l'œil est revenu à son point de départ

### Requirement: Réglage de la distance de vue

Pendant le compte à rebours et la course, le joueur SHALL pouvoir réduire la distance de vue avec PageUp ou le bouton X de sa manette, et l'augmenter avec PageDown ou le bouton Y, de 2 par seconde tant que la touche est tenue. La molette SHALL la modifier de l'opposé de son delta divisé par 500.

Source : `RacingGame.Gameplay/Components/ChaseCameraRigComponent.cs` (ADR-0047, Proposed)

#### Scenario: Rapprocher la caméra

- **WHEN** le joueur tient PageUp pendant la course
- **THEN** la distance de vue diminue et l'œil se rapproche de la voiture

#### Scenario: Pendant l'orbite de fin

- **WHEN** le joueur tient PageDown après l'arrivée
- **THEN** la distance de vue et l'orbite ne changent pas

### Requirement: Bornes et durée de la distance de vue

La distance de vue SHALL valoir 1 au chargement de chaque course. Elle SHALL rester entre 0,4 et 1,8 une fois le compte à rebours terminé ; pendant le compte à rebours, seul le minimum de 0,4 s'applique.

Source : `RacingGame.Gameplay/Components/ChaseCameraRigComponent.cs`, `RacingGameCasaEngine/Bootstrap/RaceFrontEndFlow.cs` (ADR-0047, Proposed)

#### Scenario: Maximum dépassé pendant le compte à rebours

- **WHEN** le joueur porte la distance de vue au-delà de 1,8 pendant le compte à rebours
- **THEN** elle est ramenée à 1,8 une fois le compte à rebours terminé

#### Scenario: Nouvelle course

- **WHEN** le joueur règle la distance de vue, revient au menu et lance une autre course
- **THEN** la distance de vue vaut de nouveau 1

### Requirement: Caméra pendant la pause

La poursuite SHALL continuer à se mettre à jour pendant la pause de la course, y compris le lissage et le réglage de la distance de vue.

Source : `RacingGame.Gameplay/Components/ChaseCameraRigComponent.cs`, `RacingGame.Gameplay/GameFramework/RaceGameMode.cs`

#### Scenario: Distance de vue en pause

- **WHEN** la course est en pause et le joueur tient PageUp
- **THEN** la distance de vue diminue et la caméra se rapproche de la voiture

### Requirement: Bascule de la caméra libre

La touche F1 SHALL activer ou couper la caméra libre dans un monde de course dont la session est active. Tant qu'elle est active, la poursuite SHALL s'arrêter et le joueur SHALL perdre la conduite.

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

### Requirement: Caméra figée sous automatisation

Quand les animations d'écran sont figées par une capture automatique, l'angle de l'orbite de fin SHALL rester à 0. Quand une automatisation tient le compte à rebours à une valeur, la descente SHALL rester au moment correspondant.

Source : `RacingGame.Gameplay/Components/ChaseCameraRigComponent.cs`, `RacingGame.Gameplay/GameFramework/RaceGameMode.cs`, `RacingGameCasaEngine/Bootstrap/UiScreenCaptureValidator.cs`, `RacingGameCasaEngine/Bootstrap/ChaseViewCaptureValidator.cs`

#### Scenario: Capture de l'écran de fin

- **WHEN** la capture des écrans d'interface atteint la fin de course
- **THEN** la caméra garde l'angle 0 de l'orbite au lieu de tourner

#### Scenario: Compte à rebours tenu

- **WHEN** une automatisation tient le compte à rebours à 2,4 s, voiture immobile
- **THEN** la caméra garde la pose de descente de 2,4 s
