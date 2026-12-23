# Spec Delta

## MODIFIED Requirements

### Requirement: Le monde de course est rendu en HDR linéaire

Le monde de course SHALL être rendu en `LinearHdr`, avec la courbe de tons `AcesApprox`, une exposition de 0,9 et l'anticrénelage FXAA, sans bloom ni SSAO. L'option `--color-pipeline legacy` de l'hôte du banc SHALL remettre la chaîne de couleur aux valeurs par défaut du moteur.

Source : `RacingGame.Gameplay/Race/RaceWorldTemplates.cs`, `RacingGameCasaEngine/Content/Worlds/Race/*.world`, `RacingGameCasaEngine/Program.cs`, `CasaEngine/CasaEngine/Framework/Rendering/RenderPipeline.cs` (ADR-0018, ADR-0032)

#### Scenario: Lancement sans option de couleur

- **WHEN** le jeu charge une course dans le lanceur standard, dans Play, ou dans l'hôte du banc sans `--color-pipeline`
- **THEN** la scène passe par la courbe ACES à l'exposition 0,9
- **AND** l'interface, composée ensuite, ne la subit pas

#### Scenario: Mode legacy

- **WHEN** l'hôte du banc est lancé avec `--color-pipeline legacy` et charge une course
- **THEN** le monde est rendu par la chaîne `Legacy` du moteur, sans courbe de tons, avec les mêmes matériaux et la même lumière

#### Scenario: Valeur inconnue

- **WHEN** l'option reçoit une autre valeur que `legacy` ou `linear`
- **THEN** le lancement échoue avec un message qui nomme la valeur reçue
