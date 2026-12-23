# race-rendering Specification

## Purpose

Décrire comment un monde de course est rendu aujourd'hui : chaîne de couleur, lumière, ombre, ambiance, ciel, soleil et matériaux PBR de la piste, du décor et de la voiture. La production des fichiers cuits (mondes, matériaux, textures) relève de `asset-cooking`, la caméra de `race-camera`.

## Requirements

### Requirement: Le monde de course est rendu en HDR linéaire

Le monde de course SHALL être rendu en `LinearHdr`, avec la courbe de tons `AcesApprox`, une exposition de 0,9 et l'anticrénelage FXAA, sans bloom ni SSAO. L'option `--color-pipeline legacy` SHALL remettre la chaîne de couleur aux valeurs par défaut du moteur.

Source : `RacingGame.Gameplay/Race/RaceWorldTemplates.cs`, `RacingGameCasaEngine/Content/Worlds/Race/*.world`, `RacingGameCasaEngine/Program.cs`, `RacingGameCasaEngine/Bootstrap/RacingGameCasaEngineGame.cs`, `CasaEngine/CasaEngine/Framework/Rendering/RenderPipeline.cs` (ADR-0018, ADR-0032)

#### Scenario: Lancement sans option de couleur

- **WHEN** le jeu est lancé sans `--color-pipeline` et charge une course
- **THEN** la scène passe par la courbe ACES à l'exposition 0,9
- **AND** l'interface, composée ensuite, ne la subit pas

#### Scenario: Mode legacy

- **WHEN** le jeu est lancé avec `--color-pipeline legacy` et charge une course
- **THEN** le monde est rendu par la chaîne `Legacy` du moteur, sans courbe de tons, avec les mêmes matériaux et la même lumière

#### Scenario: Valeur inconnue

- **WHEN** l'option reçoit une autre valeur que `legacy` ou `linear`
- **THEN** le lancement échoue avec un message qui nomme la valeur reçue

### Requirement: Une seule lumière directionnelle éclaire la course

Le monde de course SHALL avoir pour seule lumière `Light.Key`, directionnelle et blanche, d'intensité pi, dont les rayons suivent la direction normalisée de (-8500, -15000, -7250) dans les axes du jeu.

Source : `RacingGame.Gameplay/Race/RaceWorldTemplates.cs`, `RacingGameCasaEngine/Content/Worlds/Race/*.world` (ADR-0018)

#### Scenario: Même éclairage sur les trois pistes

- **WHEN** l'une des pistes Beginner, Advanced ou Expert est chargée
- **THEN** le monde contient une seule lumière, avec cette direction, cette couleur et cette intensité

### Requirement: L'option Shadows commande toutes les ombres portées de la course

Au chargement d'un monde de course, le jeu SHALL appliquer l'option Shadows du joueur à la fois aux ombres du monde et à la projection d'ombre de `Light.Key`. Le fichier du monde porte les ombres activées.

Source : `RacingGameCasaEngine/Bootstrap/RacingGameCasaEngineGame.cs`, `RacingGame.Gameplay/Race/RaceFrontEndState.cs`, `RacingGameCasaEngine/Content/Worlds/Race/*.world`

#### Scenario: Ombres désactivées

- **WHEN** l'option Shadows est désactivée et qu'une course est chargée
- **THEN** les ombres du monde sont désactivées et `Light.Key` ne projette pas d'ombre

### Requirement: L'ombre est projetée en perspective devant la voiture

L'ombre de la course SHALL être projetée en perspective depuis une lumière virtuelle placée à 129,25 m du point visé, sur une zone de 83,4372 m sur 129,25 m à cette distance. Le point visé SHALL suivre à chaque mise à jour la voiture du joueur, à 129,25 / 6 m devant elle.

