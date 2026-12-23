# asset-cooking Specification

## Purpose

Décrire ce que font aujourd'hui le cuiseur d'assets `scripts/RgceAssetCooker` et les générateurs de contenu `scripts/generate_rgce_*.py` : ce qui est produit et à partir de quoi, les identifiants, le contrat du catalogue `RacingGameCasaEngine/Content/AssetInfos.json`, la lecture des modèles glTF et de leurs métadonnées d'origine, les mondes et la voiture, les modes de ligne de commande et leurs codes de sortie. Ce document décrit le comportement existant ; il ne décrit pas le chargement de ces assets par le jeu.

## Requirements

### Requirement: Le cuiseur produit les modèles, matériaux et textures à partir des glTF et des recettes

Sans option de mode, le cuiseur SHALL écrire un `Models/<Nom>.staticModel` par fichier `Content/Models/*.gltf`, un `Materials/Models/<Nom>/<Slot>.material` par matériau de modèle, un `Materials/Track/<Rôle>.material` pour chacun des sept rôles de piste (`Road`, `Ground`, `Terrain`, `GuardRail`, `RoadColumn`, `RoadTunnel`, `RoadBack`) et un `Textures/<Nom>.texture` par image utilisée par un matériau cuit ou par le halo du soleil. Chaque maillage cuit SHALL désigner son matériau par l'identifiant de l'asset matériau.

Source : `scripts/RgceAssetCooker/CookPlan.cs`, `scripts/RgceAssetCooker/Cooker.cs`, `scripts/RgceAssetCooker/Program.cs`

#### Scenario: Cuisson d'un modèle

- **WHEN** le cuiseur traite `Content/Models/Banner.gltf`
- **THEN** il produit `Models/Banner.staticModel`, catalogué `StaticModel.Banner`
- **AND** chaque matériau du modèle est catalogué `Material.Banner.<Slot>`

#### Scenario: Deux matériaux de même nom dans un modèle

- **WHEN** deux matériaux d'un même modèle ont le même nom affiché, sans tenir compte de la casse
- **THEN** le second reçoit un suffixe numérique et les deux matériaux ont des fichiers distincts

### Requirement: Les identifiants sont déduits du nom de l'asset

Le cuiseur et les générateurs SHALL calculer les identifiants des entrées qu'ils possèdent par UUID version 5 du nom de l'asset, dans un espace de noms commun (`racinggame-casaengine/ui-assets`). Le même nom donne donc le même identifiant dans les outils C# et Python.

Source : `scripts/RgceAssetCooker/Uuid5.cs`, `scripts/RgceAssetCooker/CookPlan.cs`, `scripts/generate_rgce_content_assets.py`, `scripts/generate_rgce_ui_assets.py`, `scripts/generate_rgce_gamefont.py`

#### Scenario: Référence d'une texture cuite vers son image

- **WHEN** le cuiseur écrit `Textures/<Nom>.texture`
- **THEN** l'asset porte l'identifiant de `Texture.<Nom>`
- **AND** il désigne l'image par l'identifiant de `Image.<Nom>`, celui que le générateur de contenu donne à l'entrée du PNG

### Requirement: Une seconde exécution ne change aucun octet

Le cuiseur SHALL n'écrire que les fichiers dont les octets diffèrent de ceux déjà en place, catalogue compris. À sources identiques, une seconde exécution ne modifie rien ; un asset cuit modifié à la main est en revanche réécrit.

Source : `scripts/RgceAssetCooker/Cooker.cs`, `scripts/RgceAssetCooker/WorldWriter.cs`

#### Scenario: Seconde cuisson

- **WHEN** le cuiseur est relancé sans changement des glTF, des images, des recettes, des assets cuits ni du catalogue
- **THEN** il compte tous ses fichiers comme inchangés et n'écrit ni asset ni catalogue

#### Scenario: Matériau cuit modifié dans l'éditeur

- **WHEN** un `.material` cuit a été modifié et enregistré avec une valeur différente de sa recette, puis que le cuiseur est relancé
- **THEN** le fichier reprend les valeurs de la recette

### Requirement: Le catalogue est modifié en place et garde son format

Le cuiseur et les générateurs SHALL remplacer à leur place les entrées qu'ils possèdent, ajouter les nouvelles à la fin et laisser les autres inchangées, avec un retrait de deux espaces, des fins de ligne CRLF et aucun saut de ligne final. Le cuiseur SHALL refuser un catalogue qu'il ne pourrait pas réécrire à l'identique.

