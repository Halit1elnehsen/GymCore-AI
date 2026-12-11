# Environment verification

Date: 2026-12-11. Read-only checks only; no software or system settings were changed.

| Item | Observed | Status |
|---|---|---|
| Windows | Windows 11, build 26300 | Available |
| .NET SDK | 10.0.401 | Available |
| .NET Desktop workload | Visual Studio 18 Enterprise installation found with Managed Desktop workload component | Available; DevExpress integration not yet verified |
| Git | 2.56.0.windows.1 | Available |
| GitHub CLI | 2.101.0; authenticated user `Halit1elnehsen` | Available |
| PostgreSQL server | No PostgreSQL Windows service detected | Blocked pending approved setup |
| `psql` | Command unavailable | Blocked pending approved setup |
| DevExpress | NuGet config has only `nuget.org`; no DevExpress feed detected | License/feed and controls unverified |
| Gemini | `GEMINI_API_KEY` is not set in this process environment | API smoke test blocked |
| Repository | User-authorized public `Halit1elnehsen/GymCore-AI`, default branch `main` | Created; local Git initialization pending |

Commands and evidence are recorded in the Day 1 progress entry. Secret values were not read or recorded.
