# Tasks

Chaque tâche cochée correspond à un commit atomique et compilable, qui inclut la mise à jour de ce fichier. Icônes : ⏳ Todo, 🚧 In progress, 🧪 Needs testing, ✅ Done (case cochée), ⚠️ Blocked (question écrite sous la tâche, arrêt). Rien n'est poussé.

« Contrôles » désigne les deux builds et les contrôles d'`AGENTS.md` §5, à 0 erreur et 0 écart. « Banc » désigne `scripts/RgceDrivingBench` ; il ne lance pas le jeu. Tout lancement du jeu se fait sous le verrou `D:/development/rgce-run.lock`, jamais pendant un build.

**Première tâche à lancer : 1.1.** Les tâches 1.2 et 6.1 peuvent partir en même temps.

## Lots et fichiers

| Lot | Tâches | Dépend de | Fichiers réservés |
|---|---|---|---|
| A. Mesure | 1.1 puis 1.4 | rien (1.4 : 1.3) | `scripts/RgceDrivingBench/`, `RacingGame.Gameplay.csproj`, `RaceTrackPhysicsComponent.cs` |
| B. Décision | 1.2 | rien | `docs/decisions/` |
| C. Socle | 1.3 | 1.1 | l'appel du solveur dans le banc, `CarPerformanceProfile.cs`, `RaceFrontEndCatalog.cs`, `VehicleDynamicsComponent.cs`, `ArcadeVehicleDynamicsSolver.cs`, fichiers créés |
| D. Arcade | 2.1 à 2.3 | 1.3 | `ArcadeVehicleDynamicsSolver.cs`, `Cars/ArcadeVehicleTuning.cs`, `OriginalLongitudinalModel.cs` |
| E. Simulation | 3.1 à 3.4 | 1.3 | `SimulationVehicleDynamicsSolver.cs`, `Cars/SimulationVehicleTuning.cs` |
| F. Pas et roues | 4.1, 4.2 | 1.3 | `VehicleDynamicsStepper.cs`, `VehicleWheelVisualComponent.cs` |
| G. Piste | 5.1 | 1.1 | `RaceTrackPhysicsProfile.cs`, `RaceTrackLayout.cs` |
| H. Audits du jeu | 6.1 | rien | `CarProfileAuditValidator.cs`, `CarTopSpeedAuditValidator.cs` |
| I. Réunion | 7.1 à 7.4 | tous | voir les tâches |

```text
1.1 ─┬─ 1.3 ─┬─ 2.1 ─ 2.2 ─ 2.3 ───────┐
     │       ├─ 3.1 ─ 3.2 ─ 3.3 ─ 3.4 ─┤
     │       ├─ 4.1 ─ 4.2 ─────────────┼─ 7.1 ─ 7.2 ─ 7.3 ─ 7.4
     │       └─ 1.4 ───────────────────┤
     └─ 5.1 ───────────────────────────┤
1.2, 6.1 ──────────────────────────────┘
```

Les lots D, E, F, G, H et la tâche 1.4 avancent en parallèle, chacun dans son arbre de travail. Seul `tasks.md` est touché par tous : chacun n'y change que ses tâches.

## 1. Préparation

- [x] ✅ 1.1 Créer le banc `scripts/RgceDrivingBench` (design, décision 9) : ligne droite, trois pistes réelles, essais d'accélération, de vitesse maximale, de freinage, de recul, de roue libre, de virage, de choc et de passage de la ligne de départ, cadences 30, 60 et 144, cibles du design dans un fichier du banc, `--report-only`. Ajouter l'`InternalsVisibleTo` et l'accesseur `internal` de `TrackPhysicsProfile`.

  Dépend de : rien.
  Validation : deux passes identiques à l'octet ; aucun fichier écrit hors du dossier de sortie. Sur l'état actuel, le banc relève environ 36 u/s en arcade à 275 mph et montre la perte de 15 à 16 % de la simulation ; il sort en 1 sans `--report-only`. Si une classe ne se construit pas sans fenêtre, écrire laquelle et s'arrêter. Relevé gardé sous `artifacts/restore-original-speed-scale/before/`. Contrôles.
  Commit : `test(racing-casa): measure the driving in world units without a window`

  > **Validation (2026-12-23).** Le banc écrit 501 contrôles, dont 348 manqués sur l'état actuel : il sort en 1, et en 0 avec `--report-only`. Deux passes donnent les mêmes octets ; le seul fichier écrit est celui de `--out`. À 275 mph affichés, la voiture 2 avance de 36,0 u/s en arcade et de 31,7 u/s en simulation, au lieu des 38 attendus : 16 % de perte. En recul, elle avance de 12,0 et 10,1 u/s pour 87 à 92 mph affichés. Relevé : `artifacts/restore-original-speed-scale/before/driving-bench.txt`. Deux builds et contrôles du §5 : 0 erreur, 0 écart.
  > **Précisions techniques.** Toutes les classes se construisent sans fenêtre. L'accesseur existait déjà en lecture ; il reçoit un `set` `internal`, pour la ligne droite du banc. Celle-ci fait 6000 u et non 4000, car la voiture 1 parcourt plus de 4000 u en 60 s. Les cibles portent deux décimales de plus que les tableaux du design, qu'elles redonnent une fois arrondies : la formule de l'original a été recalculée à part. Le banc relève aussi les rayons de la simulation, que la tâche 3.3 doit garder.