Source : `scripts/RgceAssetCooker/CatalogFile.cs`, `scripts/RgceAssetCooker/Cooker.cs`, `scripts/generate_rgce_content_assets.py`, `scripts/generate_rgce_ui_assets.py`, `scripts/generate_rgce_gamefont.py`

#### Scenario: Catalogue dans un autre format

- **WHEN** `AssetInfos.json` contient une clé inattendue ou une mise en forme différente
- **THEN** le cuiseur s'arrête en erreur avant d'écrire un asset

#### Scenario: Identifiant ou nom en double

- **WHEN** le catalogue mis à jour contiendrait deux entrées de même identifiant ou de même nom
- **THEN** le cuiseur et le générateur de contenu s'arrêtent en erreur sans écrire le catalogue

### Requirement: Les modèles glTF sont lus par le lecteur du moteur

Le cuiseur SHALL lire les glTF par `EditorAssetImportService.ReadStaticModel`, la lecture de l'import de l'éditeur, sans lecteur glTF propre pour la géométrie. Il relit ensuite les `extras` des matériaux (`legacyMaterial`, `legacyEffect`) pour rétablir les couleurs, l'effet et les textures d'origine.

Source : `scripts/RgceAssetCooker/LegacyGltfModelReader.cs`, `CasaEngine/CasaEngine.EditorServices/EditorAssetImportService.cs` (ADR-0050)

#### Scenario: Texture d'origine nommée en .tga

- **WHEN** les métadonnées d'un matériau nomment une texture `.tga` absente et qu'un `.png` de même nom existe au même endroit
- **THEN** le matériau utilise le `.png`

#### Scenario: Matériau sans effet d'origine

- **WHEN** un matériau n'a pas de bloc `legacyEffect`
- **THEN** il reçoit la couleur ambiante 40 et la couleur diffuse 210 (sur 255) du jeu d'origine

### Requirement: Un modèle refusé ou dont la liste de matériaux a un trou arrête la cuisson

Le cuiseur SHALL refuser un modèle que le lecteur du moteur refuse, ou dont la liste de matériaux lus présente un trou, plutôt que de lier un maillage au mauvais matériau. Le plan complet est construit avant toute écriture : un tel refus laisse le contenu intact. Les avertissements et erreurs du moteur sont affichés sur la sortie d'erreur.

Source : `scripts/RgceAssetCooker/LegacyGltfModelReader.cs`, `scripts/RgceAssetCooker/CookPlan.cs`, `scripts/RgceAssetCooker/ConsoleWarningLogger.cs`, `scripts/RgceAssetCooker/Program.cs` (ADR-0050)

#### Scenario: Matériau écarté avant d'autres matériaux

- **WHEN** le lecteur du moteur écarte un matériau qu'aucune primitive n'utilise et garde un matériau d'indice supérieur
- **THEN** la cuisson s'arrête avec une erreur qui nomme le fichier et l'indice du matériau
- **AND** aucun asset ni catalogue n'est écrit

#### Scenario: Fichier refusé par le lecteur

- **WHEN** le lecteur du moteur refuse un glTF
- **THEN** la cuisson s'arrête avec une erreur qui nomme le fichier

### Requirement: La racine des modèles de décor est redressée à la cuisson

Le cuiseur SHALL placer la racine de chaque modèle, sauf `Car` et `CarSelectionPlate`, sous un nœud `<Nom>.LegacyRootCorrection` tourné de pi/2 autour de X.

Source : `scripts/RgceAssetCooker/CookPlan.cs`

#### Scenario: Modèle de décor

- **WHEN** le cuiseur traite `Building.gltf`
- **THEN** la racine du modèle cuit est `Building.LegacyRootCorrection`, et la racine lue en est l'enfant

#### Scenario: Voiture et plateau

- **WHEN** le cuiseur traite `Car.gltf` ou `CarSelectionPlate.gltf`
- **THEN** la racine lue est conservée sans nœud ajouté

### Requirement: Les tangentes du glTF sont conservées

Le cuiseur SHALL écrire les tangentes des maillages dont la primitive glTF en porte, et ne pas en écrire pour les autres. La vérification SHALL comparer leur nombre et leurs valeurs à une nouvelle lecture du glTF.

Source : `scripts/RgceAssetCooker/CookPlan.cs`, `scripts/RgceAssetCooker/Verifier.cs`, `CasaEngine/CasaEngine.EditorServices/Import/RiggedModelToStaticModelConverter.cs`

