# GymCore AI Demo Preparation Implementation Plan

> **For agentic workers:** Execute the explicitly authorized independent preparation in this session, task by task. Do not use or redistribute DevExpress trial components. The user confirmed that the required development authorization is still unavailable.

**Goal:** Prepare a protected, consistent, idempotent `gymcore_demo` and verified service evidence; retain GUI acceptance as pending.

**Architecture:** Existing Clean Architecture + Modular Monolith. Application owns the blueprint and seeding policy, Infrastructure owns PostgreSQL metadata/locking, a DevExpress-free CLI is local preparation tooling.

**Tech Stack:** Existing C#/.NET 10, EF Core/Npgsql, PostgreSQL, Gemini, QuestPDF, xUnit. No new app framework or package version change.

**Spec:** `docs/superpowers/specs/2026-12-27-demo-preparation-design.md`.

## Global constraints

- No writes/reset/seed/migration against `gymcore` or `gymcore_test` during this preparation.
- Keep existing production/test name validators; add a separate exact-name demo entry point.
- No DevExpress full build, new UI assets, current GUI screenshots or GUI verification while authorization is absent.
- No member PII, credentials, environment values, vendor binaries or temporary output in Git.

## Review focus

1. Requested/actual DB mismatch must refuse before locks/writes.
2. Repeat seed and concurrent initializers must not duplicate rows or overwrite edits.
3. A nonempty unmarked schema must refuse without data changes.
4. Dates, payment sums and visits must agree with membership snapshots, validity and Istanbul time.
5. Tests/CLI must not lower production/test protection or create false GUI/PDF-button/AI-UI claims.

## D1 — Separate demo policy and synthetic blueprint

- [x] Add scenario/policy unit tests with exact 15-person/3-plan relationships, dates, balance and validation cases.
- [x] Implement Application scenario and one-transaction seeder using existing repository ports plus a demo metadata port.
- [x] Add separate exact-name demo DI registration and PostgreSQL metadata adapter. Run appropriate unit tests.

## D2 — Real isolated demo and integration evidence

- [x] Add CLI `prepare`: validate local target, create missing `gymcore_demo` with UTF-8/ICU tr-TR, migrate only that target, seed atomically, report aggregate readiness. Reuse secure local configuration without printing values.
- [x] Add demo-only integration fixture with owned-schema cleanup and tests for seed/rerun/concurrency, wrong DB, rollback, service CRUD/sale/payment/check-in/out and dashboard.
- [x] Run prepare twice; compare data fingerprints. Generate real aggregate PDF and verify it; test Gemini adapter with only authorized synthetic aggregates if configured.

## D3 — UX audit, report and publication

- [x] Complete source button/action inventory and record missing selection/reason/refresh/navigation behavior with paths. Do not label it a live GUI test.
- [x] Compare protected database snapshots after preparation; no production identities in public docs.
- [x] Update README, Master Plan, PROGRESS and final report with passed independent checks and explicit GUI/desktop-shortcut blockers.
- [x] Run security/diff/link checks; commit verified changes and push; verify remote. GUI completion remains pending.

Independent preparation published as `c89b29dd6e899e9b947953221dab8f4a9a6943d2`; GitHub README/tool/PDF blob hashes matched local files. The GUI/license acceptance scope remains open.
