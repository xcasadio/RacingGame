# Design

## Context

Références de code vérifiées le 2026-12-23 sur `f3a6b6f`. « u » est l'unité du monde. « Calculé » désigne une simulation Python jetable, hors du dépôt ; rien n'a encore été mesuré en jeu pour ce changement.

### L'original

`RacingGameOriginal/Core/GameLogic/CarPhysics.cs`, à 60 images par seconde, avec `mph = vitesse × 1,609344 × 3,6` :

- la position avance de `vitesse × direction × dt × 1,75` (`:800`) ;
- une force s'accumule tant que l'on accélère, puis se dissipe : le démarrage est progressif ;
- la résistance croît avec la vitesse (`:73-88`) et la vitesse ne perd jamais plus de 1 par 1/60 s par ce moyen ;
- Bas, qui freine et recule, inverse la force et retire en plus la moitié de la vitesse par seconde, trois fois moins en recul ;
- aucun rapport de boîte n'entre dans la force ; le rapport affiché est décoratif.

Les trois voitures (`Core/GameScreens/CarSelection.cs:30-63`) : 288,75 mph, 1015 kg, accélération 2,125 ; 275 mph, 1175 kg, 3,0 ; 242 mph, 875 kg, 2,5.

### Le portage

- L'échelle est fixée par deux constantes, 36 et 38 u/s pour 275 mph (`CarPerformanceProfile.cs:109-139`). La boîte se recale seule sur la vitesse maximale (`RaceFrontEndCatalog.cs:254-300`).
- Accélérations d'aujourd'hui : elles sont déjà proches de celles de l'original **en u/s²** dans les trois premières secondes. Ce qui manque, c'est la suite : la voiture arcade plafonne en 3 s à 36 u/s, l'original continue pendant 8 à 15 s et plus. Multiplier toutes les accélérations par 2,3 serait donc faux.
- L'audit `c5` de la simulation confirme une perte de déplacement : voiture 1 entre 7,833 s et 8,683 s, 25,7 u parcourues en 0,85 s, soit 30,2 u/s, pour 35,7 u/s affichés en moyenne. Le code l'explique : la position est avancée, puis ramenée vers l'appui calculé **avant** l'avance (`SimulationVehicleDynamicsSolver.cs:245-246`), à raison de `RideHeightCorrection / 60`, soit 15 à 16 %.

### Cibles

Calculées avec la formule de l'original, à plat, départ arrêté. Ces tableaux sont recopiés dans le banc.

Marche avant, vitesse en mph et distance en u :

| Voiture | 1 s | 2 s | 3 s | 5 s | 10 s | 15 s | 20 s | Vitesse maximale |
|---|---|---|---|---|---|---|---|---|
| 1 | 21 / 2 | 58 / 14 | 91 / 37 | 142 / 109 | 215 / 385 | 249 / 739 | 266 / 1129 | équilibre vers 281 mph, 84,8 u/s |
| 2 | 26 / 3 | 69 / 17 | 108 / 45 | 165 / 128 | 242 / 444 | 275 / 839 | 275 / 1254 | 275 mph, 83,1 u/s, en 14,6 s et 803 u |
| 3 | 29 / 3 | 77 / 19 | 119 / 49 | 178 / 140 | 242 / 476 | 242 / 841 | 242 / 1206 | 242 mph, 73,1 u/s, en 8,55 s et 370 u |

La voiture 1 n'atteint jamais ses 288,75 mph : la résistance l'arrête avant, dans l'original aussi.

Marche arrière avec Bas, départ arrêté :

| Voiture | 1 s | 2 s | 3 s | 5 s | 10 s | Plafond |
|---|---|---|---|---|---|---|
| 1 | 20 / 2 | 51 / 13 | 76 / 33 | 104 / 88 | 126 / 267 | 131 mph, 39,6 u/s |
| 2 | 24 / 3 | 61 / 16 | 90 / 39 | 121 / 104 | 144 / 309 | 149 mph, 44,9 u/s |
| 3 | 27 / 3 | 68 / 18 | 98 / 43 | 131 / 114 | 155 / 335 | 159 mph, 48,2 u/s |

Freinage avec Bas depuis la vitesse maximale atteinte, temps et distance :

| Voiture | jusqu'à 75 % | 50 % | 25 % | 5 % |
|---|---|---|---|---|
| 1 | 0,52 s / 38 u | 1,13 / 70 | 1,98 / 96 | 3,00 / 108 |
| 2 | 0,52 / 37 | 1,10 / 67 | 1,90 / 91 | 2,78 / 102 |
| 3 | 0,52 / 33 | 1,08 / 58 | 1,80 / 77 | 2,55 / 85 |