- [x] ✅ 1.2 Écrire l'ADR-0053 (échelle unique, loi arcade de l'original, simulation réglée, écarts de la décision 4, dont celui des commandes de frein) et sa ligne d'index.

  Dépend de : rien.
  Validation : chaque affirmation relue contre le code cité.
  Commit : `docs(decisions): record the return to the original speed scale`

  > **Validation (2026-12-23).** Affirmations relues contre `CarPhysics.cs` (`:53-56`, `:73-88`, `:107-109`, `:690-800`), `CarSelection.cs:30-63` de l'original et `CarPerformanceProfile.cs` ; les chiffres de l'original viennent du calcul refait pour la tâche 1.1. Documentation seule : pas de build.

- [x] ✅ 1.3 Séparer les réglages sans changer le comportement : `Cars/ArcadeVehicleTuning.cs` et `Cars/SimulationVehicleTuning.cs` portent chacun leur type, les valeurs des trois voitures, leur échelle et leur ligne du rapport de débogage ; le contact avec la glissière passe dans `Components/TrackBarrierContactResolver.cs`, et l'appel du solveur, partagé par le composant et le banc, dans `Components/VehicleDynamicsStepper.cs`, avec un seul pas par image. Ces deux derniers fichiers ne changent plus dans les lots D et E. Ajouter la constante commune de 0,30206 u/s par mph, pas encore utilisée.

  Dépend de : 1.1.
  Validation : sortie du banc identique à l'octet avant et après. Contrôles.
  Commit : `refactor(racing-casa): keep the tuning of each driving mode in its own file`

  > **Validation (2026-12-23).** Les 501 mesures du banc sont identiques à l'octet avant et après. La constante de 0,30206 est ajoutée et n'est pas encore utilisée. Contrôles : 0 erreur, 0 écart.

- [x] ✅ 1.4 Ajouter au banc le pilote automatique et les courses complètes : visée devant la voiture, vitesse selon la courbure, points de contrôle, nombre de tours de `RaceGameMode`, temps par tour comparés aux temps codés.

  Dépend de : 1.3. Le passage de la ligne de départ dépend de 5.1.
  Validation : deux passes identiques ; sur l'état actuel, le premier tour finit sur les trois pistes, ou l'échec est relevé avec sa position.
  Commit : `test(racing-casa): drive whole races in the driving bench`

  > **Validation (2026-12-23).** Avec le profil fermé et l'ancienne échelle, les 18 courses finissent (trois voitures, deux modes, trois pistes, tous les tours), et deux passes donnent les mêmes octets. Voiture 1, premier tour en arcade : 73,2 s sur Beginner, 127,0 s sur Advanced, 251,0 s sur Expert, contre 71,82, 108,22 et 151,51 s de meilleur temps codé. Deux contrôles sont manqués, comme attendu avant la tâche 3.4 : la voiture 2 en simulation dépasse la glissière de 0,70 u sur Advanced et de 0,39 u sur Expert. Le pilote règle sa vitesse sur les rayons et le freinage qu'il mesure d'abord sur la ligne droite. Relevé : `artifacts/restore-original-speed-scale/before/race.txt`.

## 2. Arcade

- [x] ✅ 2.1 Appliquer l'échelle et la formule de l'original (décisions 1 et 2) : `Components/OriginalLongitudinalModel.cs`, masse et accélération d'origine, référence de l'aiguille, seuil du journal de déplacement.

  Dépend de : 1.3.
  Validation : banc, essais arcade d'accélération, de vitesse maximale, de freinage, de recul et de roue libre dans les tolérances ; aiguille à zéro à l'arrêt. Contrôles.
  Commit : `feat(racing-casa): drive the arcade car with the original speed law`

  > **Validation (2026-12-23).** Banc, arcade, trois voitures : accélération, vitesse maximale, freinage, recul et roue libre à moins de 0,1 % des cibles, en déplacement dans le monde. Voiture 2 : 83,07 u/s à 275 mph, et 44,9 u/s en recul au lieu de 12,0. Compteur égal au monde à moins de 1 %. Aiguille à zéro à l'arrêt. À 30 et 144 images par seconde, l'écart est de 1,4 % au plus avec 60. Contrôles : 0 erreur, 0 écart. Les vitesses de 288,75 et 242 mph viennent avec la tâche 7.1.

