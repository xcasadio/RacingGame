# screens-and-hud Specification

## Purpose

Décrire ce que les écrans de RacingGameCasaEngine font aujourd'hui : titre, menu principal, sélection de voiture et de piste, options, highscores, aide, HUD de course, pause et fin de course. Ce document couvre aussi la navigation, les assets d'écran, les sons de menu, la lecture et l'enregistrement des réglages, et l'isolement des modes d'automatisation.

## Requirements

### Requirement: Un écran est un asset .uiscreen lié à un view model

Chacun des neuf écrans (`Splash`, `MainMenu`, `CarSelection`, `TrackSelection`, `Options`, `Help`, `Highscores`, `RaceHud`, `Pause`) SHALL être chargé depuis un asset `.uiscreen` du catalogue nommé `Screen.<Nom>` et son fichier XAML, avec un view model de `RacingGame.Gameplay/ViewModels` comme contexte de données. Dans ces XAML, chaque élément MGUI SHALL porter un nom unique dans son fichier, préfixé selon son type (`wnd`, `pnl`, `img`, `lbl`, `btn`).

Source : `RacingGameCasaEngine/Screens/RaceXamlScreenBase.cs`, `RacingGameCasaEngine/Content/UI/Screens/`, `RacingGameCasaEngine/Content/AssetInfos.json`, `scripts/check_ui_element_names.py`

#### Scenario: Contrôle des noms

- **WHEN** `scripts/check_ui_element_names.py` trouve un élément sans nom, un préfixe qui ne correspond pas au type ou un doublon dans un fichier
- **THEN** il affiche chaque défaut et sort avec le code 1

#### Scenario: Catalogue et emplacements du XAML différents

- **WHEN** un écran à emplacements fixes s'ouvre alors que le jeu n'a pas le même nombre d'éléments que le XAML (couleurs, pistes, résolutions ou sections d'aide)
- **THEN** l'ouverture échoue avec une erreur qui donne les deux nombres

### Requirement: Un écran fermé libère ses liaisons

Un écran SHALL servir une seule fois : chaque transition en construit une nouvelle instance, et l'écran retiré de la pile d'écrans SHALL être libéré avec ses liaisons MGUI et sa prise sur l'asset.

Source : `RacingGameCasaEngine/Screens/RaceXamlScreenBase.cs`, `RacingGameCasaEngine/Bootstrap/RaceFrontEndFlow.cs`, `CasaEngine/CasaEngine/Framework/UI/GameScreenManager.cs`, `CasaEngine/CasaEngine/Framework/UI/XamlUIScreenBase.cs`

#### Scenario: Retour sur un écran déjà visité

- **WHEN** le joueur quitte l'aide puis la rouvre
- **THEN** l'ancienne instance a été libérée et une nouvelle est construite

### Requirement: Les images d'interface sont prémultipliées sauf le fond des menus

Les images fixes des écrans SHALL être désignées par des sprites `Ui.*` découpés dans des textures à alpha prémultiplié. Le fond des menus SHALL garder la copie à alpha non prémultiplié, dessinée à 0,85 d'opacité sur un monde effacé en noir.

Source : `scripts/generate_rgce_ui_assets.py`, `scripts/UiTexturePremultiplier/Program.cs`, `RacingGameCasaEngine/Content/UI/Sprites/`, `RacingGameCasaEngine/Content/UI/Screens/MainMenu/MainMenu.xaml`, `RacingGameCasaEngine/Bootstrap/RacingGameCasaEngineGame.cs`

#### Scenario: Fond et logo d'un menu

- **WHEN** un écran de menu est affiché
- **THEN** le sprite `Ui.Menu.Background` vient de la texture non prémultipliée et `Ui.Menu.Logo` de la texture prémultipliée

### Requirement: Les menus suivent la taille de la fenêtre

Les écrans du front-end SHALL recalculer leur mise en page à chaque mise à jour, en pixels, à partir des dimensions de référence du jeu d'origine (1024x640 pour les bandes, les boutons et le logo) et de la taille courante de la vue.

