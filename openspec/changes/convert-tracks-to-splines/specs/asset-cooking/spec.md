# Spec Delta

## ADDED Requirements

### Requirement: --worlds garde les retouches des mondes de course

Dans les trois mondes de course, `--worlds` SHALL garder les objets placés ou modifiés à la main et ne pas recréer ceux qui ont été supprimés. `--worlds --verify` SHALL lister ces retouches sans les compter comme des écarts.

Source : décision 6 de l'auteur (2026-12-23) ; `design.md`, décision 10 ; ADR-0055, à écrire

#### Scenario: Monde de course retouché dans l'éditeur

- **WHEN** un décor d'un monde de course a été déplacé dans l'éditeur, puis que `--worlds` est lancé
- **THEN** ce décor garde sa place et les objets générés sont mis à jour

#### Scenario: Retouche pendant la vérification

- **WHEN** un monde de course contient un objet retouché et que `--worlds --verify` est lancé
- **THEN** l'objet est listé comme retouche et le code de sortie reste 0 s'il n'y a aucun autre écart

## MODIFIED Requirements

### Requirement: --worlds écrit les mondes et la voiture depuis les constructeurs du jeu

Avec `--worlds`, le cuiseur SHALL écrire les cinq mondes (`FrontEnd`, `CarSelection`, `TrackBeginner`, `TrackAdvanced`, `TrackExpert`) et `Entities/PlayerCar.entity` depuis les constructeurs du jeu, avec des identifiants déterministes, sans toucher au catalogue. Avec `--worlds --verify`, il SHALL les comparer aux constructeurs et au catalogue sans rien écrire, et sortir avec le code 1 en cas d'écart.

Source : `WorldWriter.cs`, `WorldVerifier.cs`, `RaceWorldTemplates.cs`, `RaceCarEntityFactory.cs` (ADR-0042, Proposed)

#### Scenario: Monde retouché dans l'éditeur

- **WHEN** `FrontEnd.world` ou `CarSelection.world` a été modifié dans l'éditeur, puis que `--worlds` est lancé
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