- [x] ✅ 2.2 Suivre le taux de rotation de l'original (décision 4).

  Dépend de : 2.1.
  Validation : banc, taux et rayons à 5 % près à 100, 200 et 275 mph ; réponse à 0,25 et 0,5 s à 10 % près ; aucun pivot à l'arrêt ; sens du recul inchangé. Contrôles.
  Commit : `feat(racing-casa): turn the arcade car at the rate of the original`

  > **Validation (2026-12-23).** Banc, trois voitures : 1,625 rad/s à 100, 150, 200 mph et à la vitesse maximale ; rayons de 18,5, 36,8 et 50,4 u à 100, 200 et 275 mph, à moins de 2 % des cibles ; réponse de 1,13 rad/s à 0,25 s et 1,48 à 0,5 s, à 1 % près. Voiture arrêtée : aucun pivot. En recul : 1,21 rad/s dans le sens opposé, comme avant. Contrôles : 0 erreur, 0 écart. Le banc stabilise maintenant la vitesse avant de braquer.

- [x] ✅ 2.3 Arrêter la voiture arcade sur un choc de 45° ou plus (décision 5).

  Dépend de : 2.2.
  Validation : banc, chocs à 20° et 90° à la vitesse maximale ; la voiture se dégage en reculant. Contrôles.
  Commit : `feat(racing-casa): stop the arcade car on a frontal guard rail hit`

  > **Validation (2026-12-23).** Banc, trois voitures, à la vitesse maximale : à 50° et 90° la voiture s'arrête en moins de 0,1 s, sans dépasser la glissière, puis recule de plus de 5 u en 3 s. À 20°, elle continue, freinée comme avant : de 275 à 141 mph en 0,25 s, puis 29 mph après 1 s d'accélérateur sans braquer, et elle quitte la glissière si le joueur braque. Contrôles : 0 erreur, 0 écart. Une voiture qui s'éloigne de la glissière n'est pas arrêtée, sinon elle ne pourrait pas se dégager.

## 3. Simulation

- [x] ✅ 3.1 Corriger la perte de déplacement : la correction de hauteur s'ajoute à la position avancée au lieu de la ramener vers l'appui d'avant.

  Dépend de : 1.3.
  Validation : banc, écart entre compteur et monde sous 1 % ; la hauteur au-dessus de la route reste celle d'avant à 0,02 u près, boucles comprises. Contrôles.
  Commit : `fix(racing-casa): let the simulated car cover the distance its speed says`

  > **Validation (2026-12-23).** Banc : l'écart entre le compteur et le monde vient maintenant de la seule échelle ; à la vitesse maximale, les trois voitures avancent des 38/275 u/s par mph prévus, au lieu de 16 % de moins. Hauteur au-dessus de la route, comparée sur les trois pistes, boucles comprises, à la même vitesse dans le monde (18 u/s) : les extrêmes changent de 0,011 u au plus. Contrôles : 0 erreur, 0 écart. Comme la voiture ne perd plus de chemin, ses rayons grandissent de 16 à 24 % ; la tâche 3.3 les ramène au relevé de 1.1.

- [x] ✅ 3.2 Appliquer l'échelle et régler la traction, la résistance, le frein, le recul et les valeurs de secours (décision 3), en gardant la structure de `f3a6b6f`.

  Dépend de : 3.1. L'adhérence de 3.3 peut limiter le freinage : le mesurer de nouveau après 3.3.
  Validation : banc, accélération, vitesse maximale et recul dans les tolérances. Contrôles.
  Commit : `feat(racing-casa): bring the simulated car to the original speed scale`

  > **Validation (2026-12-23).** Banc, simulation, trois voitures, avec l'adhérence de 3.3 posée par-dessus : vitesses et distances avant de 3 à 20 s et freinage à 10 % près, recul à 15 % près dès 2 s, plafonds à 1 % près (278, 275 et 240 mph ; 39,6, 44,9 et 48,2 u/s en recul), compteur égal au monde. Sans 3.3, cette tâche seule reste limitée par l'adhérence : accélération et freinage n'y sont pas dans les tolérances. Contrôles : 0 erreur, 0 écart.
  > >
  > > **Correction technique.** Le modèle de départ de la décision 3 oubliait la force de recul, qui s'ajoute au frein. Avec une force de frein constante, aucun réglage ne tient les 10 % demandés jusqu'à 5 % de la vitesse : l'original freine bien plus fort à grande vitesse que près de l'arrêt. Le frein a donc une seconde valeur, `BrakeForceAtRest`, et passe de l'une à l'autre avec la vitesse. Les pneus et la boîte ne changent pas. Valeurs finales : traction 8900, 11800 et 9200 ; recul 7800, 10700 et 8600 ; frein de 4000 à 32800, de 6700 à 35000 et de 5400 à 22700.