Roue libre : la vitesse tombe à 75 % en 5,3 à 6,0 s, à 50 % en 13,8 à 15,2 s. Le portage s'arrête aujourd'hui en 2 s environ.

Direction, à fond, sensibilité par défaut : 1,625 rad/s de 20-40 mph jusqu'à la vitesse maximale, 1,12 rad/s après 0,25 s, 1,46 après 0,5 s. Rayon de 18,6 u à 100 mph, 37,2 à 200, 51,1 à 275.

## Goals / Non-Goals

**Goals**

- Même vitesse dans le monde pour les mêmes mph affichés que l'original, dans les deux modes.
- Des cibles chiffrées, mesurées sans l'auteur et répétables.
- Une voiture qui reste sur la piste, dans les glissières et dans les boucles à 83 u/s.

**Non-Goals**

- Un comportement identique à l'original au virage près : le portage garde sa propre tenue sur la surface.
- Reproduire les comportements accidentels de l'original (décision 4).
- Rendre les réglages éditables.

## Decisions

### 1. Une seule échelle, 1,75 / (1,609344 × 3,6) = 0,30206 u/s par mph

Les deux modes lisent la même constante. Autre choix écarté : garder 36 et 38 et changer l'affichage. Le compteur dirait vrai, mais la voiture resterait lente, ce qui est la plainte.

ADR-0053 enregistre l'échelle, la loi arcade et les écarts de la décision 4.

### 2. Arcade : la formule de l'original, pas des coefficients agrandis

Le solveur applique l'accumulation de force, la dissipation, la résistance, le frein de Bas et les bornes de l'original, avec la masse et l'accélération d'origine de chaque voiture. Les facteurs par image de l'original sont écrits en puissance de `dt × 60`. La marche arrière et la roue libre en découlent, sans constante propre. Accélération et frein analogiques de la manette multiplient la force.

La boîte ne module plus la force en arcade ; elle continue d'alimenter le rapport affiché et le compte-tours. La référence d'accélération de l'aiguille devient l'accélération maximale de la voiture ; à l'arrêt, l'aiguille reste à zéro.

Pourquoi : un modèle à accélération constante ne peut pas suivre à la fois le départ lent et la longue montée. La formule donne aussi le freinage et le recul sans réglage. Tolérance : 2 % sur la vitesse, 3 % sur la distance et les temps, à partir de 2 s.

### 3. Simulation : coefficients réglés, structure gardée

Le mode simulation est une création du portage. Il garde ses forces par roue, sa boîte et `f3a6b6f`. Valeurs de départ, calculées avec le modèle en ligne droite du portage et la boîte de chaque voiture ; ce modèle redonne les vitesses à 3 s de l'audit `c5` à 2 % près (136, 144 et 156 mph contre 135, 141 et 155).

| Voiture | `MaxDriveForce` | résistance totale (1/s) | `MaxBrakeForce` | force de recul | recul maximal (u/s) |
|---|---|---|---|---|---|
| 1 | 7400 → 9950 | 0,132 → 0,100 | 8900 → 25400 | 4000 → 8100 | 12 → 39,6 |
| 2 | 8450 → 12700 | 0,137 → 0,084 | 9600 → 31700 | 4600 → 11300 | 12 → 44,9 |
| 3 | 7800 → 9450 | 0,190 → 0,032 | 9000 → 24500 | 4300 → 8400 | 12 → 48,2 |

La résistance totale est `LongitudinalDamping / masse + LinearDrag`. Ces départs tiennent les vitesses avant de 3 à 20 s à 3 % près et le freinage à 8 % près. Avant 3 s, la simulation part plus fort que l'original (32 mph contre 21 à 1 s pour la voiture 1) : le modèle n'a pas de montée progressive. C'est accepté. Le recul est à 7 à 11 % des cibles et reste à affiner au banc.

Tolérance : 10 % sur la vitesse et la distance à partir de 3 s en avant et sur le freinage ; 15 % sur le recul à partir de 2 s ; 3 % sur les plafonds.

En virage, le but est qu'à une vitesse affichée donnée la voiture suive le même rayon qu'aujourd'hui. Avec k = 83,07 / 38 = 2,186 :

