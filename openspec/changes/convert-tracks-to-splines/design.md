# Design

## Context

Motivation et périmètre : voir `proposal.md`. Chemins relatifs à `RacingGame.Gameplay/`, sauf indication.

**Calcul de la route**

- `RaceTrackLayout.Compute` (`Track/RaceTrackLayout.cs:166-264`) produit tout : route, glissières, poteaux, colonnes, plages, checkpoints, départ, profil physique, décors.
- La courbe utilise `Vector3.CatmullRom` de MonoGame (`:475`), avec `(int)(40 * (d / 100))` pas par segment, au moins un.
- Les points sont relevés au-dessus du terrain (`:490-528`) et des boucles sont insérées (`:530-586`). La ligne de la route n'est donc pas la courbe brute.
- Deux normalisations portent sur une copie et n'ont aucun effet : `points[index].Right.Normalize()` (`:692`) et `preUpVectors[0].Normalize()` (`:613`). Une branche de la jonction des largeurs est morte (`:718-720`). Les « corriger » changerait les pistes.
- Les repères de tunnel, palmiers et lanternes sont des positions libres, associées à la route à moins de 25 unités et consommées dans l'ordre (`:931-991`).
- L'ordre d'ajout est : objets neutres, poteaux gauches, poteaux droits, colonnes, puis décors tirés au sort. Les décors tirés au sort sont une suite finale : le reste ne dépend pas de la graine.
- Les trois `.Track` contiennent 782 lignes avec une valeur `-0`. Le signe du zéro doit survivre.

| Piste | Points | Largeurs | Repères | Objets neutres | Décors | Entités du monde |
|---|---|---|---|---|---|---|
| Beginner | 18 | 4 | 8 | 58 | 649 | 662 |
| Advanced | 41 | 5 | 12 | 44 | 904 | 917 |
| Expert | 89 | 6 | 35 | 72 | 1745 | 1758 |

**Mondes**

- Générateurs en `TickPolicy.Never` dans les mondes de course (`Track/LegacyTrackSceneFactory.cs:85`). Seul `Worlds/Test/TrackBeginnerGenerators.world` les met à jour à chaque image.
- `RaceStartLight.cs:63-74` cherche le feu par le préfixe `Track.Scenery.StartLight.` et `RaceFlowCoordinatorComponent.cs:80-96` les checkpoints par `Checkpoint.`. Ces noms doivent rester.
- Les propriétés enregistrées d'un composant sont des valeurs simples, sans liste (`CasaEngine/…/SerializedProperties.cs:43-47`).

**Moteur**

- Une donnée `.typeddata` exige un schéma inscrit auprès du gestionnaire de contenu ; une seconde inscription lève une exception (`CasaEngine/CasaEngine/Framework/Assets/Data/TypedDataSchemaRegistry.cs:17-25`). Un nombre sans point ni exposant est lu comme un entier (`:141-148`) : `-0` y perd son signe. E2 le corrige (tâche 1.6).
- `StaticModelMesh.SetData` n'a pas besoin de carte graphique, et `GetTangentVertices()` est public (`CasaEngine/…/Rendering/Models/StaticModelMesh.cs:78-81`).

**Non vérifié** : rien n'a été compilé ni lancé pour ce plan. Les temps de calcul sont inconnus. L'égalité au bit près de `sin` et `cos` entre deux machines est inconnue. Les plans des autres changements ont été lus pendant leur rédaction ; ils peuvent encore bouger.

## Goals / Non-Goals

**Goals:**

- Prouver à chaque tâche que les trois pistes n'ont pas changé d'un bit.
- Qu'un point déplacé dans l'éditeur change la route pendant le geste, puis tout le reste au relâchement.
- Ne jamais perdre une retouche faite à la main.
- Avancer sans attendre le moteur partout où c'est possible : lots A et B, et la tâche 6.1.

**Non-Goals:**