- [x] ✅ 3.3 Mettre l'adhérence et les amortissements à l'échelle (décision 3).

  Dépend de : 3.2.
  Validation : banc, rayon à la même vitesse affichée égal au relevé de 1.1 à 15 % près ; freinage dans la tolérance ; aucune oscillation en ligne droite à fond pendant 30 s ; cadences 30, 60 et 144 à 2 % près. Contrôles.
  Commit : `feat(racing-casa): scale the tyre grip with the speed`

  > **Validation (2026-12-23).** Banc, trois voitures : rayons à la même vitesse affichée à moins de 15 % du relevé de 1.1 dans les 36 virages ; freinage à moins de 3 % de l'original ; après un coup de volant à fond, le cap ne bouge plus pendant 30 s ; cadences 30 et 144 à moins de 1,2 % de 60. Contrôles : 0 erreur, 0 écart.
  > >
  > > **Corrections techniques.** 1. Les facteurs de la décision 3 (4,78 et 2,186) laissaient des rayons de 20 à 50 % trop grands, car la tâche 3.1 a rendu à la voiture le chemin qu'elle perdait. Réglages au banc : `TireGripScale` 6,11, 6,71 et 6,82 ; `LateralGrip` 10770, 10860 et 9120 ; `AngularDrag` 6,15, 7,83 et 5,29. Le reste suit les facteurs. 2. À fond de volant, la voiture ne tient plus la même vitesse qu'avant dans le même virage. Le banc compare donc le rayon à celui du relevé pour la vitesse affichée réellement tenue, comme le demande la spécification, et non pour la vitesse d'entrée.

- [x] ✅ 3.4 Borner la simulation aux glissières avec le contact commun (décision 5).

  Dépend de : 3.3.
  Validation : banc, chocs à 20° et 90° à la vitesse maximale, sans traversée ; dégagement en reculant. Contrôles.
  Commit : `fix(racing-casa): keep the simulated car inside the guard rails`

  > **Validation (2026-12-23).** Banc, simulation, trois voitures, chocs à 20°, 50° et 90° à la vitesse maximale (240 à 275 mph) : aucune traversée, contre 2,8 à 7,5 u avant. À 50° et 90°, la voiture est arrêtée en moins de 0,1 s et se dégage en reculant de 31 à 42 u en 3 s. À 20°, elle glisse et ralentit (275 à 176 mph en 0,25 s), puis quitte la glissière quand on braque. Les neuf courses en simulation finissent, sans toucher de glissière : premier tour en 47 à 51 s sur Beginner, 79 à 83 s sur Advanced, 155 à 164 s sur Expert. Contrôles : 0 erreur, 0 écart.
  > >
  > > Le banc mesure maintenant la vitesse 1 s après un choc de face sur un quart de seconde : une voiture qui pousse contre la glissière est reculée de quelques centièmes d'unité en une image, ce qui ressemblait à 8 mph.

## 4. Pas de calcul et roues

- [x] ✅ 4.1 Découper une image longue en pas de 1/60 s au plus (décision 7).

  Dépend de : 1.3.
  Validation : à 60 images par seconde, sortie du banc identique à l'octet ; à 30, écart de 2 % au plus ; une image de 0,5 s vers une glissière ne la traverse pas. Contrôles.
  Commit : `fix(racing-casa): split long frames into fixed driving steps`

  > **Validation (2026-12-23).** Banc complet : 585 contrôles, 0 manqué. À 60 et 144 images par seconde, toutes les lignes, courses comprises, sont identiques à l'octet à celles d'avant la tâche. À 30, l'écart de distance passe de 1,4 % au plus à 0,0 %, celui de vitesse à moins de 0,1 %. Nouvel essai : une image de 0,5 s à 20 u d'une glissière, à la vitesse maximale (240 à 275 mph), ne la traverse pas, dans les deux modes. Contrôles : 0 erreur, 0 écart.

- [x] ✅ 4.2 Tourner les roues visibles comme dans l'original (décision 8).

  Dépend de : 4.1.
  Validation : à vitesse connue, l'angle visible avance de vitesse / 1,75 par seconde ; angle nul à l'arrêt ; régime du moteur inchangé. Contrôles.
  Commit : `fix(racing-casa): spin the visible wheels at the original rate`

  > **Validation (2026-12-23).** Banc complet : 597 contrôles, 0 manqué. À la vitesse maximale, l'angle visible avance de la distance parcourue / 1,75 à moins de 0,1 % près (48,5 rad/s pour la voiture 1, 47,5 pour la 2, 41,4 pour la 3), dans les deux modes ; il reste nul à l'arrêt. Le régime n'est pas touché : aucun solveur ni la boîte ne change, et ils lisent toujours la roue physique. Les autres lignes du banc sont identiques à l'octet, sauf sept lignes de freinage qui bougent de 0,013 u au plus : le nouvel essai roule une seconde de plus à fond avant de freiner. Contrôles : 0 erreur, 0 écart. L'aspect des roues reste à juger à l'essai (7.4).