Source : `RacingGame.Gameplay/ViewModels/LegacyScreenLayout.cs`, `RacingGame.Gameplay/ViewModels/RaceMenuDecorationViewModel.cs`, `RacingGame.Gameplay/ViewModels/RaceMainMenuViewModel.cs`, `RacingGame.Gameplay/ViewModels/RaceTitleViewModel.cs`, `RacingGame.Gameplay/ViewModels/RaceTrackSelectionViewModel.cs`

#### Scenario: Changement de taille

- **WHEN** la taille de la vue change pendant qu'un menu est affiché
- **THEN** la bande, les boutons et le logo sont replacés pour la nouvelle taille à la mise à jour suivante

### Requirement: Navigation entre les écrans

Le jeu SHALL s'ouvrir sur l'écran titre, qui mène au menu principal ; celui-ci mène à la sélection de voiture, aux highscores, aux options, à l'aide ou à la sortie du jeu, et la sélection de voiture mène à la sélection de piste, qui lance la course. Un retour SHALL mener au menu principal, sauf depuis la sélection de piste, qui revient à la sélection de voiture.

Source : `RacingGameCasaEngine/Bootstrap/RaceFrontEndFlow.cs`, `RacingGameCasaEngine/Program.cs`

#### Scenario: Départ de course

- **WHEN** le joueur confirme une piste
- **THEN** le monde de course de cette piste est chargé et l'écran `RaceHud` s'affiche ensuite

#### Scenario: Retour depuis une course

- **WHEN** le joueur quitte la course par la pause ou par le panneau de fin
- **THEN** le monde du front-end est chargé et le menu principal s'affiche, sans repasser par l'écran titre

### Requirement: Écran titre

L'écran titre SHALL afficher l'image « Press START to continue. », qui clignote (cachée 0,375 s, montrée 0,75 s). Il SHALL se quitter par un clic gauche n'importe où, Espace, Échap, Entrée, ou Start ou A de la manette, avec le son ScreenBack.

Source : `RacingGameCasaEngine/Screens/SplashScreen.cs`, `RacingGame.Gameplay/ViewModels/RaceTitleViewModel.cs`

#### Scenario: Quitter le titre

- **WHEN** le joueur clique n'importe où dans l'écran titre
- **THEN** ScreenBack est joué et le menu principal s'ouvre

### Requirement: Menu principal

Le menu principal SHALL présenter cinq boutons (Play, Highscores, Options, Help, Quit), dont un toujours sélectionné : Play à la première ouverture, puis le dernier bouton choisi, gardé en mémoire et non enregistré. Gauche et Droite SHALL faire boucler la sélection, au clavier, à la croix ou au stick gauche ; Espace, Entrée ou A activent le bouton sélectionné, et un clic active le bouton cliqué.

Source : `RacingGameCasaEngine/Screens/MainMenuScreen.cs`, `RacingGame.Gameplay/ViewModels/RaceMainMenuViewModel.cs`, `RacingGame.Gameplay/Race/RaceFrontEndState.cs`

#### Scenario: Retour au menu

- **WHEN** le joueur ouvre les options depuis le menu puis revient
- **THEN** le bouton Options est sélectionné

#### Scenario: Souris immobile

- **WHEN** le joueur déplace la sélection au clavier alors que le pointeur immobile est sur un autre bouton
- **THEN** la sélection du clavier reste, jusqu'à ce que la souris bouge ou clique

#### Scenario: Échap au menu principal

- **WHEN** le joueur appuie sur Échap dans le menu principal
- **THEN** rien ne se passe

### Requirement: Sélection de voiture

L'écran SHALL proposer trois voitures et onze couleurs, avec les six barres de caractéristiques de la voiture choisie ; Gauche et Droite changent de voiture, Haut et Bas de couleur, et le bouton gauche tenu sur un carré prend sa couleur. Un carrousel 3D SHALL montrer les trois voitures dans la couleur choisie et amener la voiture choisie devant ; il n'est rendu que pendant cet écran et ses ombres suivent l'option Shadows.