Source : `RacingGame.Gameplay/Race/RaceWorldTemplates.cs`, `RacingGame.Gameplay/Components/RaceShadowFocusComponent.cs`, `CasaEngine/CasaEngine/Framework/Rendering/Draw/ShadowPass.cs` (ADR-0046, Proposed)

#### Scenario: La voiture avance

- **WHEN** la voiture du joueur se déplace ou tourne
- **THEN** la zone ombrée est visée environ 21,5 m devant elle, dans sa direction visuelle

#### Scenario: Monde sans voiture

- **WHEN** le monde de course ne contient pas la voiture du joueur et qu'aucun point n'est imposé
- **THEN** la zone ombrée est visée sur la position de la caméra

### Requirement: Les bords d'ombre sont adoucis et l'ombre s'efface en limite de zone

L'ombre SHALL être filtrée par 64 lectures sur un rayon de 3 texels d'une carte de 2048 texels, avec un biais de 0,002 de la profondeur couverte et sans biais de normale. Elle SHALL s'effacer sur le dernier cinquième de la demi-étendue de la zone, dans les deux axes, soit 8,34 m dans la largeur au point visé.

Source : `RacingGame.Gameplay/Race/RaceWorldTemplates.cs`, `RacingGameCasaEngine/Content/Worlds/Race/*.world`, `CasaEngine/CasaEngine/Framework/Rendering/Shaders/ForwardLightBinder.cs`, `CasaEngine/CasaEngine/Content/Shaders/Lighting.fxh` (ADR-0035 ; ADR-0046, Proposed)

#### Scenario: Réglages chargés avec le monde

- **WHEN** un monde de course est chargé
- **THEN** ses ombres portent 64 lectures, un rayon de 3, une carte de 2048 et une bande de fondu de 8,34

### Requirement: L'ombre teinte la couleur éclairée au lieu de couper le soleil

L'ombre SHALL multiplier la couleur du pixel, ambiance comprise, par la couleur d'ombre (0,38, 0,3952, 0,4104), une couleur d'affichage décodée (puissance 2,2) avant le produit en HDR linéaire. La part émissive d'un matériau SHALL y échapper, sauf si le matériau demande qu'elle reçoive l'ombre.

Source : `RacingGame.Gameplay/Race/RaceWorldTemplates.cs`, `CasaEngine/CasaEngine/Framework/Rendering/Shaders/ForwardLightBinder.cs`, `CasaEngine/CasaEngine/Content/Shaders/LitPbr.fx`, `CasaEngine/CasaEngine/Content/Shaders/Lighting.fxh` (ADR-0036)

#### Scenario: Terrain à l'ombre

- **WHEN** un point du terrain est entièrement à l'ombre
- **THEN** sa couleur, lumière directe et ambiance propre comprises, est multipliée par la couleur d'ombre décodée avant la courbe de tons
- **AND** il n'est pas noir

### Requirement: Chaque élément de la piste et du décor a son rôle dans l'ombre

La route, les rails des glissières et les tunnels SHALL projeter et recevoir l'ombre ; le terrain et le sol de la ville SHALL la recevoir sans en projeter ; le dessous de la route, les colonnes générées et les poteaux des glissières SHALL ne faire ni l'un ni l'autre. Un objet de décor SHALL ne projeter et ne recevoir l'ombre que s'il est marqué proche de la piste, ce que les éoliennes, les hôtels, les immeubles `Building*` et `Casino01` sont toujours ; les bannières, les panneaux et les modèles `Alpha*` SHALL ne jamais la recevoir.

Source : `RacingGame.Gameplay/Track/LegacyTrackSceneFactory.cs`, `RacingGame.Gameplay/Track/LegacyTrackSceneFactory.Terrain.cs`, `RacingGame.Gameplay/Track/LegacyTrackSceneFactory.CityGround.cs`, `RacingGame.Gameplay/Track/LegacyTrackSceneFactory.GuardRails.cs`, `RacingGame.Gameplay/Track/RaceTrackLayout.cs`, `RacingGame.Gameplay/Track/LegacyLandscapePlacer.cs`, `CasaEngine/CasaEngine/Framework/Materials/Runtime/LitPbrMaterial.cs`, `CasaEngine/CasaEngine/Framework/Rendering/Draw/ShadowPass.cs` (ADR-0029)