## 5. Piste

- [x] ✅ 5.1 Fermer le profil physique de la piste (décision 6) : d'abord montrer le blocage au banc, puis corriger.

  Dépend de : 1.1. À finir avant que `convert-tracks-to-splines` fige ses références.
  Validation : le banc passe la ligne dans les deux sens et les deux modes, sur les trois pistes ; loin de la ligne, 10 000 échantillons par piste sont identiques au bit avant et après ; si le blocage n'apparaît pas avant correction, l'écrire et s'arrêter. Contrôles.
  Commit : `fix(racing-casa): close the track surface at the start line`

  > **Validation (2026-12-23).** Avant la correction, les 36 passages de la ligne échouent au banc (deux modes, deux sens, trois voitures, trois pistes) : la voiture s'arrête au dernier point. Le blocage déduit du code est donc réel, et il touche aussi la simulation. Après la correction, les 36 passages réussissent, sans arrêt ni saut. 10 000 échantillons par piste, à plus de 40 points de la ligne, ont la même empreinte avant et après : `B031FCC145F40CDF` (Beginner), `A0DB6D8DE5F18379` (Advanced), `FD97F1FCC376192E` (Expert). Le banc écrit ces empreintes à chaque passe. Contrôles : 0 erreur, 0 écart.

## 6. Audits du jeu

- [x] ✅ 6.1 Ajouter aux deux audits la distance parcourue dans le monde et la vitesse qui en découle ; dans l'audit de vitesse maximale, suivre le segment courant au lieu du segment 0.

  Dépend de : rien.
  Validation : deux passes identiques hors de la ligne « Generated » ; les colonnes qui existaient dans `car-profile-audit.txt` gardent leurs valeurs de `c5` ; la voiture de l'audit de vitesse maximale ne finit plus arrêtée dans une glissière. Réglages du joueur intacts. Contrôles.
  Commit : `test(racing-casa): record the distance covered in the car audits`

  > **Validation (2026-12-23).** Deux passes de chaque audit sont identiques hors de la date, de l'heure des lignes du journal et de « Generated ». Pour isoler les colonnes ajoutées, l'audit modifié a tourné une fois sur le code de conduite de `127e46a` : toutes les anciennes colonnes de `car-profile-audit.txt` y ont leurs valeurs de `c5`. Il y montre aussi le défaut d'origine : la voiture 1 affichait 288 mph à 3 s et avançait à 125 mph. Avec le code actuel, elle affiche 91,5 mph et avance à 91,3, en 37,21 u pour 37,21 attendues. Audit de vitesse maximale sur Expert : plus aucune voiture dans une glissière (0 contact au journal) ; les voitures finissent à 253, 250 et 240 mph au lieu de 10, 10 et 240. Réglages du joueur intacts. Contrôles : 0 erreur, 0 écart.

## 7. Réunion

- [x] ✅ 7.1 Réunir les lots, donner aux voitures 288,75 et 242 mph dans `RaceFrontEndCatalog.cs`, et régler les derniers écarts dans les deux fichiers de réglage.

  Dépend de : 1.4, 2.3, 3.4, 4.2, 5.1, 6.1.
  Validation : banc complet en 0, deux passes identiques ; les six courses par piste finissent ; temps par tour comparés aux temps codés et à l'estimation du design ; audit du jeu et banc égaux à 2 % près sur le même essai de 3 s. Contrôles.
  Commit : `feat(racing-casa): give the cars their exact original top speeds`

  > **Validation (2026-12-23).** Banc complet : code 0, 597 contrôles, 0 manqué, deux passes identiques à l'octet. Aucun coefficient n'a eu besoin d'une retouche. Audit du jeu et banc, même essai de 3 s : écart de 0,15 % au plus en vitesse et de 0,05 % en distance (voiture 1 en arcade : 37,21 u dans le jeu, 37,216 au banc, 37,21 dans l'original). Les 18 courses finissent, tous les tours, sans passer une glissière. Contrôles : 0 erreur, 0 écart. Réglages du joueur intacts.
  > >
  > > Temps du pilote automatique, des trois voitures :
  > >
  > > | Piste | Meilleur temps codé | Premier tour, arcade | Premier tour, simulation | Premier tour estimé | Tour lancé, arcade | Tour lancé, simulation | Tour lancé estimé |
  > > |---|---|---|---|---|---|---|---|
  > > | Beginner | 71,82 s | 45,8 à 48,3 s | 47,1 à 50,8 s | 41 à 51 s | 49,3 à 51,6 s | 51,2 à 54,6 s | 42 à 51 s |
  > > | Advanced | 108,22 s | 79,6 à 83,0 s | 78,5 à 83,1 s | 70 à 90 s | 99,8 à 103,8 s | 97,7 à 103,2 s | 82 à 105 s |
  > > | Expert | 151,51 s | 148,9 à 155,9 s | 154,5 à 163,8 s | 132 à 164 s | 191,2 à 198,4 s | 195,9 à 206,1 s | 163 à 212 s |
  > >
  > > Les estimations du design tiennent, sauf le tour lancé de Beginner, plus long de 0,6 s en arcade et de 3,6 s en simulation. Sur Expert, le pilote ne bat le temps codé qu'au premier tour, avec la voiture 2 en arcade.