Source : `RacingGameCasaEngine/Screens/CarSelectionScreen.cs`, `RacingGameCasaEngine/UI/CarSelectionCarousel.cs`, `RacingGame.Gameplay/ViewModels/RaceCarSelectionViewModel.cs`, `RacingGame.Gameplay/Race/RaceFrontEndCatalog.cs` (monde du carrousel chargé depuis un asset : ADR-0042, Proposed)

#### Scenario: Changer de voiture

- **WHEN** le joueur appuie sur Gauche alors que la dernière voiture est choisie
- **THEN** la première voiture est choisie, le carrousel tourne vers elle et Highlight est joué

#### Scenario: Confirmer ou revenir

- **WHEN** le joueur valide par A, Espace, Entrée ou un clic sur A SELECT
- **THEN** la sélection de piste s'ouvre avec ScreenClick ; Échap, B, Back ou un clic sur B BACK reviennent au menu principal avec ScreenBack

### Requirement: Sélection de piste

L'écran SHALL présenter trois cartes (Beginner, Advanced, Expert), Advanced étant choisie au lancement du jeu ; le choix est gardé en mémoire et n'est pas enregistré. La carte choisie SHALL grandir autour d'un centre fixe, sans déplacer les autres.

Source : `RacingGameCasaEngine/Screens/TrackSelectionScreen.cs`, `RacingGame.Gameplay/ViewModels/RaceTrackSelectionViewModel.cs`, `RacingGame.Gameplay/Race/RaceFrontEndState.cs`

#### Scenario: Choix au clavier ou à la manette

- **WHEN** le joueur appuie sur Droite alors que Expert est choisie
- **THEN** Beginner est choisie et ButtonClick est joué

#### Scenario: Clic sur une carte

- **WHEN** le joueur clique une carte
- **THEN** cette piste est choisie et la course démarre, avec ScreenClick

### Requirement: Highscores

L'écran Highscores SHALL s'ouvrir sur l'onglet Advanced et afficher, pour le niveau choisi, les cinq temps fixes du catalogue du jeu sur un tableau de dix lignes. Une course terminée SHALL laisser ce tableau inchangé.

Source : `RacingGameCasaEngine/Screens/HighscoresScreen.cs`, `RacingGame.Gameplay/ViewModels/RaceHighscoresViewModel.cs`, `RacingGame.Gameplay/Race/RaceFrontEndCatalog.cs`

#### Scenario: Changer de niveau

- **WHEN** le joueur clique un onglet, ou appuie sur Gauche ou Droite
- **THEN** le tableau montre le niveau choisi, avec bouclage au clavier et à la manette, et ButtonClick est joué

#### Scenario: Fermer

- **WHEN** le joueur appuie sur Échap, B ou Back, clique sous le tableau ou clique B BACK
- **THEN** le menu principal s'ouvre avec ScreenBack

### Requirement: Aide

L'écran d'aide SHALL afficher sans défilement les quatre sections du catalogue (Race Controls, Steering, Camera, Race Flow), un titre et deux lignes chacune. Échap, B, Back ou un clic gauche n'importe où SHALL le fermer avec ScreenBack.

Source : `RacingGameCasaEngine/Screens/HelpScreen.cs`, `RacingGameCasaEngine/Content/UI/Screens/Help/Help.xaml`, `RacingGame.Gameplay/Race/RaceFrontEndCatalog.cs`

#### Scenario: Clic d'ouverture

- **WHEN** un clic sur le bouton Help ouvre l'aide
- **THEN** la première mise à jour de l'aide ignore les entrées, et ce clic ne la referme pas

### Requirement: Écran Options

L'écran SHALL permettre de régler le nom du joueur (24 caractères ASCII affichables au plus), la résolution (1280x720, 1920x1080, 2560x1440, 3840x2160 ou Auto, qui garde la taille courante), le mode de conduite, six options à bascule et trois curseurs de 0 à 100. Haut et Bas changent de ligne ; Gauche et Droite changent la résolution ou le mode, ou déplacent un curseur de 10 ; Entrée ou A basculent une option ou le mode ; chaque réglage, sauf le nom, se change aussi au clic.