#### Scenario: Bannière proche de la piste

- **WHEN** une bannière est placée comme objet proche de la piste
- **THEN** elle projette une ombre et n'en reçoit pas

#### Scenario: Palmier au feuillage découpé

- **WHEN** un palmier proche de la piste projette son ombre
- **THEN** l'ombre suit la découpe alpha de sa texture

### Requirement: L'ambiance et les reflets du monde viennent du cube du ciel

L'environnement de la course SHALL tirer du cube `Texture.SkyCubeMap` l'ambiance diffuse et les reflets des matériaux, avec une couleur ambiante de 0,05 et des intensités ambiante et spéculaire de 1. Un matériau muni d'une occlusion noire à pleine force SHALL ne rien en recevoir, tout en gardant la lumière directe et son ambiance propre.

Source : `RacingGame.Gameplay/Race/RaceWorldTemplates.cs`, `RacingGameCasaEngine/Bootstrap/RacingGameCasaEngineGame.cs`, `CasaEngine/CasaEngine/Content/Shaders/LitPbr.fx` (ADR-0018, ADR-0031)

#### Scenario: Chrome de la voiture

- **WHEN** le chrome de la voiture, sans texture d'occlusion, est rendu en course
- **THEN** il reflète le cube du ciel

### Requirement: Le terrain et le sol de la ville ont une ambiance plate propre

Le terrain SHALL porter une ambiance plate de 0,42 et le sol de la ville une ambiance de 32/255, multipliées par leur couleur de base. Ils SHALL NOT recevoir la lumière du ciel.

Source : `RacingGame.Gameplay/Import/RaceMaterialRecipes.cs`, `RacingGameCasaEngine/Content/Materials/Track/Terrain.material`, `RacingGameCasaEngine/Content/Materials/Track/Ground.material` (ADR-0043, Proposed ; ADR-0044, Proposed)

#### Scenario: Pente opposée au soleil

- **WHEN** une pente du terrain tourne le dos au soleil
- **THEN** elle montre sa texture éclairée par la seule ambiance du matériau, sans teinte venue du ciel

### Requirement: Le décor porte l'ambiance de son modèle d'origine

Les matériaux de décor des familles `Masonry`, `LampPost`, `GuardRail`, `MatteIndustrial` et `Default` SHALL porter l'ambiance importée de leur modèle multipliée par 1,45 et ne pas recevoir la lumière du ciel. Les feuilles de palmier, les panneaux, les vitres des bâtiments et les plantes de `Hotel01` SHALL rester sans ambiance propre et garder la lumière du ciel.

Source : `RacingGame.Gameplay/Import/RaceMaterialRecipes.cs`, `RacingGameCasaEngine/Content/Materials/Models` (ADR-0044, Proposed)

#### Scenario: Façade opposée au soleil

- **WHEN** la façade d'un immeuble de la famille `Masonry` tourne le dos au soleil
- **THEN** elle est éclairée par l'ambiance de son matériau, et non par le ciel

#### Scenario: Feuille de palmier

- **WHEN** une feuille utilise la texture `PalmLeave` ou `PalmLeave2`
- **THEN** son matériau n'a ni ambiance propre ni texture d'occlusion

### Requirement: Le ciel est un cube dessiné derrière la scène

Le jeu SHALL dessiner le cube de ciel nommé par le monde avant la scène, centré sur la caméra, teinté par (232, 232, 232), et le faire passer par la même courbe de tons que la scène. Si ce cube manque ou ne se charge pas, le jeu SHALL écrire un avertissement et utiliser un ciel procédural, pour le fond comme pour les reflets.

