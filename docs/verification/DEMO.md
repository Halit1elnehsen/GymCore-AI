# GymCore AI demo data

The application never seeds data automatically. The explicit scenario command is:

```powershell
.\src\GymCore.Presentation\bin\Debug\net10.0-windows\GymCore.Presentation.exe --seed-demo --confirm-demo-only-data
```

Both arguments are required together. The program validates that the requested and actual PostgreSQL database are named `gymcore`. It then counts all five business tables and proceeds only when every table is empty. A database with even one row is refused without update or deletion. The seed writes all rows in one application unit-of-work transaction; a failure rolls the transaction back.

The synthetic scenario contains three members with no phone numbers or email addresses; three sample plans; one currently active partially paid membership; one membership nearing expiry; one upcoming membership; two payments; and one closed check-in/out visit. Dates are computed from the salon clock at execution time. Domain factories enforce the same entity constraints as normal application flows. Re-running against the now-populated database is refused, so no duplicate or existing records can be changed.

The current `gymcore` database already contains demo memberships and is therefore intentionally not seeded or modified. Seeder policy tests verify missing confirmation, wrong requested/actual database, any non-empty table, and the approved empty-gymcore case. Scenario tests verify counts, relative dates, partial payment, synthetic contact-free members and a closed visit. Existing `gymcore` records were not reset or changed for this verification.

No API key, password, or connection string belongs in this document. The database and Gemini settings are read from environment variables.
