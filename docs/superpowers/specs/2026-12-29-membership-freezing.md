# Membership freezing and payment corrections

User approved the feature and chose actual elapsed days for early release.

- One shared WinForms UI. Remove only navigation glyphs and preserve the logo.
- Payment reloads the selected membership before calculating balance. Paid or cancelled rows show an explicit dialog. Existing service transactions enforce amount/balance correctness.
- Freeze dates are salon calendar dates. Start is inclusive and end exclusive. Start cannot be past, must be inside a currently valid membership, and reason is 1–300 trimmed characters. Only one outstanding scheduled/active freeze per membership.
- Reserve the entire extension on scheduling. Check every other noncancelled membership under the member lock. Reject overlap without changing any row.
- On early release use max(0, min(today,end)-start) days. Return unused extension. Same-day release adds zero days. Historical records remain. Completed freezes expire automatically, with full extension retained.
- Reject freezing an inactive member or a member with an open visit. Frozen periods deny check-in with a specific explanation. Other billing rules remain.
- Add membership_freezes and no business-data rewrites. Migration is reviewed, tested on owned schemas, and backed up before production application.
- No real member writes in functional tests. Update reports and diagrams, publish only the alternative branch. DevExpress/main remain preserved.
