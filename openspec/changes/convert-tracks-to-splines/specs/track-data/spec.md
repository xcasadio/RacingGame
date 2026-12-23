# Spec Delta

## Purpose

Décrire les données qui définissent une piste de RacingGame, la preuve que les trois pistes d'origine n'ont pas changé, et la conversion unique des fichiers `.Track`.

## ADDED Requirements

### Requirement: Une piste est une courbe et une donnée de jeu

Chaque piste SHALL être décrite par une courbe du moteur, qui porte les points bruts, les largeurs et les repères, et par une donnée de jeu, qui porte l'origine, les objets neutres et les réglages de génération. Le calcul de la route reste dans RacingGame.

Source : décisions 2 à 4 de l'auteur (2026-12-23) ; `add-spline-asset` (moteur) ; ADR-0054, à écrire

#### Scenario: Chargement d'une piste

- **WHEN** un monde de course désigne la donnée `TrackBeginnerData`
- **THEN** la route est calculée depuis la courbe et les réglages que cette donnée nomme

#### Scenario: Courbe absente

- **WHEN** la donnée de piste nomme une courbe absente du catalogue
- **THEN** rien n'est généré, et un avertissement nomme le composant et l'asset

### Requirement: Les trois pistes d'origine restent identiques au bit près

Pour Beginner, Advanced et Expert, toutes les sorties du calcul SHALL garder les mêmes bits qu'avant la conversion : route, bords, plages, checkpoints, départ, origine, physique, décors et maillages, tangentes comprises. Les bizarreries du calcul d'origine sont conservées.

Source : décision 4 de l'auteur ; `RacingGame.Gameplay/Track/RaceTrackLayout.cs:8-15`

#### Scenario: Comparaison à la référence

- **WHEN** l'outil d'empreinte calcule une piste livrée que personne n'a modifiée
- **THEN** chaque groupe est identique à la référence versionnée et l'outil sort avec le code 0

#### Scenario: Zéro négatif

- **WHEN** un fichier `.Track` contient la valeur `-0`
- **THEN** la valeur convertie, écrite puis relue est encore `-0`

### Requirement: L'empreinte détecte et situe un écart d'un bit

L'outil d'empreinte SHALL échouer dès qu'un bit d'une sortie change, en nommant la piste, le groupe et le premier bloc différent. Il fonctionne sans fenêtre ni carte graphique et n'écrit une référence que sur demande explicite.

Source : décision 4 de l'auteur ; `design.md`, décision 1

#### Scenario: Test négatif

- **WHEN** l'autotest change un seul bit dans un groupe
- **THEN** la comparaison échoue et nomme ce groupe, pour chacun des groupes

#### Scenario: Sortie non couverte

- **WHEN** une propriété publique du plan de la piste n'appartient à aucun groupe
- **THEN** l'outil échoue en nommant la propriété

### Requirement: La conversion est exacte et faite une seule fois

Le convertisseur SHALL produire la courbe et la donnée de chaque piste sans changer un bit des valeurs lues, et relire ses fichiers pour le prouver. Il SHALL refuser de remplacer une piste déjà convertie sans option explicite.

Source : décision 4 de l'auteur

#### Scenario: Relecture

- **WHEN** une piste est convertie
- **THEN** les valeurs relues, remises dans les axes d'origine, ont les mêmes bits que celles du `.Track`, dans le même ordre

#### Scenario: Piste déjà convertie

- **WHEN** le convertisseur est relancé alors que la courbe existe
- **THEN** il n'écrit rien et sort avec un code d'erreur

### Requirement: Le jeu n'utilise plus les fichiers .Track

Le jeu, son contenu et sa livraison MUST ne contenir ni fichier `.Track` ni lecteur de ce format. Les originaux restent dans `RacingGameOriginal/`, où seuls les outils les lisent.

Source : décision 4 de l'auteur

#### Scenario: Sortie neuve

- **WHEN** le jeu est compilé dans un dossier de sortie vide et qu'une course est lancée
- **THEN** la sortie ne contient aucun `.Track` et les trois pistes se chargent

### Requirement: L'origine d'une piste est figée

L'origine du monde d'une piste SHALL être lue dans sa donnée et ne pas dépendre des points de la courbe. Pour les trois pistes, elle est égale au bit près à celle calculée jusqu'ici.

Source : `RacingGame.Gameplay/Track/RaceTrackLayout.cs:309-319` ; `design.md`, décision 5

#### Scenario: Point extrême déplacé

- **WHEN** le point le plus éloigné d'une piste est déplacé vers l'extérieur
- **THEN** le terrain, le sol de ville et les points de route hors de la zone touchée gardent leur place dans le monde
