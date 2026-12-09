# Implementation plan

## Environment
- Empty workspace; .NET SDK 10.0.401 / runtime 10.0.12 detected.
- SQL Server 17.0.1155.3 and sqlcmd available; integrated connection verified outside the initial sandbox network restriction. No existing database modified.
- Git initialized in this previously empty workspace; commits recorded at the end of implementation.
- Windows Application Control blocked local DLLs/executables with 0x800711C7. No security policy changed.

## Acceptance and phases
- [x] 1. Solution: four production projects, two xUnit projects, dependency boundaries; restore/build passed.
- [ ] 2. Domain and database: explicit state transitions, Fluent API, rowversion, indexes, initial migration; SQL Server validation.
- [ ] 3. Identity/JWT: roles, login, me, password, logout, administrative provisioning and token invalidation.
- [ ] 4. Assets, employees, departments, categories: validated CRUD, pagination and authorization.
- [ ] 5. Assignments, returns, transfers, maintenance: atomic changes, preserved history, concurrent update protection.
- [ ] 6. Dashboard from SQL queries and immutable audit log.
- [ ] 7. Responsive Portuguese UI: login, all modules, forms, filters, errors and API integration.
- [ ] 8. Domain/application tests; SQL Server integration tests, security and build checks.
- [x] 9. README and eight study/reference documents reflecting actual code; validation report records pending execution honestly.

Phases 2–8 have source implementations and applicable verification attempts. Their acceptance boxes remain open because Windows blocked runtime/EF/HTTP checks. Independent work continued under the environmental-blocker rule; no phase with a blocked check is claimed fully accepted.

| Phase | Evidence / outstanding acceptance |
|---|---|
| 2 | Entity rules, mappings, initial SQL/migration/snapshot implemented. SQL schema checks passed in an exclusive disposable database. EF snapshot equivalence and migration application remain blocked. |
| 3 | Identity/JWT, permissions, provisioning and revocation implemented. Runtime authentication checks blocked. |
| 4 | Asset and directory services, Controllers and UI implemented. HTTP persistence checks blocked. |
| 5 | Domain rules, serializable transaction filter, indexes and rowversion implemented. 22 domain cases passed in an earlier run; final runner load blocked. Concurrent HTTP/EF scenarios await execution. |
| 6 | SQL projections and append-only history implemented. SQL schema checks passed; authenticated API query checks blocked. |
| 7 | All requested UI modules wired to Fetch; nine ES Modules parsed. Login visually inspected in desktop and 390×844; required fields and no mobile horizontal overflow verified. Authenticated screens await a running API. |
| 8 | 31 unit cases and six SQL integration scenarios implemented. Earlier unit run: 22 passed, 9 blocked by DLL load. Final attempt: runner blocked before discovery, zero tests executed. Dependency vulnerability query clean after Pkcs patch. |

## Relational design
Category and Department have many Assets. Department has many Employees. Asset has many Assignments, Movements and Maintenances. Assignment links an Employee, with at most one active assignment per Asset. At most one open Maintenance per Asset. ApplicationUser (Identity) optionally links an Employee, uniquely. AuditLog stores actor, operation, entity and id, without payloads. Restrict deletes; filtered unique indexes for optional serials and active records; rowversion on mutable records. All aggregate changes and audit entries commit together via EF SaveChanges transactions.

## Decisions
- No refresh token: 15-minute access token held in browser memory. Identity security stamp checked on every request; logout/password changes revoke existing sessions.
- New dedicated databases only for automated checks; migration commands require an explicit operator decision. No auto migration on normal startup.
- No demo records on startup. Empty states guide initial registration.
- Optional CSV/suppliers/warranty/cost report/detailed field history remain study exercises.
- Initial migration uses EF-generated SQL and frozen shadow metadata because Windows blocked the scaffolder's assembly scan. Snapshot equivalence is a mandatory outstanding gate before applying migrations.
- Authentication uses a separate limited SQL runtime identity; setup scripts contain no SQL login passwords and do not create server logins automatically.
- Final completion is pending the runtime gates listed in docs/VALIDATION.md. No fake data or mock API was added to simulate success.
