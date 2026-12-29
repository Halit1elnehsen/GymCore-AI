# Membership Freezing Implementation Plan

**Goal:** Correct payments and implement recorded, safe membership freezes in the shared desktop UI.
**Architecture:** Extend Membership aggregate with history, transactional Application operations and additive EF Core migration.
**Tech Stack:** C#, WinForms, EF Core, Npgsql, PostgreSQL, Gemini, QuestPDF.
**Spec:** docs/superpowers/specs/2026-12-29-membership-freezing.md

## Tasks
- [x] Domain freeze history, dates and early-release tests.
- [x] Application member locking, overlap/open-visit guards and PostgreSQL integration tests.
- [x] Additive migration, review SQL and test upgrade with existing records.
- [x] Payment correction, no-balance messages, menu text and freeze controls.
- [x] Both modes live button tests, database fingerprints and regression suite.
- [x] Backup and migrate local data, build/setup, shortcuts and live installed checks.
- [x] Update diagrams, report/screens, security review, commit/push and release assets.

## Review focus
Future pending freezes, same-day release, adjacent periods, concurrent sales, cancelled membership, date overflow and open visits.