- Rendre le calcul de la route générique ou plus propre.
- Modifier une piste pendant Play.
- Relier les repères à la route : ils restent des positions libres, comme dans l'original.

## Decisions

**1. Une empreinte exacte, figée avant tout le reste.**

`scripts/TrackFingerprint/` est un programme console. Il calcule chaque piste sans fenêtre et hache les bits de chaque `float` (`SingleToInt32Bits`), ce qui distingue `0`, `-0` et les NaN.

| Groupe | Contenu |
|---|---|
| Entrées | points bruts, largeurs, repères, objets neutres |
| Étapes | points après relèvement du terrain, puis après insertion des boucles |
| Route | tous les champs de chaque point |
| Bords | glissières, poteaux, colonnes et leurs segments |
| Plages | toutes les plages de repères, tunnels |
| Course | origine, départ, checkpoints |
| Physique | points du profil, puis échantillons sur une grille d'écarts et de hauteurs, avec et sans indice de départ |
| Décors | objets placés, dans l'ordre, et leur transformation décomposée |
| Maillages | sommets, tangentes, indices, matériaux et ombres de la route, du dessous, des tunnels, des glissières, des colonnes, du terrain et du sol de ville |
| Mondes | noms et transformations des entités de `RaceWorldTemplates` |

- La référence est versionnée : `scripts/TrackFingerprint/reference/Track<Nom>.fingerprint.json`. `artifacts/` est ignoré par git et ne convient pas. Chaque groupe porte un nombre, un SHA-256 et des empreintes par bloc, pour situer le premier écart.
- Les étapes internes sont lues par réflexion : le code du jeu ne change pas au moment du gel. Une étape introuvable est une erreur, jamais un groupe sauté.
- L'outil contrôle par réflexion que chaque propriété publique de `RaceTrackLayout` appartient à un groupe.
- `--self-test` change un bit dans chaque groupe, puis un point d'entrée d'un seul ULP : chaque cas doit échouer en nommant le bon groupe.
- Re-figer demande une option explicite, le nom d'une piste et celui d'un groupe.
- G1 ferme le profil physique à la ligne de départ (sa tâche 5.1). C'est un changement voulu : seul le groupe « Physique » est alors re-figé, une fois, avant toute tâche qui touche le calcul. L'outil n'attend pas G1 ; tous les autres groupes sont figés tout de suite.

Deux contrôles sont distincts. Le contrôle **source** convertit en mémoire les `.Track` de `RacingGameOriginal/` et doit toujours donner la référence. Le contrôle **contenu** lit les pistes livrées. Il donne la même référence jusqu'au jour où l'auteur modifie une piste ; il a alors sa propre référence, re-figée avec son accord.

Écarté : comparer les exports existants. Ils arrondissent, omettent les tangentes et demandent de lancer le jeu.

**2. Le calcul reçoit une entrée neutre, sans E1.**

Le calcul prend une description immuable de la piste : nom, points, largeurs, repères, objets neutres, réglages, origine. Le lecteur `.Track` la remplit d'abord, le lecteur de courbe ensuite. Le remplacement devient un changement d'une ligne, et le travail commence avant E1. Le corps du calcul n'est pas réécrit.

**3. Points bruts dans la courbe, exacts et réversibles (ADR-0054).**

- La courbe est fermée, en mode Catmull-Rom. Elle garde les points en axes du moteur : `(x, z, -y)`, une permutation avec un changement de signe, sans arrondi (`Track/RaceTrackSpace.cs:21-24`). L'origine n'est pas soustraite, car une soustraction arrondirait.
- Le calcul refait la conversion inverse et appelle lui-même `Vector3.CatmullRom`. Il n'utilise pas les positions évaluées par E1.
- Les largeurs et les repères deviennent des marqueurs nommés de E1, prévus pour ce besoin : une position libre et une valeur, dans l'ordre. Ils ne deviennent ni canal ni plage : l'original les associe à la route par la distance, et une valeur par point donnerait une autre route.

