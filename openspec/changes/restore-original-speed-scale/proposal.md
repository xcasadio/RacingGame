# Proposal

## Why

La voiture recule très lentement alors que le compteur affiche 87 mph. Le compteur ne ment pas sur la proportion, c'est l'échelle qui est fausse : dans le portage, 275 mph valent 36 unités par seconde en arcade et 38 en simulation (`RacingGame.Gameplay/Cars/CarPerformanceProfile.cs:109-139`), alors que l'original avance de 47,466 × 1,75 = 83,07 unités par seconde à la même vitesse affichée (`RacingGameOriginal/Core/GameLogic/CarPhysics.cs:53-56`, `:107-109` et `:800`). Tout va donc 2,2 à 2,3 fois trop lentement, en avant comme en arrière, sur des pistes de taille d'origine.

L'auteur a décidé de rétablir toute l'échelle, en marche avant et arrière, dans les deux modes, dans un changement à part, fait en premier.

## What Changes

- 275 mph valent 83,07 unités par seconde dans les deux modes. Les vitesses maximales redeviennent celles de l'original : 288,75, 275 et 242 mph (le portage a arrondi à 288, 275 et 240).
- **Arcade** : l'accélération, la résistance, le freinage, la roue libre et la marche arrière suivent la formule de l'original. La direction suit son taux de rotation.
- **Simulation** : le modèle à pneus reste. Ses coefficients sont réglés pour atteindre les mêmes cibles en ligne droite, avec une tolérance plus large, et l'adhérence suit l'échelle de vitesse.
- **Marche arrière** : plafond de 131, 149 et 159 mph selon la voiture, au lieu de 12 unités par seconde pour toutes. La structure posée par le commit `f3a6b6f` (coupure au plafond, frein seulement contre le mouvement) est gardée.
- **Défauts révélés par l'échelle, corrigés ici** :
  - la simulation perd 15 à 16 % de son déplacement, donc même son compteur est faux par rapport au monde ;
  - le profil physique de la piste n'est pas fermé entre le dernier et le premier point, ce qui bloque la voiture arcade avant la ligne de départ (déduit du code) ;
  - la simulation n'a pas d'arrêt latéral aux glissières ;
  - un choc de face arrête la voiture, comme dans l'original.
- Une image longue est découpée en pas de 1/60 s au plus.
- La rotation visible des roues suit celle de l'original.
- **Mesure automatique** : un banc de conduite sans fenêtre, qui relève le déplacement en unités du monde et non le compteur, pour l'accélération, la vitesse maximale, le freinage, la marche arrière, les virages et des tours complets. Les deux audits de voiture du jeu relèvent aussi le déplacement.
- ADR-0053, écrite par une tâche.

Hors périmètre :

- les pistes, leur format et leur conversion (`convert-tracks-to-splines`) ; aucun fichier `.Track` ne change ;
- les données de voiture en assets (`run-the-game-from-the-editor`) ;
- le fait qu'un tour finisse au troisième point de contrôle, à 80 % de la piste (`RacingGame.Gameplay/GameFramework/RaceGameMode.cs:147-170`) : un changement à part, si l'auteur le veut ;
- les commandes : la gâchette gauche et B continuent de freiner puis de reculer, alors que l'original y met un frein plein sans recul (design, décision 4) ;
- la caméra : ses formules dépendent du rapport de vitesse et restent telles quelles ;
- les traces de pneus et les sons de moteur et de frein : le portage n'en a pas, il n'y a rien à mettre à l'échelle ;
- le jeu original et l'ancien portage `RacingGame/`.

## Capabilities

### New Capabilities

- `car-driving` : échelle de vitesse, accélération, freinage, marche arrière, direction, glissières, continuité de la piste, indépendance de la cadence et mesure répétable, pour les deux modes.

### Modified Capabilities

Aucune. `race-camera` et `screens-and-hud` décrivent des rapports de vitesse et des mph affichés ; leurs exigences restent vraies. Aucun mode d'automatisation n'est ajouté au jeu.

## Impact

- Code du jeu : `RacingGame.Gameplay/Cars/`, `RacingGame.Gameplay/Race/RaceFrontEndCatalog.cs`, les deux solveurs et les composants voisins de `RacingGame.Gameplay/Components/`, `RacingGame.Gameplay/Track/RaceTrackPhysicsProfile.cs` et une ligne de `RaceTrackLayout.cs`.
- Exécutable : `RacingGameCasaEngine/Bootstrap/CarProfileAuditValidator.cs` et `CarTopSpeedAuditValidator.cs`.
- Outil nouveau : `scripts/RgceDrivingBench/`.
- Aucun fichier d'asset ou de projet ne change, aucune API publique n'est retirée. Le moteur n'est pas touché.
- Références du banc : `car-profile-audit.txt`, `car-top-speed-audit.txt` et ses détails changent. Les 76 images, les vues de poursuite et l'export de scène doivent rester identiques. Seul l'auteur adopte la nouvelle référence.
- Autres changements :
  - `convert-tracks-to-splines` doit figer ses références de physique après la fermeture du profil (tâche 5.1) ;
  - `run-the-game-from-the-editor` part des fichiers de réglage créés par la tâche 1.3.
