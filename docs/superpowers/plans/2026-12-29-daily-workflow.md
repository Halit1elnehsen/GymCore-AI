# Daily workflow presentation refinement

User explicitly requests fewer buttons with all existing actions retained.
- [x] Primary toolbars exactly match requested member/plan/membership/payment actions.
- [x] Context menus offer status-appropriate operations and preserve confirmations and guards.
- [x] Shared read-only details show memberships, payments and freeze history. Selected-member sale remains available in member details.
- [x] Remove redundant Refresh and Search buttons; navigation/mutation/filter/search continue reloading data.
- [x] Both live modes test menus, details, cancel/confirm, billing and freeze workflows.
- [x] Full unit/PostgreSQL regressions, installed setup/shortcuts and updated documentation/screens/deck.
- [ ] Secret scan, alternative branch push and prerelease. Preserve main and DevExpress.

No schema migration or core business rule change. A derived HasPendingFreeze DTO flag controls the menu for planned freezes.