Écarté : convertir en canaux et en plages. Ce serait plus lisible, mais ne serait pas identique au bit près.

**4. Une donnée de jeu par piste, avec l'identifiant actuel (ADR-0054).**

- `Tracks/Track<Nom>.typeddata` reprend le nom et l'identifiant de l'entrée actuelle (`TrackBeginnerData`, etc.). Les mondes gardent leur `track_asset_id`.
- Elle contient : identifiant de la courbe, carte de hauteurs, nom de piste, origine, objets neutres (nom et 16 nombres), graine, écarts (poteaux, colonnes, palmiers et lanternes, bannières, panneaux), fractions et tailles des checkpoints.
- Les constantes propres au calcul (lissage, seuils) restent dans le code : ce sont les bizarreries à préserver, pas des réglages.
- Le schéma s'ajoute à la fonction unique d'inscription de `RacingGame.Gameplay`, créée par la tâche 2.1 de `run-the-game-from-the-editor`. Dans l'éditeur et le lanceur, le plugin l'appelle par `PluginContext.Assets` (E2), qui retire les schémas au rechargement. L'exécutable, le cuiseur et les outils l'appellent directement. Une seconde inscription est une erreur, jamais ignorée.
- Les nombres sont écrits pour rendre les mêmes bits. E2, tâche 1.6, garde `-0.0` à la lecture et à l'écriture des données typées. Une relecture bit à bit suit chaque écriture.
- `holder_gap` et `columns_distance` restent sur les générateurs. Zéro veut dire « valeur de la piste » ; une autre valeur remplace celle de la piste pour ce générateur.

**5. L'origine est figée dans la donnée de piste (ADR-0054).**

La valeur convertie est, au bit près, celle de `ComputeOrigin`. Le calcul, le terrain, le sol de ville et `ReferenceTrackSpace.cs:44-49` la lisent. Déplacer un point extrême ne déplace donc rien d'autre. Aucune commande ne la recalcule.

**6. Une entité `RaceCurve` par monde de course.**

- Elle porte le composant de courbe de E1 et un composant de jeu, `RaceTrackComponent`, qui garde l'identifiant de la donnée de piste et la liste de génération (décision 9). Elle est ajoutée en dernier : l'ordre des autres entités ne change pas. Elle est la seule entité de piste mise à jour à chaque image (décision 7).
- Elle est placée à l'opposé de l'origine : les poignées tombent à l'endroit de la route.
- La déplacer ne déplace pas la route. Le composant de jeu écrit un avertissement si sa place est fausse, ou si sa courbe n'est pas celle de la donnée.

**7. Un plan partagé par révision (ADR-0055).**

- Un magasin garde un plan par piste. Sa clé réunit la donnée, la révision de la courbe, la carte de hauteurs et les écarts.
- La suite « décors » n'est calculée que si elle est demandée. Le jeu n'en a pas besoin : ses décors sont dans le monde.
- Rien n'est construit dans le signal `Changed` de E1 : à cet instant, l'entrée d'annulation n'existe pas encore (E3, décision 5). Le magasin ne s'abonne pas à la courbe, donc rien ne la retient après un rechargement.
- L'entité `RaceCurve` est enregistrée en `TickPolicy.EveryFrame`. À chaque tick, `RaceTrackComponent` compare `Revision` et `IsEditing` à ce qu'il a déjà traité, et fait le travail là. Sans changement, le coût est de deux comparaisons.
- Il demande aux générateurs du monde de se refaire. Leurs entités restent en `TickPolicy.Never`.

Écarté : mettre chaque générateur à jour à chaque image. Une seule entité suffit.

**8. Aperçu léger, puis reconstruction complète, après mesure (ADR-0055).**

| Moment | Travail |
|---|---|
| Pendant le geste | la route suit ; le reste dépend de la mesure ; aucune entité ajoutée ni retirée |
| Premier tick après la validation, l'annulation ou le rétablissement | route, dessous, tunnels, glissières, colonnes, physique, puis régénération |
| Abandon du geste | le même travail ; la courbe est revenue au départ, donc la régénération ne change rien |

