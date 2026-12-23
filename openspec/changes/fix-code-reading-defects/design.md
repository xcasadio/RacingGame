# Design

## Context

Voir `proposal.md` pour les défauts. Contraintes du code :

- `CurrentSpeedMph` est sans signe et sert aussi au HUD et aux audits de la voiture. La télémétrie porte déjà une vitesse signée dans les deux modes de conduite (`SpeedUnitsPerSecond`, écrite par `ArcadeVehicleDynamicsSolver.cs:273` et `SimulationVehicleDynamicsSolver.cs:571`).
- Les modes d'automatisation ignorent F1 et ne doivent pas écrire les réglages du joueur ; le banc n'exerce donc ni la caméra libre ni un fichier d'options abîmé.
- Le jeu n'a pas de projet de tests.

## Goals / Non-Goals

**Goals:**

- Corriger chaque défaut à sa source, avec le plus petit changement.
- Garder identiques les images du banc que les textes ne touchent pas.

**Non-Goals:**

- Créer un projet de tests.
- Changer la conduite, la vitesse affichée ou les audits.

## Decisions

1. **Lacet de la caméra libre : `Atan2(-forward.X, -forward.Z)`.** C'est l'inverse exact de la rotation que `Update` applique. Changer `Update` toucherait aussi le sens de la souris, qui est correct.

2. **L'état de la voiture dit si elle recule.** `RaceCarStateComponent` reçoit une propriété `IsReversing`, copiée par `VehicleDynamicsComponent` : vitesse signée de la télémétrie inférieure à 0. `Clone` la copie comme les autres ; elle n'est pas sérialisée. La poursuite prend alors un rapport de vitesse nul. La distance est continue au passage par 0, et le lissage existant s'applique.
   - Écarté : signer `CurrentSpeedMph`, qui changerait le HUD et les audits.
   - Écarté : le signe de l'original, sur décision de l'auteur. En arcade, à 12 unités par seconde en recul, l'œil serait à 0,5 à 1,0 m derrière le centre de la voiture.
   - Écart voulu avec l'original : ADR-0052, `Accepted`, qui précise l'ADR-0047 sans la réécrire.

3. **Options : tout lire, puis tout appliquer.** `Load` lit toutes les valeurs avant de modifier l'état. Une erreur est journalisée et laisse l'état intact, comme `DisplaySettingsPersistence.Load`. Une valeur impossible à convertir, comme « abc » pour un volume, rend donc tout le fichier invalide, et un état à moitié chargé est impossible. Une valeur convertible, comme "80", reste acceptée comme aujourd'hui. Le fichier n'est ni renommé ni réécrit au démarrage.
   - Écarté : récupérer les valeurs valides une à une, plus de code pour un cas rare.
   - Écarté : garder une copie `.bad`, sur décision de l'auteur.
   - Une clé absente ou un mode de conduite inconnu gardent leur traitement actuel.

4. **Textes des aides**, en anglais comme le reste de l'interface :
   - Fin de course : `Press Space, Enter, Escape, A, B, X, click, Start, or Back to return to menu.`
   - Pause : `Press Escape, GamePad Start or Back to resume instantly, or use the buttons below.`
   - Aide, pause : `Pause with Escape, GamePad Start or Back once the countdown is over.`
   - Aide, caméra : `Use Page Up and Page Down, GamePad X and Y, or the mouse wheel to change chase distance during a race.`

5. **Vérification sans projet de tests.** Un petit programme jetable sous `artifacts/`, hors version, appelle par réflexion le code construit : le calcul des angles de la caméra libre, dont la direction est rebâtie par la même expression que `Update`, et la lecture des options, sur des fichiers temporaires. Pour la marche arrière, une modification temporaire du jeu, jamais committée, force la commande de recul et relève la distance dans la poursuite elle-même, sur le repère de voiture qui a servi à la pose (la voiture avance après la caméra). Le mode arcade est la preuve : le mode simulation recule trop lentement pour montrer l'écart, on y contrôle donc `IsReversing` et le rapport nul.

## Risks / Trade-offs

- [Une ligne d'aide plus longue déborde ou passe à la ligne] → capture de l'écran d'aide montrée à l'auteur ; si elle déborde, la tâche passe en ⚠️ avec une formulation plus courte à valider.
- [Le signe de la vitesse oscille quand la voiture est presque arrêtée] → sans effet visible : la distance est continue en 0.
- [Le journal seul signale un fichier abîmé] → choix de l'auteur ; quitter l'écran Options remplace le fichier.