- grandeurs en force ou en accélération latérale (`TireGripScale`, plancher de 900) × k² = 4,78 ;
- taux et amortissements (`LateralGrip`, `AngularDrag`, `OrientationStabilization`, `RideHeightCorrection`) × k ;
- masse, inertie, ressorts, amortisseurs, angles et rayon des roues inchangés ;
- constantes 120 et 6 du glissement affiché (`:208`) revues avec les mêmes règles ; elles ne servent qu'à l'affichage ;
- valeurs de secours : accélérations recalées sur les cibles, taux de direction de secours inchangé.

L'adhérence atteint alors environ 50 u/s², donc un rayon de 137 u à 83 u/s. Le dixième le plus serré des virages est sous 92 u sur Beginner, 60 sur Advanced et 57 sur Expert : il faut freiner en simulation. Sans ce changement, le rayon serait de 650 u et le jeu injouable.

### 4. Direction arcade : le taux de l'original, sans ses accidents

`TurnRateRadiansPerSecond` vaut 1,389 pour les trois voitures, soit 1,625 rad/s avec la sensibilité par défaut de 60, qui multiplie par 1,17 (`RacingPlayerController.cs:18`). Le taux est constant au-dessus de 20 mph et croît linéairement en dessous. Il suit la commande avec une constante de temps de 0,21 s, qui redonne les 1,12 et 1,46 rad/s de l'original.

Aujourd'hui le taux est proportionnel à la vitesse, donc le rayon est constant, environ 21 u. Il devient plus large à haute vitesse, comme dans l'original.

Écarts voulus :