- Le terrain et le sol de ville ne dépendent que de l'origine et de la carte : ils ne sont pas refaits.
- La mesure vient avant le choix. Elle donne la médiane et le 95e centile par étape et par piste, d'abord sans fenêtre, puis dans l'éditeur avec l'envoi à la carte graphique.
- Règle de choix : le plus grand ensemble dont le 95e centile tient en 8 ms sur Expert, dans cet ordre : route, dessous et tunnels, glissières, colonnes. 8 ms est la moitié d'une image à 60 Hz ; c'est un choix de ce plan.
- Si la route seule dépasse 8 ms, les aperçus sont espacés : le suivant attend au moins la durée du dernier. L'attente est en temps, pas en images, et le relâchement donne toujours l'état final. Un calcul sur un autre fil n'est étudié que si la route seule dépasse 33 ms.
- Ajouter une entité pendant un geste l'abandonnerait (E3, `design.md`, Context) : c'est pourquoi la régénération attend le premier tick après le geste, quand l'entrée d'annulation est écrite.
- Le profil physique est remplacé en une fois, et les indices gardés par les deux modes de conduite sont remis à « inconnu » : un ancien indice peut dépasser la nouvelle route.

**9. Reconnaître une retouche à la main (ADR-0055).**

`RaceTrackComponent` garde dans le monde la liste de la dernière génération. Pour chaque entité générée : identifiant, clé d'origine, position et empreinte de son contenu enregistré. La liste est enregistrée avec le monde, donc jamais en décalage avec lui.

| Situation | Sens | À la régénération |
|---|---|---|
| Absente de la liste | placée à la main (une copie a un nouvel identifiant) | jamais touchée |
| Dans la liste, même empreinte | générée | mise à jour, ou retirée |
| Dans la liste, autre empreinte | modifiée à la main | gardée telle quelle |
| Dans la liste, absente du monde | supprimée à la main | reste supprimée |

- Tout changement enregistré compte : place, nom, matériau, composant ajouté, enfant. Une retouche annulée redonne l'empreinte et redevient « générée ».
- L'empreinte porte sur le JSON obtenu après un aller-retour d'enregistrement, pour qu'un simple Ctrl+S ne fasse pas passer un objet pour modifié. La tâche 6.1 mesure ce point sur les 3 298 décors : zéro faux « modifié ».
- **Objets à clé stable** (objet neutre n° i, bannière et feu de départ, checkpoints, départ du joueur) : un objet protégé remplace celui de même clé.
- **Autres objets** (palmiers, lanternes, bannières, panneaux, décors au hasard) : ils n'ont pas d'identité d'une route à l'autre. La génération complète est faite d'abord, sans changer un seul tirage, puis filtrée. Un objet généré est retiré s'il tombe dans le rayon de voisinage du placeur (`LegacyLandscapePlacer.cs:181-192`) autour d'un objet protégé, ou de la position où un objet a été modifié ou supprimé.
- À courbe inchangée, la régénération ne change rien.
- Elle est appliquée par différence. Une entité inchangée n'est pas touchée. Les entités sortent et reviennent par `EditorWorldEditingService` (`LeaveWorld`, `EnterWorld`), le chemin de l'annulation de l'éditeur. Une entité retirée est gardée de côté jusqu'à la fermeture du monde et reprise si elle revient : l'historique ne désigne ainsi jamais un objet mort.
- Elle ne passe pas par l'historique de l'éditeur : une commande ajouterait une entrée et viderait la liste « rétablir ».
- Un objet généré supprimé à la main reste supprimé : c'est une retouche au sens de la décision 6 de l'auteur.
- Un checkpoint modifié à la main garde sa place même si la route s'en éloigne. Un avertissement au journal le dit.
- Une retouche se défait par l'annulation de l'éditeur. Il n'y a pas de commande pour lever une protection plus tard : c'est une suite possible, hors de ce changement.