Source : `RacingGameCasaEngine/Screens/OptionsScreen.cs`, `RacingGame.Gameplay/ViewModels/RaceOptionsViewModel.cs`, `RacingGameCasaEngine/Bootstrap/RacingGameCasaEngineGame.cs`

#### Scenario: Volume modifié

- **WHEN** le joueur déplace le curseur Sound Volume ou Music Volume
- **THEN** le nouveau volume s'applique aussitôt, avant de quitter l'écran

#### Scenario: Résolution modifiée

- **WHEN** le joueur choisit une autre résolution
- **THEN** l'affichage ne change qu'à la sortie de l'écran

### Requirement: Lecture et enregistrement des réglages

Le jeu SHALL lire au démarrage `display-settings.json` (taille, plein écran, VSync) et `front-end-options.json` (nom, options, volumes, sensibilité, mode de conduite) dans `%LOCALAPPDATA%/CasaEngine/RacingGameCasaEngine`. Il SHALL écrire ces deux fichiers uniquement quand le joueur quitte l'écran Options, quelle que soit la façon (Échap, B, Back ou B BACK) ; un chargement de monde réapplique les options sans rien écrire.

Source : `RacingGameCasaEngine/Program.cs`, `RacingGameCasaEngine/Bootstrap/RacingGameCasaEngineGame.cs`, `RacingGameCasaEngine/Persistence/FrontEndOptionsPersistence.cs`, `RacingGameCasaEngine/Screens/OptionsScreen.cs`, `CasaEngine/CasaEngine/Framework/Application/DisplaySettingsPersistence.cs`

#### Scenario: Sortie des options

- **WHEN** le joueur quitte l'écran Options par Échap
- **THEN** les réglages sont appliqués, les deux fichiers sont écrits et le menu principal s'ouvre

#### Scenario: Départ de course sans passer par les options

- **WHEN** le monde d'une course se charge, ou celui du front-end quand le joueur la quitte
- **THEN** les options sont réappliquées et aucun des deux fichiers n'est écrit

#### Scenario: Premier lancement

- **WHEN** les fichiers de réglages n'existent pas
- **THEN** le jeu démarre avec ses valeurs par défaut et ne crée pas ces fichiers

### Requirement: HUD de course

Pendant la course, le HUD SHALL afficher à chaque mise à jour le tour courant (plafonné au nombre de tours), le temps du tour, le meilleur tour de la course, le nom de la piste, les cinq temps de référence de la piste, la vitesse en mph, le rapport et l'aiguille du compte-tours. L'aiguille SHALL combiner à parts égales la vitesse rapportée à la vitesse maximale et l'accélération du compte-tours.

Source : `RacingGameCasaEngine/Screens/RaceHudScreen.cs`, `RacingGame.Gameplay/ViewModels/RaceHudViewModel.cs`, `RacingGameCasaEngine/Content/UI/Screens/RaceHud/RaceHud.xaml`, `RacingGame.Gameplay/Race/RuntimeRaceSession.cs`

#### Scenario: Aucun tour terminé

- **WHEN** aucun tour n'est encore terminé
- **THEN** le meilleur tour affiche `0:00.00` et le tour affiché est 1

### Requirement: Pause de course

Échap, Start ou Back SHALL mettre la course en pause une fois le compte à rebours fini et tant qu'elle n'est pas terminée. La pause SHALL arrêter le chronomètre, couper la conduite et la vibration, et montrer un écran avec la piste, le tour, le temps total, et les boutons Resume et Back to main menu.

Source : `RacingGame.Gameplay/Components/RaceFlowCoordinatorComponent.cs`, `RacingGame.Gameplay/GameFramework/RaceGameMode.cs`, `RacingGameCasaEngine/Bootstrap/RaceRuntimeUiCoordinator.cs`, `RacingGameCasaEngine/Screens/PauseScreen.cs`

#### Scenario: Échap pendant le compte à rebours

- **WHEN** le joueur appuie sur Échap avant la fin du compte à rebours
- **THEN** la course ne passe pas en pause

