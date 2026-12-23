# Spec Delta

## ADDED Requirements

### Requirement: Les données du jeu sont des assets typés

Les pistes, les règles de course, les couleurs, les textes d'aide, les temps de référence et les voitures SHALL être lus dans des assets `.typeddata` du catalogue. Le code MUST NOT garder de seconde copie de ces valeurs.

Source : `RacingGame.Gameplay/Race/RaceFrontEndCatalog.cs`, `CasaEngine/CasaEngine/Framework/Assets/Data/TypedDataAsset.cs` (ADR-0056, à écrire)

#### Scenario: Passage du code aux données

- **WHEN** les tables du code sont remplacées par les documents
- **THEN** chaque valeur utilisée est identique, bit à bit pour les nombres flottants, et le banc ne montre aucun écart

#### Scenario: Valeur modifiée

- **WHEN** le nombre de tours d'une piste est changé dans son document et le jeu relancé
- **THEN** la course compte ce nombre de tours sans recompilation

#### Scenario: Rechargement des scripts dans l'éditeur

- **WHEN** l'éditeur recharge les scripts du jeu
- **THEN** les données se relisent sans erreur

### Requirement: Le nombre de tours et les temps sont des nombres

Le nombre de tours SHALL être un entier et un temps de référence un nombre entier de millisecondes. Le jeu MUST NOT déduire une valeur d'un texte affiché.

Source : `RacingGame.Gameplay/GameFramework/RaceGameMode.cs`, `RacingGame.Gameplay/Race/RuntimeRaceSession.cs`

#### Scenario: Tours par piste

- **WHEN** une course démarre sur Beginner, Advanced ou Expert
- **THEN** elle compte 2, 3 ou 4 tours

#### Scenario: Affichage des temps

- **WHEN** les highscores ou le HUD affichent un temps de référence
- **THEN** le texte est le même qu'avant le passage aux données

### Requirement: Un document incorrect est signalé

Un document absent, illisible ou dont le nombre d'éléments ne correspond pas aux écrans SHALL produire une erreur qui nomme le document. Le jeu MUST NOT le remplacer par des valeurs cachées.

Source : `RacingGame.Gameplay/Race/RaceFrontEndCatalog.cs` (ADR-0056, à écrire)

#### Scenario: Couleur manquante

- **WHEN** le document des couleurs n'en contient que dix
- **THEN** le chargement échoue avec un message qui nomme ce document et le nombre attendu

### Requirement: Le cuiseur contrôle les données du jeu

Le cuiseur SHALL contrôler sans rien écrire que chaque document se lit, que ses nombres d'éléments sont corrects et que chaque monde cité est au catalogue.

Source : `scripts/RgceAssetCooker/Program.cs`

#### Scenario: Monde inconnu

- **WHEN** une piste cite un monde absent du catalogue
- **THEN** le contrôle sort en erreur et nomme la piste et le monde