La régénération dépend seulement de la courbe, de la donnée et des retouches. Annuler un geste rétablit la courbe, donc aussi les décors au tick suivant.

Écarté : une case « modifié » sur l'entité. Il faudrait l'écrire dans chaque chemin d'édition, et un oubli effacerait un travail.

**10. Le cuiseur et l'éditeur partagent la même régénération.**

- Elle vit dans `RacingGame.Editor`, qui dépend de `RacingGame.Gameplay` et de `CasaEngine.EditorServices`. Le jeu ne dépend jamais de ce projet.
- `--worlds` applique la régénération aux trois mondes de course : les constructeurs restent la source des objets générés, et l'éditeur celle des retouches. Cela règle la question ouverte de l'ADR-0042. Les deux autres mondes et la voiture gardent la réécriture entière.
- `--worlds --verify` liste les retouches sans échouer.

**11. Une partie éditeur réduite, mais nécessaire.**

- Elle ne fait qu'une chose : lancer la régénération quand `RaceTrackComponent` annonce une reconstruction validée dans le monde en cours d'édition. Elle ne fait rien dans le monde de Play.
- Elle ne peut pas passer dans la partie jeu. L'empreinte des entités et leur entrée dans le monde viennent de `CasaEngine.EditorServices`, et E2 refuse une partie jeu qui le référence. La décision 7 de l'auteur est donc démontrée ici, sur un vrai besoin.
- Les marqueurs se déplacent et se modifient avec l'outil de courbe de E3 (ses tâches G.4 et H.4). RacingGame n'ajoute ni poignée ni panneau.

**12. RacingGame devient un plugin en une seule tâche (4.2).**

- Un manifeste `RacingGameCasaEngine/Content/Plugins/RacingGame/RacingGame.casaplugin` déclare la partie jeu. `GameplayDllName` et `GameplayCsprojName` sont vidés.
- La DLL n'est plus copiée à la racine du contenu, mais dans `Binaries/Runtime/` du plugin. Les sources restent où elles sont : le manifeste désigne le `.csproj` par un chemin relatif.
- Les règles d'exclusion de `RacingGameCasaEngine.csproj` sont posées dans la même tâche : binaires d'éditeur, et sources de plugin s'il y en a un jour sous `Content`.
- La section `Editor` du manifeste arrive en 7.1, avec la DLL qu'elle nomme.

**13. Le moteur avance par étapes nommées.**

| Étape | Contenu | Tâche |
|---|---|---|
| P1 | E1 complet et tâche 1.6 de E2 | 3.1 |
| P2 | E2 et E3 complets | 4.1 |
| P3 | E4 | `run-the-game-from-the-editor` |

- Aucune autre tâche ne déplace le sous-module. Chaque étape refait les builds, les contrôles et le banc d'images.
- Condition : le changement du moteur est terminé, relu, ses contrôles passent, et il est committé sur la branche d'intégration `chantier/rgce-editor-project`. `AGENTS.md` §3 demande qu'il soit archivé : cet écart est soumis à l'auteur avec les plans. Le moteur est toujours poussé avant le jeu.
- Les pistes livrées ne passent aux nouvelles données qu'après P2 et 4.2 : avant, l'éditeur n'aurait pas leur schéma et n'afficherait plus la route.

## Besoins adressés aux autres changements

**E1 `add-spline-asset`**

1. Écrire et relire chaque `float` avec les mêmes bits, `-0` compris.
2. Garder l'ordre et les doublons des marqueurs ; laisser intacts les bits de ce qui n'est pas modifié.
3. `Revision` et `IsEditing` lisibles à chaque tick sans allocation.
4. La même instance pour le composant du monde et pour la lecture par identifiant.

**E2 `add-project-plugins`**