Source : `RacingGameCasaEngine/Bootstrap/RacingGameCasaEngineGame.cs`, `RacingGameCasaEngine/Bootstrap/LegacySkyCubeViewPipeline.cs`, `RacingGame.Gameplay/Race/RaceSkySystem.cs` (ADR-0018)

#### Scenario: La caméra avance

- **WHEN** la caméra se déplace sans tourner
- **THEN** le ciel ne bouge pas à l'écran

#### Scenario: Cube de ciel absent

- **WHEN** l'asset de ciel du monde n'est pas au catalogue ou son fichier est introuvable
- **THEN** la course se charge avec le ciel procédural et un avertissement est journalisé

### Requirement: Le soleil porte un halo d'objectif attaché à la caméra

Chaque monde de course SHALL contenir une entité `Sun`, placée à la position de la caméra plus (2500, 15000, 22500), dessinée en 17 éléments additifs, après la courbe de tons en HDR linéaire et avant l'interface. Le disque et la lueur SHALL garder une intensité de 0,75 ; les autres éléments SHALL avoir une intensité de 0,5625 et s'atténuer quand le soleil s'éloigne du centre de la vue.

Source : `RacingGame.Gameplay/Race/RaceWorldTemplates.cs`, `RacingGameCasaEngine/Content/Worlds/Race/*.world`, `CasaEngine/CasaEngine/Framework/Rendering/LensFlareLayout.cs`, `CasaEngine/CasaEngine/Framework/Application/Components/LensFlareRendererComponent.cs` (ADR-0048, Proposed)

#### Scenario: Soleil loin du centre de la vue

- **WHEN** le soleil dégagé est visible à plus de 1/1,75 de la hauteur de la vue depuis son centre, sur l'axe horizontal ou vertical
- **THEN** les reflets et les traînées s'atténuent, et non le disque ni la lueur

### Requirement: Le halo est masqué par la géométrie, sans coupure propre aux tunnels

Le halo SHALL être multiplié par la part visible d'un petit carré testé en profondeur à la position du soleil, avec un fondu de 6,3 par seconde. Il SHALL NOT dépendre d'une détection de la voiture dans un tunnel.

Source : `RacingGame.Gameplay/Race/RaceWorldTemplates.cs`, `CasaEngine/CasaEngine/Framework/Application/Components/LensFlareRendererComponent.cs`, `CasaEngine/CasaEngine/Framework/Rendering/LensFlareOcclusion.cs` (ADR-0049, Proposed)

#### Scenario: Soleil caché par un toit ou par le décor

- **WHEN** le toit d'un tunnel ou un objet du décor cache entièrement le soleil
- **THEN** tout le halo, disque compris, s'éteint en fondu

#### Scenario: Première image

- **WHEN** aucune mesure de visibilité n'a encore été lue
- **THEN** le halo n'est pas dessiné

### Requirement: Les matériaux sont PBR et opaques, définis par famille

Tous les matériaux cuits de la piste, du décor et de la voiture SHALL utiliser `lit-pbr`, avec une couleur de base d'alpha 255, dans la file `Opaque` ou `AlphaTest`, jamais transparente. Leur métal, leur rugosité et leur vernis SHALL venir de leur famille, choisie pour le décor par l'effet de verre d'origine puis par le nom de la texture, `Default` (0 / 0,8) sinon.

Source : `RacingGame.Gameplay/Import/RacingGamePbrMaterialMapping.cs`, `RacingGame.Gameplay/Import/RaceMaterialRecipes.cs`, `RacingGameCasaEngine/Content/Materials` (ADR-0018, ADR-0028)

#### Scenario: Vitre d'un bâtiment

- **WHEN** un matériau de décor utilise l'effet d'origine `ReflectionSimpleGlass.fx`
- **THEN** il est un métal opaque lisse (métal 1, rugosité 0,05) qui reflète le ciel

#### Scenario: Texture inconnue

