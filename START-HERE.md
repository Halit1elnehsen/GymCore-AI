# GymCore AI — Codex handoff

This package contains the approved project documents; it is not application source code. The user approved design v1.0 and the four-day Master Plan on 11 December 2026. Work one authorized day at a time and stop for approval at each day boundary.

## First session

1. Read `AGENTS.md`, the approved design, `docs/design/APPROVAL-AND-REFERENCES.md`, both ER sources, and the four-day Master Plan.
2. Verify the Windows environment and current GitHub/local repository state without exposing credentials.
3. Start with `T01 — Day 1: Foundation`. Complete its subtasks in order, while allowing independent subtasks to continue when a dependency is blocked.
4. Ask before installing software or changing system settings. Record actual versions, commands, results, blockers and verified commits in `docs/verification/PROGRESS.md`.
5. Commit and push each successful, tested subtask using Conventional Commits. Never claim an incomplete or untested task is done.
6. At the end of Day 1, report the acceptance gate and stop. Wait for the user's approval before Day 2.

## Approved GitHub settings

- Repository: `GymCore-AI`
- Visibility: public
- Default branch: `main`
- Commit format: Conventional Commits
- Release target: `v1.0.0`

Do not commit API keys, passwords, connection strings, private package-feed credentials, real personal data, logs, or database dumps.

## Documents

- `docs/superpowers/specs/2026-12-11-gymcore-ai-design.md` — approved design v1.0.
- `docs/superpowers/plans/2026-12-11-gymcore-ai-master-plan.md` — four day-level tasks and 16 ordered subtasks.
- `docs/design/APPROVAL-AND-REFERENCES.md` — decision and authorization record; Sporsis is functional inspiration only.
- `docs/design/ER-DIAGRAM.md`, `.dot`, `.png` — canonical five-table ER model.
- `AGENTS.md` — task and safety instructions.
