# ADR-0051: OpenSpec plans the work of the game

- **Status**: Accepted
- **Date**: 2026-12-23
- **Source**: this chantier, `ai-agent/tasks/rgce-openspec-adoption-tasks.md` (decisions D1 to D3 and points P1 to P6, approved by the author on 2026-12-23)

## Context

The engine adopted OpenSpec 2.4.2 on 2026-12-22 (`CasaEngine/docs/tasks/openspec-adoption-tasks.md`). The game planned its work in `ai-agent/tasks/`, had no `AGENTS.md`, and kept its working rules in `ai-agent/HANDOVER.md` §5, partly out of date. The author asked for the game to follow the engine.

## Decision

- New work of more than one commit is an OpenSpec change in `openspec/changes/<id>/`. Existing plans stay in `ai-agent/tasks/`.
- OpenSpec is set up for Claude Code, Codex and GitHub Copilot, without the Copilot cloud agent, with its skills in the repository.
- The artifacts are written in French; structural headings and SHALL/MUST stay in English.
- The agents' rules live in a short `AGENTS.md`, imported by `CLAUDE.md` and completed by `openspec/config.yaml`.
- `openspec/specs/` describes the current behaviour, starting with `race-camera`, `race-rendering`, `screens-and-hud` and `asset-cooking`. A spec that describes what a `Proposed` ADR introduced says so and does not accept the ADR.
- The game's `openspec/` and the engine's are independent. A game change that needs the engine names the engine change and waits for its archive.

## Consequences

- A behaviour change goes with a spec delta, so the specs stay true.
- On Windows the Claude Code skills are copies of `.agents/skills/`. `openspec update` regenerates both; they are not edited by hand.
- `ai-agent/README.md` remains the index of the plans that predate OpenSpec; `ai-agent/HANDOVER.md` remains the handover.
- Behaviours outside the four specs are not specified until a change touches them.