#### Scenario: Reprise

- **WHEN** la course est en pause et que le joueur appuie de nouveau sur Échap, Start ou Back, ou active Resume
- **THEN** l'écran de pause disparaît et le chronomètre repart

### Requirement: Fin de course

Quand tous les tours sont faits, le HUD SHALL afficher un panneau avec le titre « Victory! You won. », le temps de chaque tour et le rang du meilleur tour parmi les temps de référence. Entrée, Espace, Échap, un clic gauche, ou A, B, X, Back ou Start de la manette SHALL ramener au menu principal.

Source : `RacingGameCasaEngine/Screens/RaceHudScreen.cs`, `RacingGame.Gameplay/ViewModels/RaceHudViewModel.cs`, `RacingGame.Gameplay/GameFramework/RaceGameMode.cs`

#### Scenario: Rang du joueur

- **WHEN** le meilleur tour est plus lent que deux temps de référence et plus rapide que les autres
- **THEN** le panneau affiche le rang 3 avec le même titre de victoire

#### Scenario: Compteurs après l'arrivée

- **WHEN** le panneau de fin est affiché
- **THEN** la vitesse vaut 0, le rapport 1, et le temps courant montre le meilleur tour

### Requirement: Sons des menus

Les sons de menu (Highlight, ScreenClick, ScreenBack, ButtonClick) SHALL être des assets `.sound` du bus `Sfx` joués par le système audio de CasaEngine. Un son absent du catalogue ou impossible à charger SHALL laisser le jeu continuer sans ce son, avec un avertissement dans le journal.

Source : `RacingGameCasaEngine/UI/MenuSounds.cs`, `RacingGameCasaEngine/Content/Audio/`, `RacingGameCasaEngine/Screens/`

#### Scenario: Survol

- **WHEN** la souris entre sur un carré de couleur (sélection de voiture), une carte (sélection de piste), une résolution, un mode, une option ou un curseur (options), un onglet ou une ligne remplie (highscores), ou sur A SELECT ou B BACK là où l'écran les montre
- **THEN** Highlight est joué une fois à l'entrée

#### Scenario: Ouverture des écrans secondaires

- **WHEN** les options, les highscores ou l'aide s'ouvrent
- **THEN** ScreenClick est joué

### Requirement: Les modes d'automatisation sont isolés du joueur

Dans les huit modes d'automatisation (`--smoke-frontend`, `--capture-ui-screens`, `--capture-track-audit`, `--capture-car-profile-audit`, `--capture-car-top-speed-audit`, `--export-track-runtime-scene`, `--capture-reference-views`, `--capture-chase-views`), le jeu SHALL ignorer la souris, le clavier, la manette et le texte saisi, interdire le redimensionnement de la fenêtre par l'utilisateur et garder sa cadence quand la fenêtre est inactive. Il MUST NOT écrire les fichiers de réglages du joueur, et un seul mode SHALL être accepté par lancement.

Source : `RacingGameCasaEngine/Program.cs`, `RacingGameCasaEngine/Bootstrap/RaceLaunchOptions.cs`, `RacingGameCasaEngine/Bootstrap/AutomationPlayerInput.cs`, `RacingGameCasaEngine/Bootstrap/RacingGameCasaEngineGame.cs`, `RacingGameCasaEngine/Bootstrap/RaceFrontEndFlow.cs`, `RacingGameCasaEngine/Screens/OptionsScreen.cs`

#### Scenario: Clic réel pendant une capture

- **WHEN** l'utilisateur clique, dans la fenêtre ou ailleurs, pendant que le panneau de fin est affiché en automatisation
- **THEN** le panneau reste ouvert

#### Scenario: Résolution changée par le contrôle du front-end

- **WHEN** `--smoke-frontend` applique une autre résolution
- **THEN** l'affichage change pour ce lancement et `display-settings.json` et `front-end-options.json` ne sont pas écrits

#### Scenario: Deux modes demandés

- **WHEN** le jeu est lancé avec deux modes d'automatisation
- **THEN** il s'arrête avec une erreur avant de créer le jeu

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