- la voiture ne pivote pas à l'arrêt, comme aujourd'hui (l'original tourne à 0,96 rad/s sans avancer) ;
- en recul, la voiture tourne dans le sens d'une vraie voiture, avec 0,75 du taux, comme aujourd'hui (l'original garde le sens de la marche avant, puis l'inverse vers 117 mph) ;
- S fait comme Bas. Dans l'original, S recule sans frein jusqu'à 275 mph, ce qui a l'air accidentel ;
- la voiture 3 perd son avance de 12 à 17 % en rotation : l'original donne le même taux à toutes.

Écart existant, laissé tel quel : dans l'original, Espace, le bouton central de la souris, la gâchette gauche et B freinent à pleine force sans jamais reculer (`CarPhysics.cs:740-743`). Le portage ne lit ni Espace ni la souris, et la gâchette gauche et B y font comme Bas : ils freinent, puis reculent (`RacingGame.Gameplay/Components/VehicleInputReader.cs`). L'auteur n'a pas demandé de changer les commandes ; ce changement n'y touche pas.

Conséquence pour les cibles de freinage : elles sont toutes celles de Bas, le seul frein que les deux jeux ont en commun. Elles valent aussi pour la gâchette gauche et B du portage. Le frein plein de l'original est plus court (voiture 1, de 281 mph à 25 % : 1,35 s et 61 u, contre 1,98 s et 96 u avec Bas) ; il n'est pas une cible et le banc ne le mesure pas.

### 5. Glissières : une règle commune aux deux modes

Le calcul du contact, aujourd'hui privé au solveur arcade (`:331-373`), devient un fichier partagé, qui rend la position permise, la force du choc et le côté ; chaque solveur applique ensuite la règle ci-dessous à sa vitesse. La simulation borne aussi la position latérale et retire la vitesse qui va vers la glissière. À 83 u/s, la voiture avance de 1,38 u par pas, et la seule pénalité de 0,93 par pas ne garantit pas l'arrêt.

Sous 45°, le frottement garde 0,96 à 0,93 de la vitesse par 1/60 s, comme aujourd'hui ; l'original utilise les mêmes valeurs selon le coin touché. À 45° et plus, la vitesse tombe à zéro, comme dans l'original. Le seuil est déjà celui de la vibration (`RaceGamepadVibration.cs:24`).

`ShoulderWidth` (2,5), `GuardRailInset` et `BarrierContactMargin` sont des longueurs : inchangées. `ShoulderDeceleration` (12) reste : en arcade, cette branche n'est jamais atteinte, car le contact avec la glissière vient avant la sortie de route. L'original n'a pas de bas-côté.

### 6. Fermer le profil physique de la piste

`RaceTrackPhysicsProfile` a un segment de moins que de points et sa recherche s'arrête aux bouts (`:11-68`). Le dernier point ne répète pas le premier : il manque 3,47 u sur Beginner, 4,35 sur Advanced et 2,53 sur Expert (calculé). La voiture arcade est reposée sur le dernier point à chaque image, donc elle ne devrait pas passer. C'est déduit du code : la tâche 5.1 le montre d'abord au banc.

Correction : un paramètre `isClosed`, vrai pour les pistes, ajoute le segment de fermeture et fait boucler la fenêtre. La ligne droite du banc reste ouverte.

La fenêtre de ±16 segments couvre environ ±40 u. Un pas en fait 1,38 au plus : elle suffit et ne change pas. La nouvelle recherche des roues de la simulation, au-delà de 4,8 u, reste valable aussi.

### 7. Pas de 1/60 s au plus

Un petit fichier commun, `VehicleDynamicsStepper`, sert au composant et au banc : le banc mesure ainsi le même découpage que le jeu. Il découpe une image en `n = plafond(dt × 60 − 0,01)` pas égaux, avec un maximum de 30, puis applique la position une fois. À 60 images par seconde, il reste un seul pas : le résultat ne change pas. Le jeu est à pas fixe, mais une image peut durer jusqu'à 0,5 s, soit 41 u. Les points de contrôle testent déjà le segment parcouru (`RaceCheckpointTriggerComponent.cs:35-53`).

### 8. Ce qui dépend de la vitesse autour de la voiture

| Élément | Décision |
|---|---|
| Boîte, régime, compteur | Recalés par `FinalDriveRatio`. Mêmes rapports et mêmes régimes aux mêmes mph. Le rapport affiché reste celui du portage. |
| Distance de la caméra | Rapport de mph : inchangée. |
| Retard de la caméra | Seul le vecteur L-œil est lissé, donc pas de retard en translation. La pose lit la position de la mise à jour précédente : 1,38 u à fond au lieu de 0,6. L'ordre est voulu (`race-camera`) ; il ne change pas, l'auteur le juge à l'essai. |
| Rotation visible des roues | Avec le rayon de 0,43, 193 rad/s, soit plus d'un demi-tour par image. L'original tourne à vitesse / 1,75, soit 47,5 rad/s. L'angle visible est multiplié par 0,43 / 1,75 ; l'angle physique et la boîte ne changent pas. |
| Vibration | Dépend de l'angle du choc : inchangée. |
| Traces, sons de moteur et de frein | Absents du portage. |
| Journal de déplacement | Le seuil de saut de 1,25 u (`ArcadeVehicleDynamicsSolver.cs:15`) serait franchi à chaque image et remplirait le journal de 320 lignes : il devient 1,5 × vitesse × dt + 0,5 u. |

### 9. Mesurer le déplacement, sans fenêtre

`scripts/RgceDrivingBench` est un programme console bâti sur le modèle de `scripts/RgceAssetCooker`, qui charge déjà le catalogue et construit des mondes et la voiture sans carte graphique (`WorldWriter.cs:43-52`). Il appelle les solveurs avec un contexte construit à la main. Il lui faut un `InternalsVisibleTo` et un accesseur `internal` sur `RaceTrackPhysicsComponent.TrackPhysicsProfile`. Il ne lance pas le jeu, donc n'a pas besoin du verrou.

- **Parcours** : une ligne droite plate de 4000 u, large, pour les vitesses ; les trois pistes réelles pour les virages, les boucles, la ligne de départ et les tours. Aucune piste n'a les 800 u de ligne droite nécessaires : le plus long tronçon presque droit fait 529 u.
- **Mesures** : la distance est la somme des déplacements de la position entre deux pas, et la vitesse est ce déplacement divisé par le temps. Le compteur est noté à côté, avec l'écart entre les deux ; cet écart doit rester sous 1 %.
- **Essais**, 3 voitures × 2 modes : accélération, vitesse maximale, freinage, recul, roue libre, virage à fond et taux de rotation, choc à 20° et à 90°, cadences 30, 60 et 144.
- **Tours** : un pilote automatique vise un point devant la voiture et règle sa vitesse sur la courbure et le freinage mesuré. Les points de contrôle et `RaceGameMode` comptent les tours. Le banc fait la course entière.
- **Sortie** : un texte trié, à format fixe, sans date. Deux passes doivent être identiques à l'octet. Code 1 si une cible est manquée ; `--report-only` relève sans juger.

Les cibles viennent des tableaux ci-dessus, dans un fichier du banc, et non du code du jeu : sinon l'arcade se comparerait à elle-même.

En complément, les deux audits du jeu relèvent la distance parcourue. L'audit de vitesse maximale cherche toujours la piste autour du segment 0 (`CarTopSpeedAuditValidator.cs:253`), donc la voiture finit dans la glissière : 10 mph à la fin pour deux voitures sur trois en `c5`. Il suivra le segment courant. Il ne jugera plus la convergence sur piste ; c'est le rôle du banc.

### 10. Meilleurs temps : gardés

Estimation sur la ligne médiane, avec l'accélération et le freinage de l'original et un taux de rotation utile de 0,9 à 1,625 rad/s. Le premier tour du portage va jusqu'à 80 % de la piste, les suivants font un tour complet.

| Piste | Meilleur temps codé | Aujourd'hui, 80 % à 36 u/s constants | Premier tour estimé | Tour lancé estimé |
|---|---|---|---|---|
| Beginner | 71,82 s | 75,6 s | 41 à 51 s | 42 à 51 s |
| Advanced | 108,22 s | 123,5 s | 70 à 90 s | 82 à 105 s |
| Expert | 151,51 s | 254,1 s | 132 à 164 s | 163 à 212 s |

Selon cette estimation, aucun n'est accessible aujourd'hui en arcade. Tous le deviennent, celui d'Expert au premier tour seulement, avec une bonne conduite. Les temps de l'original (75, 150 et 225 s) sont accessibles aussi. Le tableau ne change donc pas ici. Le banc remplacera ces estimations par des mesures.

### 11. Ordre et partage des fichiers

`RaceFrontEndCatalog.cs` et `CarPerformanceProfile.cs` contiennent aujourd'hui les réglages des deux modes. La tâche 1.3 les sépare, sans changer le comportement, pour que l'arcade et la simulation avancent en parallèle. La boîte se calcule sur l'échelle de la simulation pour les deux modes : une branche arcade seule a donc un rapport affiché faux jusqu'à la fusion. Elle reste compilable et ses mesures de vitesse sont justes.

## Références qui changent

| Référence `c5` | Attendu |
|---|---|
| `car-profile/car-profile-audit.txt` | Change en entier : vitesses à 3 s, virage, colonnes ajoutées. À 3 s, l'arcade affichera environ 91, 108 et 119 mph au lieu de 288, 234 et 240. |
| `car-top-speed/car-top-speed-audit.txt` et `details/` | Change en entier. |
| 76 images, dont interface et vues de poursuite | Identiques : la voiture y est à l'arrêt, et les barres de sélection viennent d'`OriginalCarSelection`. |
| `export/scene.json` | Identique attendu, à vérifier. |

Le mph affiché à 3 s baisse alors que la voiture va aussi vite dans le monde : c'est l'effet le plus surprenant pour le joueur, et c'est celui de l'original.

## Essai de l'auteur

1. Reculer longtemps dans les deux modes, avec les trois voitures, puis repartir en avant.
2. Monter à la vitesse maximale, en boucles et en virages serrés compris.
3. Freiner avant un virage, puis lâcher tout : la voiture roule longtemps.
4. Toucher la glissière de côté, puis de face, et se dégager en reculant.
5. Finir une course entière et passer plusieurs fois la ligne de départ.
6. Juger la caméra à fond, la rotation des roues et l'aiguille.
7. Régler la sensibilité, au clavier et à la manette.

## Risks / Trade-offs

- [La simulation devient trop dure ou instable avec l'adhérence × 4,78] → le banc couvre les cadences, les boucles et les tours ; les coefficients se règlent dans un seul fichier.
- [Le pilote automatique échoue à cause de sa conduite et non du jeu] → il doit finir les trois pistes dans les deux modes ; un échec est rapporté avec sa position, sans élargir la tolérance.
- [Le banc sans fenêtre diffère du jeu] → la tâche 7.1 compare le banc et l'audit du jeu sur le même essai, à 2 % près.
- [Le contrôle « compteur égal au monde » cache une pente] → le déplacement est mesuré en 3D.
- [Le portage paraît moins vif, avec 3 s pour 91 à 119 mph] → c'est la cible décidée ; l'auteur juge à l'essai.
- [Conflit avec un autre changement sur `RaceTrackLayout.cs`] → une seule ligne, faite avant que `convert-tracks-to-splines` fige ses références.

## Migration Plan

Aucune donnée à migrer. Les options et les fichiers du joueur ne contiennent pas de vitesse. Retour arrière : annuler les commits.

## Points ouverts

1. **Un tour doit-il finir à la ligne de départ ?** Il finit aujourd'hui à 80 % de la piste. Ce point n'appartient pas à ce changement et ne bloque aucune tâche. Recommandation : ne rien faire ici ; si l'auteur le veut, ouvrir un changement à part, qui reprendrait aussi les temps codés, car 151,51 s sur Expert ne serait plus accessible avec un tour complet, selon l'estimation.