1. Tâche 1.6 : garder `-0.0` dans les données typées, avec un test au bit près.
2. Une seule identité pour les types de `RacingGame.Gameplay` entre les deux parties.
3. Retirer schémas et abonnements avant un rechargement.
4. Aucun nouvel appel périodique n'est demandé : la partie éditeur réagit à un événement du jeu.

**E3 `add-viewport-component-handles`**

1. L'entrée d'annulation est écrite avant le tick qui suit la fin du geste, annuler et rétablir compris.
2. La sélection du point survit à l'ajout et au retrait d'entités après le geste.
3. L'édition des marqueurs dans la vue et dans l'inspecteur.
4. Les commandes distantes de geste, pour le scénario final.

**E4 `add-game-lifecycle-and-full-play`** : Play lit la courbe modifiée en mémoire, même non enregistrée.

**G1 `restore-original-speed-scale`** : sa tâche 5.1 passe avant la tâche 2.1, et le changement entier avant 2.3, qui touche les mêmes fichiers de conduite.

**G3 `run-the-game-from-the-editor`**

1. Sa tâche 2.1 crée la fonction d'inscription des schémas, avant 3.2 ; ses tâches 1.7 et 2.2 l'appellent dans l'exécutable et le cuiseur, avant 3.3.
2. Désigner une piste par l'identifiant de sa donnée ; reprendre `RaceBootstrapAssets.cs` après 3.4.
3. Attendre 4.1 pour P2 et 4.2 pour le plugin. Ici, les tâches qui touchent des validateurs ou l'export sont 1.2, 2.1 et 3.4.
4. Sa tâche 4.6 (Play du monde de course ouvert) sert au contrôle d'ensemble si elle est faite ; sinon l'exécutable actuel suffit.

## Risks / Trade-offs

- [L'empreinte change d'une machine à l'autre à cause de `sin` et `cos`] → la référence note la machine et la version de .NET ; si le cas se présente, comparer à une empreinte refaite sur le commit de départ.
- [Un défaut de l'original est « corrigé » par mégarde] → l'empreinte échoue ; les lignes concernées sont listées dans Context.
- [La réflexion casse quand une méthode est déplacée] → erreur nette, et la tâche qui déplace la méthode adapte l'outil sans toucher à la référence.
- [La courbe affichée n'est pas la route, à cause du relèvement et des boucles] → c'est la route elle-même qui le montre, en direct ; le guide l'explique.
- [Déplacer un point loin d'un repère fait disparaître un tunnel ou des palmiers] → comportement d'origine, écrit dans le guide ; l'auteur déplace aussi le repère.
- [Un déplacement change le nombre de tirages, donc des décors éloignés] → attendu : la suite au hasard est unique. Les objets retouchés sont gardés.
- [La liste de génération grossit les mondes] → la tâche 6.2 note la taille avant et après.
- [Une copie de sortie garde d'anciens `.Track`] → la preuve de la tâche 3.4 se fait sur une sortie neuve.
- [Le banc d'images utilise des indices de route fixes, `TrackMigrationCaptureValidator.cs:401-407`] → valable tant que les pistes sont d'origine ; une piste modifiée demande une nouvelle référence du banc.

## Migration Plan

1. Figer l'empreinte, puis introduire l'entrée neutre et le plan partagé : le jeu lit encore les `.Track`.
2. Avancer le moteur (P1, P2), faire du jeu un plugin, puis convertir, prouver et basculer la lecture dans un seul commit.
3. Retirer les `.Track` dans un commit séparé. Annuler ces deux commits suffit pour revenir en arrière.
4. Un monde sans liste de génération est comparé aux constructeurs : ce qui est identique est « généré », le reste est protégé.

## Points ouverts

Un seul point est soumis à l'auteur avec les plans, commun à tous : la condition d'avance du moteur (décision 13). Recommandation : l'accepter, sinon chaque étape attend l'archivage du changement du moteur. Le contenu de l'aperçu suit la règle de la décision 8 après mesure.