#### Scenario: Primitive avec tangentes

- **WHEN** une primitive glTF a un attribut `TANGENT`
- **THEN** le maillage cuit porte une tangente par sommet

#### Scenario: Tangentes perdues

- **WHEN** un `.staticModel` cuit n'a plus les tangentes que donne la lecture du glTF
- **THEN** `--verify` signale un écart et sort avec le code 1

### Requirement: Les matériaux cuits sont des lit-pbr tirés des recettes

Le cuiseur SHALL écrire chaque matériau avec la définition `lit-pbr` et les valeurs calculées par `RaceMaterialRecipes`, dont le métal, la rugosité et le vernis viennent de la famille PBR de la surface. Un état de rendu que la recette laisse vide SHALL être écrit avec la valeur par défaut du moteur, et les clés facultatives (émissif texturé, ombre sur l'émissif, ambiante, occlusion) ne sont écrites que si la recette les demande.

Source : `RacingGame.Gameplay/Import/RaceMaterialRecipes.cs`, `RacingGame.Gameplay/Import/RacingGamePbrMaterialMapping.cs`, `scripts/RgceAssetCooker/Cooker.cs` (ADR-0028)

#### Scenario: Famille d'un matériau de décor

- **WHEN** un matériau de décor utilise l'effet `ReflectionSimpleGlass.fx`
- **THEN** il prend la famille du verre des bâtiments
- **AND** sans cet effet, sa famille vient du nom de sa texture diffuse, comparé sans casse ni extension, ou est `Default` si aucune liste ne la nomme

#### Scenario: Peinture de la voiture

- **WHEN** un matériau de la voiture est de la peinture
- **THEN** le matériau cuit a un vernis (`clear_coat`) supérieur à 0
- **AND** `--verify` signale un écart si la règle de peinture du jeu, appliquée aux matériaux cuits, ne redonne pas le rôle de la recette

### Requirement: Le terrain, le sol et une partie du décor portent leur propre ambiante

Le cuiseur SHALL écrire une couleur `ambient_color` et la texture d'occlusion noire `NoEnvironmentLight` pour le terrain, le sol de ville et les matériaux de décor des familles maçonnerie, lampadaire, glissière, industriel mat et `Default`, hors feuilles de palmier. Pour le décor, l'ambiante est celle du matériau d'origine multipliée par un facteur.

Source : `RacingGame.Gameplay/Import/RaceMaterialRecipes.cs`, `scripts/RgceAssetCooker/Cooker.cs` (ADR-0043, Proposed ; ADR-0044, Proposed)

#### Scenario: Matériau de maçonnerie

- **WHEN** le cuiseur traite un matériau de décor de la famille maçonnerie dont l'ambiante d'origine n'est pas nulle, et que l'image `NoEnvironmentLight.png` existe
- **THEN** le matériau cuit contient `ambient_color`, `occlusion_texture` et `occlusion_strength`

#### Scenario: Panneau

- **WHEN** le cuiseur traite un matériau de décor de la famille des panneaux
- **THEN** son ambiante d'origine est écrite en couleur émissive, avec sa texture diffuse comme texture émissive
- **AND** le matériau cuit ne contient pas `ambient_color`

### Requirement: Les textures cuites enveloppent des PNG du dossier Textures

Le cuiseur SHALL ne cuire que des images PNG situées dans `Content/Textures`, avec les mipmaps activés et un seul échantillonneur par image. Les sept images du halo du soleil, qu'aucun matériau ne nomme, SHALL être cuites avec l'échantillonneur `LinearClamp`.

Source : `scripts/RgceAssetCooker/CookPlan.cs`, `scripts/RgceAssetCooker/Cooker.cs`

#### Scenario: Image hors du dossier ou d'un autre format

- **WHEN** une recette nomme une image hors de `Content/Textures` ou qui n'est pas un PNG
- **THEN** la cuisson s'arrête en erreur avant toute écriture

#### Scenario: Image demandée avec deux échantillonneurs

- **WHEN** deux usages d'une même image demandent des échantillonneurs différents
- **THEN** la cuisson s'arrête en erreur en nommant l'image et les deux échantillonneurs

### Requirement: Le profil d'import interprète les métadonnées d'origine

Le profil d'import de RacingGame SHALL marquer en découpe alpha les matériaux des modèles dont le nom commence par `Alpha` et ceux dont le nom de texture diffuse contient `Palm`, `Leave`, `Ast` ou `plants`, et marquer comme réfléchissants ceux qui utilisent l'effet `ReflectionSimpleGlass.fx`. Ces règles propres au jeu vivent côté jeu, pas dans le moteur.

Source : `RacingGame.Gameplay/Import/RacingGameLegacyMaterialImportProfile.cs`, `scripts/RgceAssetCooker/LegacyGltfModelReader.cs`

#### Scenario: Feuilles de palmier

- **WHEN** `AlphaPalm.gltf` est lu avec le profil
- **THEN** le matériau des feuilles est en découpe alpha et passe dans la file de rendu `AlphaTest`
- **AND** le même modèle lu sans le profil n'a pas cette marque

#### Scenario: Panneau sans ambiante renforcée

- **WHEN** `Sign.gltf` est lu avec le profil
- **THEN** son matériau n'est marqué ni réfléchissant ni à ambiante renforcée

### Requirement: --worlds écrit les mondes et la voiture depuis les constructeurs du jeu

Avec `--worlds`, le cuiseur SHALL écrire `Worlds/FrontEnd.world`, `Worlds/Race/TrackBeginner.world`, `TrackAdvanced.world`, `TrackExpert.world`, `Worlds/CarSelection.world` et `Entities/PlayerCar.entity` à partir de `RaceWorldTemplates` et de `RaceCarEntityFactory`, avec des identifiants déterministes et sans toucher au catalogue. Avec `--worlds --verify`, il SHALL comparer ces six fichiers aux constructeurs et à leurs entrées de catalogue sans rien écrire, et sortir avec le code 1 en cas d'écart.

Source : `scripts/RgceAssetCooker/WorldWriter.cs`, `scripts/RgceAssetCooker/WorldVerifier.cs`, `scripts/RgceAssetCooker/Program.cs`, `RacingGame.Gameplay/Race/RaceWorldTemplates.cs`, `RacingGame.Gameplay/Entities/RaceCarEntityFactory.cs` (ADR-0042, Proposed)

#### Scenario: Monde retouché dans l'éditeur

- **WHEN** un des cinq mondes a été modifié dans l'éditeur, puis que `--worlds` est lancé
- **THEN** le fichier est réécrit à partir des constructeurs du jeu

#### Scenario: Entités de même nom

- **WHEN** les constructeurs donnent deux entités de même nom dans un monde, ou une entité qui a des entités enfants
- **THEN** l'outil s'arrête en erreur sans écrire de fichier dans le contenu

#### Scenario: Constructeurs modifiés sans recuisson

- **WHEN** `RaceWorldTemplates` change la position d'une entité et que les mondes ne sont pas recuits
- **THEN** `--worlds --verify` liste l'écart et sort avec le code 1

#### Scenario: Nombre d'entités changé

- **WHEN** les constructeurs donnent un nouveau nombre d'entités pour un monde et que ce monde est recuit
- **THEN** la vérification signale un écart tant que le nombre attendu, inscrit dans `WorldVerifier.cs`, n'est pas mis à jour

### Requirement: --check et --verify contrôlent la cuisson sans écrire

`--check` SHALL lister les assets prévus sans fichier ou sans entrée de catalogue, ainsi que les fichiers cuits hors du plan. `--verify` SHALL comparer chaque fichier cuit à une nouvelle lecture des glTF et des recettes, et contrôler le catalogue. Les deux SHALL sortir avec le code 0 sans écart et 1 sinon ; une cuisson normale se termine par la même vérification et rend son code.

Source : `scripts/RgceAssetCooker/Program.cs`, `scripts/RgceAssetCooker/Verifier.cs`

#### Scenario: Modèle ajouté sans cuisson

- **WHEN** un nouveau glTF est posé dans `Content/Models` sans être cuit
- **THEN** `--check` le liste et sort avec le code 1

#### Scenario: Fichier catalogué absent

- **WHEN** une entrée quelconque du catalogue nomme un fichier absent
- **THEN** `--verify` signale un écart et sort avec le code 1

#### Scenario: Fichier cuit hors du plan

- **WHEN** un `.material` présent sous `Content/Materials` ne correspond à aucun matériau prévu
- **THEN** `--check` le signale et sort avec le code 1
- **AND** une cuisson normale affiche un avertissement sans supprimer le fichier

### Requirement: --verify-legacy-import-profile contrôle des modèles représentatifs

Avec `--verify-legacy-import-profile`, le cuiseur SHALL lire huit modèles représentatifs (`Building`, `Sign`, `StartLight`, `AlphaPalm`, `Banner`, `Hotel02`, `Car`, `Windmill`) et contrôler leurs marques d'import et leurs familles PBR, sans rien écrire. Il sort avec le code 0 si tout est conforme, 1 sinon, erreur de lecture comprise.

Source : `scripts/RgceAssetCooker/LegacyImportProfileVerifier.cs`, `scripts/RgceAssetCooker/Program.cs` (ADR-0050)

#### Scenario: Famille changée

- **WHEN** la texture de `Building.gltf` ne donne plus la famille maçonnerie
- **THEN** l'échec est écrit sur la sortie d'erreur et le code de sortie est 1

### Requirement: Une ligne de commande incorrecte sort avec le code 2

Le cuiseur SHALL sortir avec le code 2, sans rien écrire, pour une option inconnue, des modes incompatibles ou un dossier de contenu introuvable. Sans `--content`, il SHALL utiliser `RacingGameCasaEngine/Content` du dépôt qui contient l'exécutable, sauf avec `--roundtrip` et `--roundtrip-controls`, qui exigent l'option.

Source : `scripts/RgceAssetCooker/Program.cs`

#### Scenario: Modes incompatibles

- **WHEN** l'utilisateur combine `--check` et `--verify`, `--worlds` et `--check`, ou `--verify-legacy-import-profile` et un autre mode
- **THEN** l'outil l'indique sur la sortie d'erreur et sort avec le code 2

#### Scenario: Aide

- **WHEN** l'utilisateur passe `--help` ou `-h`
- **THEN** l'outil affiche son mode d'emploi et sort avec le code 0

### Requirement: --roundtrip mesure la réécriture sans perte sur une copie du contenu

Avec `--roundtrip`, le cuiseur SHALL charger et réécrire deux fois chaque asset éditable du catalogue, comparer le résultat à la source et lire l'en-tête des assets d'aperçu. Il SHALL exiger `--content`, n'écrire que dans le dossier de sortie, refuser une sortie située dans ce contenu ou dans celui du dépôt, et sortir avec le code 1 si un asset échoue. `--roundtrip-controls` SHALL vérifier par cinq altérations volontaires que les contrôles détectent les défauts.

Source : `scripts/RgceAssetCooker/RoundTripChecker.cs`, `scripts/RgceAssetCooker/Program.cs`

#### Scenario: Clé perdue

- **WHEN** l'écriture d'un asset perd une clé présente dans la source
- **THEN** l'asset échoue sous le nom `key lost` et le code de sortie est 1

#### Scenario: Clé ajoutée

- **WHEN** l'écriture ajoute une clé absente de la source
- **THEN** la clé est listée dans le rapport sans faire échouer l'asset

#### Scenario: Contenu non précisé ou sortie dans le contenu

- **WHEN** `--content` manque, ou que `--out` désigne un dossier situé dans le contenu
- **THEN** l'outil refuse de lancer le contrôle et sort avec le code 2

### Requirement: Les générateurs cataloguent le contenu que le cuiseur ne possède pas

`generate_rgce_content_assets.py` SHALL porter 22 sons d'origine et cataloguer les images, cartes cubiques, données, sources glTF, mondes et entités ; `generate_rgce_ui_assets.py` SHALL produire les textures et sprites `Ui.*` ; `generate_rgce_gamefont.py` SHALL produire la police `GameFont`. Le générateur de contenu SHALL laisser intactes les entrées du cuiseur et refuser un monde ou une entité dont l'identifiant diffère de celui de son entrée.

Source : `scripts/generate_rgce_content_assets.py`, `scripts/generate_rgce_ui_assets.py`, `scripts/generate_rgce_gamefont.py`

#### Scenario: Fichier non catalogué

- **WHEN** `generate_rgce_content_assets.py --check` trouve dans `Content` un fichier qu'aucune entrée ne nomme, hors fichiers de projet, `.casaeditor/`, `.design.json`, `.xaml` et `.bin`
- **THEN** il le liste, n'écrit rien et sort avec le code 1

#### Scenario: Identifiant de monde différent

- **WHEN** un monde que le générateur possède porte un `id` différent de celui de son entrée
- **THEN** le générateur s'arrête en erreur sans écrire le catalogue