- [x] ✅ 7.2 Passer le banc d'images complet contre `c5` et préparer la nouvelle référence, sans l'adopter.

  Dépend de : 7.1.
  Validation : `--smoke-frontend` en 0 ; 76 images et export identiques, tout écart expliqué ; audits changés, avec un tableau avant et après ; réglages du joueur intacts. Revue du changement par un agent neuf.
  Commit : `docs(openspec): record the bench of the original speed scale`

  > **Fait, le 2026-12-23, sur `62506fb`.** `--smoke-frontend` : code 0, aucun avertissement. `scene.json` : identique à `c5` hors de `GeneratedAtUtc`. Les deux audits du jeu : code 0. Réglages du joueur intacts après chaque lancement. Audits avant (`c5`) et après ; la vitesse dans le monde d'avant vient de l'audit de 6.1 lancé sur le code de `127e46a` :
  > >
  > > | À 3 s, Beginner | Affiché avant | Dans le monde avant | Affiché après | Dans le monde après | Distance avant | Distance après |
  > > |---|---|---|---|---|---|---|
  > > | Arcade, voiture 1 | 288,0 mph | 125,1 mph | 91,5 mph | 91,3 mph | 70,7 u | 37,2 u |
  > > | Arcade, voiture 2 | 233,8 | 101,7 | 108,1 | 108,0 | 79,0 | 44,5 |
  > > | Arcade, voiture 3 | 240,0 | 103,9 | 118,6 | 118,5 | 69,6 | 49,3 |
  > > | Simulation, voiture 1 | 135,5 | 52,5 | 87,2 | 87,2 | 27,5 | 40,9 |
  > > | Simulation, voiture 2 | 141,0 | 54,0 | 105,3 | 105,2 | 27,7 | 48,7 |
  > > | Simulation, voiture 3 | 154,9 | 60,3 | 112,1 | 112,0 | 32,3 | 52,5 |
  > >
  > > En arcade, la voiture couvre donc moins de chemin qu'avant pendant les trois premières secondes : elle atteignait aussitôt son plafond, qui était plus de deux fois trop bas. Elle va plus vite ensuite. Audit de vitesse maximale sur Expert : 252, 250 et 242 mph à la fin, au lieu de 10, 10 et 240.
  > >
  > > **Banc d'images, sur `5a4217a` (code final), deux passes, identiques entre elles.** 54 images identiques à `c5` sur 76 : toutes les vues, les tunnels et les menus. `--smoke-frontend` : code 0. Export identique hors de `GeneratedAtUtc`. Aucun avertissement. Réglages du joueur intacts. Les 22 écarts :
  > >
  > > - 19 images d'audit, 0,006 à 0,311 % des pixels, en segments fins : les lignes de contrôle bleues, cachées jusqu'à F4 par `271eb0e`. Beginner et Advanced : `helper-laterns`, `helper-palms`, `sector-20`, `sector-50`, `sector-80`, `start-full` ; Beginner : `helper-tunnel` ; Advanced et Expert : `terrain-overview` ; Expert : `sector-20`, `sector-50`, `sector-80`, `start-full`.
  > > - `ui-race-hud`, `ui-pause`, `ui-race-finished` : la voiture garée est 1,90 u plus en arrière (journal du jeu, `race-finished pose`), et la caméra la suit.
  > >
  > > **Position de départ.** Voiture posée sur `PlayerStart`, sans commande, trois voitures, trois pistes, déplacement vers l'avant après 1,5 s :
  > >
  > > | Mode | Avant 5.1 (`bc8d851`) | 5.1 seule (`43d48ef`) | `5a4217a` |
  > > |---|---|---|---|
  > > | Arcade | 0,000 u | 0,000 u | 0,000 u |
  > > | Simulation | +1,82 à +1,90 u | 0,000 à -0,011 u | 0,000 u |
  > >
  > > Sur la piste ouverte, l'appui des roues arrière, à 1,82 u derrière la ligne, était ramené au point 0, et la correction de hauteur tirait la voiture jusqu'à ce que ces roues y soient. La tâche 5.1 donne le bon appui ; la 8.2 retire aussi cette traction. La nouvelle position est la bonne : `PlayerStart` est le point 0, comme `points[0].pos` dans l'original (`Track.cs`, `StartPosition`).
  > >
  > > **Audits de voiture relancés sur `5a4217a`.** Ligne droite : valeurs du tableau inchangées. Vitesse maximale : 252, 250 et 242 mph. Seul l'essai de virage change nettement depuis `62506fb`, à cause de la règle des glissières (preuve en 8.5) : en arcade, 9 à 15° de cap et 29,6 à 34,2 u parcourues, au lieu de 40 à 41° et 23,5 à 25,4 u. Cooker et contrôles Python : 0 écart. Banc de conduite : 1563 contrôles, 0 manqué.
  > >
  > > Revue par un agent neuf : faite, voir la section 8. Images avant et après : `artifacts/restore-original-speed-scale/bench/compare/`. La nouvelle référence n'est pas adoptée (tâche 7.4).