- **WHEN** la texture d'un matériau de décor sans effet de verre ne figure dans aucune liste
- **THEN** le matériau est de la famille `Default`

### Requirement: La route brille au soleil sans refléter le ciel

Le dessus de la route SHALL avoir une rugosité de 0,30 et ne recevoir aucune lumière du ciel, ni ambiance ni reflet. Le dessous, les colonnes et les tunnels SHALL garder une rugosité de 0,85.

Source : `RacingGame.Gameplay/Import/RaceMaterialRecipes.cs`, `RacingGame.Gameplay/Import/RacingGamePbrMaterialMapping.cs`, `RacingGameCasaEngine/Content/Materials/Track/Road.material` (ADR-0034)

#### Scenario: Route face au soleil

- **WHEN** la caméra regarde la route éclairée dans l'axe du reflet du soleil
- **THEN** la route montre l'éclat du soleil et aucun reflet du ciel

### Requirement: Les tunnels et les panneaux s'éclairent par leur propre texture

Le tunnel SHALL émettre sa texture au niveau 0,6, cette émission recevant l'ombre, et SHALL être visible de l'intérieur comme de l'extérieur, sans lumière ajoutée. Un panneau ou une bannière de la famille `Signage` SHALL émettre sa texture multipliée par l'ambiance importée de son modèle, sans que l'ombre l'atténue.

Source : `RacingGame.Gameplay/Import/RaceMaterialRecipes.cs`, `RacingGameCasaEngine/Content/Materials/Track/RoadTunnel.material`, `CasaEngine/CasaEngine/Content/Shaders/LitPbr.fx` (ADR-0030, ADR-0033)

#### Scenario: Paroi de tunnel à l'ombre

- **WHEN** une paroi de tunnel est entièrement à l'ombre
- **THEN** elle reste visible par son émission, multipliée par la couleur d'ombre

#### Scenario: Panneau opposé au soleil

- **WHEN** la face visible d'un panneau tourne le dos au soleil
- **THEN** elle garde l'émission de sa texture, ombre ou non

### Requirement: Les vitres et le feuillage gardent leurs couleurs calées sur l'original

Les vitres de `Hotel02` (`fenster`) et de `Casino01` (`39`) SHALL avoir une base grise de 224, et celles de `Hotel01` (`39`) et de `Hotel02` SHALL ne pas recevoir l'ombre. Les feuilles de palmier SHALL avoir un seuil alpha de 0,5 et une base grise de 170, ou de 220 pour le petit palmier (`PalmLeave2`).

Source : `RacingGame.Gameplay/Import/RaceMaterialRecipes.cs`, `RacingGameCasaEngine/Content/Materials/Models` (ADR-0037, ADR-0038, ADR-0040)

#### Scenario: Vitre de Hotel02 dans une zone d'ombre

- **WHEN** l'ombre d'un autre bâtiment tombe sur les vitres `fenster` de `Hotel02`
- **THEN** elles ne sont pas assombries

### Requirement: La voiture est peinte à la couleur choisie, vitres exclues

La peinture SHALL mélanger la texture de la voiture vers la couleur choisie selon l'alpha de cette texture, sur les seuls matériaux dotés d'un vernis. Les vitres SHALL être un miroir opaque (métal 1, rugosité 0,05) de base (255, 174, 148), quelle que soit la couleur choisie ; la peinture SHALL NOT modifier les assets partagés.

Source : `RacingGame.Gameplay/Components/LegacyCarVisualFactory.cs`, `RacingGame.Gameplay/Import/RaceMaterialRecipes.cs`, `RacingGameCasaEngine/Content/Materials/Models/Car` (ADR-0028, ADR-0039)

#### Scenario: Changement de couleur

- **WHEN** le joueur choisit une autre couleur de voiture et lance une course
- **THEN** la carrosserie prend cette couleur là où l'alpha de la texture le demande
- **AND** les chromes, les pneus et les vitres gardent leur aspect
