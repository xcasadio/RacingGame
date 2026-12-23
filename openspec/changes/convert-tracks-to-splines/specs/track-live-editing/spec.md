# Spec Delta

## Purpose

Décrire ce qui se passe quand l'auteur modifie la courbe d'une piste dans l'éditeur : aperçu, reconstruction, physique et régénération qui respecte les retouches faites à la main.

## ADDED Requirements

### Requirement: Un seul calcul par révision

La route, les glissières, les colonnes et la physique d'une même piste SHALL utiliser le même plan, calculé une fois par révision de la courbe et jeu de réglages.

Source : `design.md`, décision 7 ; ADR-0055, à écrire

#### Scenario: Chargement d'un monde

- **WHEN** un monde de course est chargé
- **THEN** la piste est calculée une seule fois

#### Scenario: Courbe modifiée

- **WHEN** la révision de la courbe change
- **THEN** l'ancien plan n'est plus utilisé, sans redémarrer ni recharger le monde

### Requirement: Aperçu pendant le geste, reconstruction au relâchement

Pendant qu'un point est tiré, la route SHALL suivre le point avec un aperçu léger qui n'ajoute ni ne retire d'entité. À la validation, à l'annulation et au rétablissement, tout ce qui dépend de la courbe SHALL être reconstruit. Les délais sont comptés en temps, jamais en images.

Source : décision 5 de l'auteur ; `add-viewport-component-handles` (moteur)

#### Scenario: Point tiré puis relâché

- **WHEN** l'auteur tire un point de la courbe puis relâche
- **THEN** la route bouge pendant le geste
- **AND** après le relâchement, les maillages ont les mêmes bits que ceux d'un monde rechargé avec cette courbe

#### Scenario: Geste abandonné

- **WHEN** l'auteur abandonne le geste
- **THEN** la route reprend exactement sa forme de départ et aucun décor ne change

#### Scenario: Geste annulé après coup

- **WHEN** l'auteur annule un geste validé
- **THEN** la route, les décors et les checkpoints reviennent à leur état d'avant
- **AND** le geste peut être rétabli

### Requirement: Un geste reste une seule entrée d'annulation

La reconstruction et la régénération SHALL se faire à une mise à jour du monde, après l'écriture du geste dans l'historique, et MUST ne rien ajouter à cet historique. Le jeu ne construit rien pendant le signal de changement de la courbe.

Source : `add-viewport-component-handles` (moteur), décision 5 ; `design.md`, décisions 7 et 9

#### Scenario: Décors refaits après un geste

- **WHEN** un geste validé change le nombre de décors
- **THEN** l'historique contient une seule nouvelle entrée, celle du geste

### Requirement: La physique suit la route affichée

Après une reconstruction complète, la physique de la piste SHALL utiliser la nouvelle route, sans garder d'indice de l'ancienne.

Source : `RacingGame.Gameplay/Components/RaceTrackPhysicsComponent.cs:60-78`

#### Scenario: Route raccourcie

- **WHEN** la nouvelle route a moins de points que l'ancienne et qu'une voiture est sur la piste
- **THEN** le contact est cherché sur toute la nouvelle route, sans erreur

### Requirement: Les objets générés sont refaits, les retouches sont gardées

Après une modification validée, les décors, les checkpoints et le départ SHALL être régénérés. Un objet placé ou modifié à la main MUST rester inchangé, et un objet généré que l'auteur a supprimé MUST ne pas revenir.

Source : décision 6 de l'auteur ; `design.md`, décision 9

#### Scenario: Palmier déplacé à la main

- **WHEN** l'auteur a déplacé un palmier, puis modifie la courbe
- **THEN** ce palmier garde sa place et son contenu
- **AND** aucun palmier généré n'est posé dans son voisinage

#### Scenario: Objet ajouté ou copié

- **WHEN** l'auteur a ajouté un objet, ou copié un objet généré, puis modifie la courbe
- **THEN** l'objet ajouté est inchangé

#### Scenario: Objet généré supprimé

- **WHEN** l'auteur a supprimé un lampadaire généré, puis modifie la courbe
- **THEN** aucun lampadaire généré ne revient à cette place

#### Scenario: Checkpoint déplacé à la main

- **WHEN** l'auteur a déplacé un checkpoint, puis modifie la courbe
- **THEN** ce checkpoint reste où il est, les autres suivent la route, et leur nombre ne change pas

#### Scenario: Monde enregistré sans retouche

- **WHEN** un monde est ouvert, enregistré et rouvert sans modification
- **THEN** aucun objet généré n'est pris pour une retouche

#### Scenario: Courbe inchangée

- **WHEN** la régénération est lancée sans que la courbe ait changé
- **THEN** aucune entité n'est ajoutée, retirée ni modifiée

### Requirement: La partie éditeur n'est jamais livrée

L'édition des pistes SHALL vivre dans une partie éditeur du projet, qui dépend de la partie jeu. Le jeu MUST fonctionner sans elle.

Source : décision 7 de l'auteur ; `add-project-plugins` (moteur)

#### Scenario: Jeu livré

- **WHEN** le jeu est compilé pour être livré
- **THEN** la sortie ne contient pas `RacingGame.Editor` et les trois pistes se jouent

### Requirement: RacingGame est un plugin du projet

Le projet de l'éditeur SHALL déclarer RacingGame par un manifeste de plugin, sans DLL de gameplay séparée. L'éditeur charge les deux parties ; le jeu livré ne charge que la partie jeu.

Source : décision 7 de l'auteur ; `design.md`, décision 12

#### Scenario: Ouverture du projet

- **WHEN** l'éditeur ouvre le projet et un monde de course
- **THEN** tous les composants du jeu sont reconnus et la route est affichée