- [x] ✅ 7.3 Mettre à jour les textes : `scripts/RgceDrivingBench/README.md`, `ai-agent/HANDOVER.md`, les commentaires qui citent 36, 38 ou 12 u/s. Proposer à l'auteur la ligne du banc de conduite pour `AGENTS.md` §5.

  Dépend de : 7.2.
  Validation : recherche des anciennes valeurs sans reste ; phrases relues contre le code. Contrôles.
  Commit : `docs(racing-casa): describe the original speed scale and its bench`

  > **Validation (2026-12-23).** README du banc et section 25 de la passation écrits, relus contre `Program.cs`, `BenchTargets.cs` et les essais. Recherche de 36, 38 et 12 u/s dans le code, les scripts, `docs/` et `ai-agent/` : il ne reste que l'ADR-0053 et la passation, qui décrivent l'ancien état. Aucun commentaire à corriger. Les ADR-0008 et 0009 citent encore 240 mph pour la voiture 3 ; elles ne se réécrivent pas, l'ADR-0053 fait foi. Contrôles Python : 0 écart. Aucun code ne change.
  >
  > Ligne proposée à l'auteur pour `AGENTS.md` §5, à la suite des contrôles : « Après un changement de la conduite, des voitures ou de la surface de la piste : `dotnet run --project scripts/RgceDrivingBench`, à 0 contrôle manqué (voir son README). »

- [ ] 🧪 7.4 Essai de l'auteur (liste du design) et adoption, ou non, de la nouvelle référence.

  Dépend de : 7.3. Reste 🧪 tant que l'auteur n'a pas répondu.
  Commit : `docs(ai-agent): record the author's trial of the speed scale`

  > **Essai, le 2026-12-23, sur `5a4217a`.** L'auteur a accepté la vitesse : « vitesse ok ». Il n'a pas donné d'autre détail. **Reste ouvert :** l'adoption, ou non, de la nouvelle référence d'images et d'audits.

## 8. Revue indépendante

- [x] ✅ 8.1 Tourner la voiture le long de la glissière, comme l'original, dans les deux modes.

  Commit : `fix(racing-casa): turn the car along the guard rail as the original does`

  > **Validation (2026-12-23).** Cibles calculées par une transcription de `CarPhysics.cs:560-820` et `:913-1106`, moyennées sur l'instant du premier contact dans l'image. Essais ajoutés avant la correction : 5, 20, 40 et 45°, à 100 et 240 mph, des deux côtés, trois voitures, deux modes, 30, 60 et 144 pas par seconde, marche arrière, volant tenu vers la glissière. Voiture 2, mph deux secondes après le choc :
  >
  > | Choc | Original | Arcade avant | Arcade après | Simulation avant | Simulation après |
  > |---|---|---|---|---|---|
  > | 100 mph, 5° | 132 | 51 | 125 | 44 | 118 |
  > | 100 mph, 20° | 88 | 29 | 91 | 11 | 88 |
  > | 240 mph, 5° | 182 (168 à 204) | 53 | 178 | 31 | 167 |
  > | 240 mph, 20° | 108 | 30 | 112 | 7 | 104 |
  >
  > Tolérance de 15 % ; à 45°, la voiture s'arrête. Aucune traversée, aucun à-coup. Banc complet : 1563 contrôles, 0 manqué, deux passes identiques ; les 18 courses finissent. L'écart à haute vitesse qu'avait la proposition de la revue venait du frottement : l'original garde 0,93 de la vitesse par 1/60 s pour le coin avant, à tout angle sous 45°, et non une valeur entre 0,96 et 0,93. **Non lancés**, car le banc d'images occupait le dossier de sortie du jeu : la solution entière, les contrôles du cooker et le jeu.

