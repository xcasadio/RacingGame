# Proposal

## Why

La rédaction des quatre specs de base a fait lire le code en entier et a montré quatre défauts du jeu et des textes périmés (points O1 à O5 de `ai-agent/tasks/rgce-openspec-adoption-tasks.md`). L'auteur a demandé leur correction le 2026-12-23.

Faits vérifiés dans le code :

- **Caméra libre** : `DebugFreeCameraComponent.InitializeFromCamera` calcule le lacet par `Atan2(forward.X, -forward.Z)`, alors que `Update` reconstruit une direction dont le X vaut `-sin(lacet)`. La vue part donc en miroir gauche-droite à l'activation. Formule rejouée sur la DLL de MonoGame ; le jeu n'a pas été lancé.
- **Réglages** : `FrontEndOptionsPersistence.Load` ne protège pas la lecture et est appelé par le constructeur du jeu (`RacingGameCasaEngineGame.cs:97`). Un `front-end-options.json` illisible arrête donc le jeu à chaque démarrage. `DisplaySettingsPersistence.Load` du moteur se protège déjà.
- **Marche arrière** : `CarPerformanceProfile.cs:125-131` donne une vitesse sans signe, donc la caméra s'éloigne en reculant. Celle de l'original se rapproche (`RacingGameOriginal/Core/GameLogic/CarPhysics.cs:1218-1220`).
- **Aides** : trois textes omettent des commandes acceptées (`RaceHudScreen.cs:92`, `Pause.xaml:13`, `RaceFrontEndCatalog.cs:48-49`).

## What Changes

- La caméra libre garde la direction de la vue quand F1 l'active.
- Un `front-end-options.json` illisible, ou dont une valeur ne peut pas être convertie, donne les options par défaut et une erreur dans le journal. Le fichier reste en place jusqu'à la sortie de l'écran Options, qui l'écrit comme aujourd'hui.
- En marche arrière, la caméra de poursuite garde la distance qu'elle a à l'arrêt. C'est un écart voulu avec l'original, décidé par l'auteur, qui donnerait une vue très plongeante.
- Les aides nomment aussi Échap en fin de course, Back de la manette pour la pause et la molette pour la distance de la caméra.
- Les commentaires et README périmés sont corrigés, sans changement de comportement.

Hors périmètre :

- les ADR, qui ne se réécrivent pas ;
- la musique, l'enregistrement des meilleurs temps et l'option Post Screen Effects, déjà connus et prévus ou voulus ;
- l'écriture protégée contre une interruption des fichiers de réglages ;
- la vitesse affichée au HUD en marche arrière, qui reste sans signe ;
- le recul presque nul en mode simulation, trouvé en relisant cette proposition : au-delà de 0,25 unité par seconde, le frein (8900 à 9600) l'emporte sur la poussée arrière (4000 à 4600) dans `SimulationVehicleDynamicsSolver` ; déduit du code, non mesuré en jeu ;
- le moteur : aucun changement n'y est nécessaire.

## Capabilities

### New Capabilities

Aucune.

### Modified Capabilities

- `race-camera` : distance de poursuite en marche arrière ; direction de la caméra libre à l'activation.
- `screens-and-hud` : fichier d'options illisible ; commandes nommées par les aides.

## Impact

- Code : `RacingGame.Gameplay/Components/` (caméra libre, poursuite, état de la voiture), `RacingGameCasaEngine/Persistence/FrontEndOptionsPersistence.cs`, `RacingGameCasaEngine/Screens/RaceHudScreen.cs`, `RacingGame.Gameplay/Race/RaceFrontEndCatalog.cs`, et les écrans `Pause`, `Help` et `RaceHud` (XAML et données de conception).
- Banc : `ui-help`, `ui-pause` et `ui-race-finished` doivent changer, dans leurs textes. L'auteur décidera de la nouvelle référence.
- Format du fichier d'options, mondes et assets cuits : inchangés.
- Une ADR pour l'écart de la marche arrière.