- [x] ✅ 8.2 Immobiliser la voiture garée en simulation : elle glissait de 0,04 à 0,40 u en 10 s, et ne bouge plus.

  Commit : `fix(racing-casa): stop the parked simulated car from creeping`

- [x] ✅ 8.3 Donner un rapport de marche arrière au compte-tours : 90 % de la zone rouge au plafond de recul, dans les deux modes.

  Commit : `fix(racing-casa): give the revolution counter a reverse gear`

- [x] ✅ 8.4 Expliquer les coefficients de la simulation, compléter l'ADR-0053, noter les virages à 144 pas par seconde : le jeu garde un pas fixe de 1/60 s, donc cet écart de 3 % n'existe qu'au banc.

  Commit : `docs(racing-casa): explain the simulation coefficients and the rail rule`

- [x] ✅ 8.5 Prouver le changement de l'essai de virage de l'audit, et ajouter au banc des contrôles de la direction loin des glissières.

  Commit : `test(racing-casa): check the steering away from the guard rails`

  > **Validation (2026-12-24).** L'essai de l'audit (Beginner, 3 s plein gaz, puis 1,75 s à 0,45 de braquage à gauche et 0,65 de gaz) rejoué sans fenêtre redonne au centième les caps du jeu, avant et après. Un build par commit : `47cb701` et `db7cec9` ne changent pas le virage (0,1 mph au plus) ; `7d9cf29` (8.1) le change, un pas après le premier contact avec la glissière gauche. Jusqu'à ce contact, les deux versions sont identiques. En arcade :
  >
  > | Voiture | Contact | Écart de la voiture à l'axe | Vitesse au contact, puis un pas après : avant / après 8.1 | Cap le plus grand, avant 8.1 | Après 8.1 | Original |
  > |---|---|---|---|---|---|---|
  > | 1 | pas 31, 0,52 s | 4,20 u | 100,3 ; 94,5 / 92,1 mph | 40,8° | 15,0° | 12,5° |
  > | 2 | pas 26, 0,43 s | 4,31 u | 115,9 ; 110,7 / 107,8 mph | 40,9° | 11,8° | 9,8° |
  > | 3 | pas 22, 0,37 s | 4,41 u | 128,1 ; 120,2 / 116,8 mph | 40,4° | 9,3° | 8,0° |
  >
  > Au contact, le coin de la voiture est à 0,05 u de la glissière, la marge du jeu. L'original vient d'une transcription de `CarPhysics.cs:494-820` et `:913-1106`, sur la même route et avec les mêmes commandes, au stick. À 1,75 s, il roule à 22 à 26 mph, ou 37 à 42 si la voiture est posée 0,15 u sous la route comme dans son code ; le portage, à 30 à 39 mph ; l'ancienne règle clouait la voiture à 2 mph ou moins, le nez dans la glissière. En simulation : 17,5, 12,9 et 14,3°, au lieu de 30,4, 32,6 et 29,2°. Le nouveau comportement est donc celui de l'original.
  >
  > **Route ouverte**, trois voitures, deux modes, 0,45 et 1 de braquage, des deux côtés, 2 s : `62506fb` et `5a4217a` donnent le même cap et la même vitesse à chaque pas (0,01 au plus, l'arrondi du relevé). Au clavier, l'original tourne de 29,1 à 29,2° en 0,5 s et de 120,3 à 120,4° en 1,5 s ; l'arcade, de 29,5 et 120,9°.
  >
  > **Écart relevé, antérieur à la revue :** l'arcade prend le clavier de l'original comme plein braquage (1,625 rad/s). Au stick, l'original tourne moins : 1,28 à 1,35 rad/s à fond, et 0,58 à 0,61 à 0,45 contre 0,73 ici, d'où les 1,3 à 2,5° de plus au tableau. Voir le point ouvert 3.
  >
  > **Banc** : 120 contrôles ajoutés, 1683 au total, 0 manqué. Ils échouent comme prévu sur le code d'avant 8.1 (voiture clouée), et sur une copie sabotée où la direction reste bloquée après un choc. Aucun code du jeu ne change.

## Points ouverts

1. **Choc de biais, sous 45°.** Fermé le 2026-12-23 : la revue indépendante et le coordinateur prennent l'original pour référence. Voir la tâche 8.1.
2. **Frein en simulation.** Une seconde valeur, `BrakeForceAtRest`, a été ajoutée pour tenir les 10 % de la spécification (tâche 3.2). L'auteur peut le refuser ; il faudrait alors élargir la tolérance.

3. **Braquage au stick, en arcade.** Le portage tourne de 20 à 27 % plus vite que l'original au stick, et comme lui au clavier. Garder cette valeur unique, ou distinguer le stick ? À l'auteur de décider (preuve en 8.5).

## Workflow follow-up

- Archiver le changement après l'accord de l'auteur, puis prévenir `convert-tracks-to-splines` et `run-the-game-from-the-editor`.
