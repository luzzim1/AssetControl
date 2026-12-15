# Implementation plan

## Portfolio README reformulation — 2026-12-14

- Scope is documentation only: no application source/dependency/environment changes or license. After reviewing the README reformulation, the user explicitly authorized its commit and push to the existing GitHub repository on main; no force push or history rewrite.
- Checked production ProjectReference entries: API -> Infrastructure -> Application -> Domain, with no extra direct edges. Corrected the architecture guide and README diagrams to show direct compilation references rather than transitive type availability.
- Reframed the README around purpose, real modules, stack, technical decisions, local startup, grouped documentation and the author's supplied public profiles. Static technology badges carry no pipeline/coverage claims.
- Prepared docs/screenshots/README.md for six real screenshots; no images generated, copied from private evidence or linked before they exist. The current binary publication guard also blocks images, so future screenshot inclusion requires a separately reviewed narrow allowance; the guard remains unchanged.
- Moved detailed testing commands to docs/TESTING.md; kept SQL/migrations/provisioning in the local guide and moved the cookie/CSRF operational example to docs/API.md. No documented operational command is executed by this task.
- Reconciled stale Windows-blocker wording with available evidence: 09/12 attempts were blocked, while later 14/12 TRX prove 32 unit/22 SQL integration passes without skips and seven Chrome groups passed. Publication repeated build/unit/JS checks, not SQL/browser. No security-policy change is inferred and the runtime patch requirement remains.
- Validation completed: 35 relative links resolve; both Mermaid diagrams match the three direct csproj edges; all six technology badges returned HTTP 200/SVG; publication canaries/history passed for 111 candidates with zero findings; git diff --check passed. Only Markdown files changed, HEAD remains ddeafa0 and the index is unchanged. No functional tests or operational examples were rerun for these text changes.

## Authorized GitHub publication — 2026-12-14

- User authorized final preparation, Conventional Commits and push to https://github.com/luzzim1/AssetControl.git using main, preserving existing history. No license, new functionality, administrative changes, SQL operations or runtime installation.
- Remote inspection succeeded and returned no refs: the new repository was empty, with no conflicting history to merge. Configured origin and renamed local master to main without rewriting commits.
- Verified the existing configured author matches all five original commits and the repository owner's account name; preserved author settings and withheld email values from documentation.
- Created 3ef619a (security/session/asset-integrity corrections, tests and accumulated readability changes) and a74ce5a (publication guard, ignores, pinned workflow and Dependabot). Technical/security documentation is included in the final documentation commit. No synthetic or backdated history.
- Publication checks: strict NuGet-audited restore and Release build passed with zero warnings/errors; 32 unit tests, five auxiliary authentication checks and nine JavaScript module parses passed. SQL/browser results remain from the earlier audit; neither was rerun and no database was modified for publication.
- Guard canaries, candidate/history secret scanning and binary exclusion passed. Only the selected main branch is intended for push, without force, mirror, local tool refs, credentials, private files, installers or build output. Prior no-commit/no-push notes below are historical and superseded by this explicit authorization.
- No LICENSE is added by the owner's instruction. The portfolio remains source-only, with supported patched .NET/ASP.NET Core prerequisites; production is outside scope. Push outcome and remote/local HEAD equality are verified after the prepared commits, rather than claimed in advance here.

## Final source-only publication review — 2026-12-14

Historical pre-publication snapshot; the current authorization and delivery steps are recorded above.

- Current user scope supersedes the runtime-installation plan below: public GitHub portfolio sources only, no production deployment and no administrative Windows operations. Do not run the prepared installer helper or request elevation for installation. No commit or push authorized.
- Rechecked publication candidates, index, refs and all available Git content/message objects. Snapshot: 109 public candidates, 91 index entries, zero staged changes, five commits on master, 202 blobs/207 content-message objects. No binary/executable/archive in candidates or inspected blobs; downloaded installers and diagnostic material remain ignored under .local.
- Complementary redacted scan read 2,321 working files, compared three local credential values in memory and inspected 207 Git objects without unreadable files. No real credential match; no machine metadata match in public candidates or master history. Local tool refs remain private; Git author identity was preserved and values withheld.
- Fresh NuGet Audit completed for six projects including transitives, with zero query problems and zero vulnerable resolved package entries. Initial sandbox query attempts failed; only the successful no-restore query is treated as current evidence. No dependency version changed in this review.
- Expanded .gitignore and the publication guard to reject compiled binaries/packages; PE/ELF/ZIP canaries and history scan passed. Updated README/security/local prerequisites to require supported, patched .NET and ASP.NET Core runtimes (10.0.16 was current corrected .NET 10 patch), separately from SDK selection. No runtime bundled, upgraded or declared fixed.
- No application logic or SQL data changed; build/SQL/browser results are retained from the earlier audit, not claimed as rerun. Final opinion: source publication apt with caveats; incorporate corrections only with authorized commit, confirm public Git authorship, choose an open-source LICENSE and recheck selected branch before push. Production is outside scope and receives no approval.

## Authorized runtime update — 2026-12-14

Historical preparation only; superseded by the source-only scope above. Installation and F5 retest are no longer planned in this task.

- User authorized Microsoft .NET/ASP.NET Core 10.0.16 or later supported patch, preserving previous versions, Visual Studio/SQL/security settings and existing source changes; no commit/push.
- Baseline: x64 .NET/ASP.NET Core 10.0.12, SDK 10.0.401; global.json selects 10.0.401 with latestFeature. Runtime-only installation planned; no SDK/global.json change required.
- Microsoft release metadata confirms 10.0.16 as the supported security patch. Both x64 standalone installers downloaded from builds.dotnet.microsoft.com and verified against official SHA-512 plus valid Microsoft Authenticode signatures.
- Installation helper is prepared to temporarily select the documented .NET 10 installer retention option, restore its prior state in finally, preserve older runtimes and suppress automatic reboot. The first Windows elevation request returned cancellation before the helper started: no retention setting was changed and neither installer ran. Both frameworks remain 10.0.12; awaiting user participation for elevation. No success or F-02 remediation claimed.
- Pending: actual loaded-framework evidence, Release build, all unit/SQL integration tests, F5 validation with user participation as needed, security report/checklist retest and publication opinion.

## Security audit — 2026-12-14

- Scope: local source, all Git references/objects, ignored files, SQL Server test databases, HTTP and browser security, dependencies and publication readiness. No push, history rewrite, global OS/SQL changes or production data.
- Baseline preserved under ignored .local/security-audit-2026-12-14: Git status/refs/commits/staging inventory and source hashes. Existing user and formatting changes will not be reverted or committed.
- Initial restore and Release build passed (zero warnings/errors). Unit tests: 31 passed. Integration tests: 8 passed, 2 failed (concurrent assignment HTTP 500; audit-filter count assertion). Runtime is currently permitted; these are actual executions, not the earlier CodeIntegrity-blocked runs.
- Plan: threat/permission matrix → redacted working-tree/history secret scan → targeted static and SQL/browser tests → localized proven fixes and regression tests → dependency/CI review → final evidence matrix and separate source-publication/production opinions.
- Completed threat modeling, endpoint/role matrix, redacted working-tree/all-object Git scan, native security analysis, SQL runtime permission/TLS/isolation checks, dependency audit and real Chrome verification. No real credentials identified in publication candidates or inspected history; machine-specific setup details retained only in ignored evidence.
- Corrected six findings: vulnerable resolved packages, nested deadlock 1205 classification, asset/maintenance audit correlation, missing acquisition date, missing security headers on exception responses, and private machine metadata in public documentation. Existing assertions, roles, architecture, frontend appearance, migrations and history preserved.
- Final validation: Release build zero warnings/errors; 32 unit tests and 22 real SQL integration tests passed without skips; all seven browser groups passed; five auxiliary JS behavior tests and nine module syntax checks passed. NuGet Audit clean for resolved packages; native selected security analyzers emitted no diagnostics. Model snapshot check and full diff/publication checks recorded locally.
- Shared .NET/ASP.NET Core runtime remains 10.0.12, below the 10.0.16 security patch. It was not globally installed/changed; production is not approved. Runtime, SQL certificate validation, actual deployment configuration and capacity require operator action.
- Deprecated-package inventory identified five unique xUnit v2 IDs marked Legacy, repeated in both test projects; no vulnerability advisory was reported for them. Migration to xunit.v3 is an informational maintenance recommendation and was not performed. Final finding count: eight (two high, five low, one informational); six corrected/retested, runtime and test-framework maintenance remain open.
- Prepared least-privilege pinned GitHub Actions and weekly Dependabot; YAML and command sequence validated locally, including the full test suite on user-local LocalDB. The automatically created test instance was removed only after confirming no user databases or sessions. Remote Actions/CodeQL/Secret Scanning/Push Protection remain not executed/not verified; no remote or push.
- Public deliverables: root SECURITY.md; docs/SECURITY.md, THREAT-MODEL.md, SECURITY-CHECKLIST.md and SECURITY-AUDIT.md; updated README/local/authentication references; scripts/check-publication.cjs; AGENTS security-by-design guidance. Evidence, detailed scripts, diagnostics, screenshots and original private setup/rollback instructions remain ignored under .local/security-audit-2026-12-14.
- Opinions: public source apt with caveats within validated scope; production not apt until the remaining platform/deployment requirements are resolved. No commit created and no user change reverted.
- Closing checks: the repeated Release suite passed 32 unit/22 SQL integration tests without skips; publication canaries/history passed for 109 candidates. The complementary scan read 2,309 working files and 181 Git content/message objects, with no unreadable files or matched real credential values. SQL metadata confirmed zero remaining dedicated audit/test databases. Strict NuGet restore (NU1901–NU1904 as errors) and final YAML parsing passed; git diff --check reported no whitespace errors.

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
- No refresh token: 15-minute JWT in an HttpOnly/Secure/Strict cookie; native CSRF protects writes. `/api/auth/me` restores the session after reload. Identity security stamp is checked on every request; logout/password changes revoke existing sessions.
- New dedicated databases only for automated checks; migration commands require an explicit operator decision. No auto migration on normal startup.
- No demo records on startup. Empty states guide initial registration.
- Optional CSV/suppliers/warranty/cost report/detailed field history remain study exercises.
- Initial migration uses EF-generated SQL and frozen shadow metadata because Windows blocked the scaffolder's assembly scan. Snapshot equivalence is a mandatory outstanding gate before applying migrations.
- Authentication uses a separate limited SQL runtime identity; setup scripts contain no SQL login passwords and do not create server logins automatically.
- Final completion is pending the runtime gates listed in docs/VALIDATION.md. No fake data or mock API was added to simulate success.

## Formatting and readability review — 2026-12-09

- Scope restricted to whitespace, line wrapping, import ordering and permanent readability guidance; no functional or architectural refactoring.
- Initial Git state: clean at 70394c5. Baseline Release build: zero warnings/errors; unit tests: 31 passed; integration: six failures during fixture initialization because Windows blocked Infrastructure (0x800711C7).
- Reviewed all 38 hand-written C# files, nine frontend ES modules, one JavaScript verification script, HTML and both CSS files. Updated .editorconfig and AGENTS.md. Generated migrations, SQL, dependency versions and security configuration were preserved.
- Static checks passed: Roslyn tokens/literals/comments unchanged after normalizing namespace import order; JavaScript AST/comments unchanged; HTML tags/attributes/text unchanged; both CSS files byte-identical; dotnet format and Prettier checks passed.
- Final Release build: zero warnings/errors. Final unit test run: Windows blocked the test assembly before discovery, zero tests executed. Final integration run: four passed; two failed with HTTP 500 (concurrent assignment response and dashboard query). These issues were recorded separately and not fixed in this formatting-only task.
- No style commit was created because the requested condition that all applicable checks pass was not met. All changes remain available for review in the working tree.
- See docs/FORMATTING-REVIEW.md for the comparison and examples, and docs/FORMATTING-FINDINGS.md for the issues requiring a separate technical review.

## Windows CodeIntegrity investigation — 2026-12-09

- Read-only OS investigation confirmed the original 16:18:07 block: events 3033/3077 and correlated 3089 identify unsigned AssetControl.API.dll and VerifiedAndReputableDesktop policy [policy identifier retained only in ignored evidence]. Its policy hash matches the .cip on disk, and the event's flat SHA-256 matches the actual Debug DLL.
- Smart App Control state is 1 and user-mode Code Integrity enforcement is 2. No security settings, policies, certificates, source files or database were changed; existing binaries were not rebuilt or signed.
- Terminal launch tests on existing EXE and dotnet DLL entry points both failed: Debug blocked API.dll; Release blocked Domain.dll. All reproduced the same policy/0x800711C7 and generated fresh 3077 events. Temporary process-only configuration was restored; no database requests were sent.
- SDK 10.0.401, x64 runtime 10.0.12 and Visual Studio Community 2026 18.10 were detected. Project/runtime metadata targets net10.0; no SDK-selection override was found.
- CiTool policy enumeration returned 0x80070005 because this Windows token is not elevated; eight .cip files are present, but their complete enforcement inventory was not inferred from presence alone. HelpDeskPro events are not retained in the available log, whose oldest record is from 2026-12-08 21:36:51.
- Raw XML, signature metadata, launch results and diagnosis are stored only in the ignored .local/codeintegrity-diagnostic folder. Permanent options were presented for explicit selection/authorization, with no policy or security change performed.

## Local development configuration — 2026-12-09

- Identified localhost/MSSQLSERVER and created only the new AssetControl application database. Debug EF snapshot check passed; InitialCreate migration applied and recorded in __EFMigrationsHistory.
- With two explicit authorizations, enabled contained database authentication (0→1), set AssetControl containment to PARTIAL, enabled mixed authentication (LoginMode 1→2) and restarted MSSQLSERVER. Existing SQL logins, including disabled sa, were preserved. No TCP/firewall or Windows security-policy change.
- Created a database-only runtime user and applied the existing runtime-permissions.sql role. Actual login verified: sysadmin=0, db_owner=0, CREATE TABLE=0, immutable audit permissions denied, SQL encryption TRUE. No other user databases exist on the instance, so cross-user-database denial could not be exercised against an existing catalog; master guest access remains the system default.
- Stored the runtime password, a JWT key from 64 random bytes and the random initial administrator password exclusively in User Secrets. Provisioned one administrator with audited existing command; temporary process provisioning variables were removed. Clipboard helper exposes no secret on stdout and was syntax-checked without executing its clipboard action.
- Actual Visual Studio F5/https startup verified. Final HTTPS login/me/logout and frontend resources plus all initial module reads returned HTTP 200 with TLS certificate validation enabled.
- Fixed only the dashboard aggregation translation exposed by first login: anonymous SQL projection/order before final Distribution DTO projection. Existing contracts and deterministic ordering preserved; no migration changes.
- Targeted SQL workflow test executed in its exclusive disposable database: dashboard/availability assertions passed, but test failed later at the audit-filter assertion (ApiWorkflowTests.cs:184). This is an open functional issue, not a passed test. Earlier concurrency issue was not retested.
- Release compiled with zero warnings/errors, but EF loading of the new Release API DLL still hit Windows 0x800711C7 (3033/3077). Debug build/test loading and F5 worked; no claim of permanent CodeIntegrity resolution.
- See docs/LOCAL-DEVELOPMENT.md for login instructions, exact privilege results, limitations and safe manual rollback. Existing formatting/user edits were preserved; no commit created.

## JWT cookie session and CSRF — 2026-12-09

- Root cause confirmed before edits: api.js kept the JWT only in a module variable, auth.js set it after login, and app.js unconditionally rendered login without calling /api/auth/me after a document reload.
- Added API-only HttpOnly/Secure/SameSite=Strict host cookie transport, native MVC antiforgery validation for all unsafe actions including login/logout, and a public no-store CSRF request-token endpoint. JWT generation, Identity, claims, roles, scope checks and per-request security-stamp revocation remain intact. No new package or migration.
- Login and /me return only SessionResponse (user and original expiry); cookie expiry matches JWT exp to the second. The frontend restores /me before rendering routes and stores no JWT in JavaScript or Web Storage. CSRF request tokens live only in memory and are discarded across identity changes. Logout and password changes remove the cookie after successful server operations.
- Updated existing integration clients to carry cookies and native CSRF. Added four SQL integration scenarios covering cookie attributes, expiry alignment, HTTP reload/navigation, token non-disclosure, CSRF failures, logout/replay revocation, invalid/expired JWTs and native Bearer compatibility.
- Added five frontend behavior tests using actual ES modules with simulated Fetch/timers: all five passed. All nine frontend modules parsed. Debug solution build passed with zero warnings/errors; changed tracked files passed whitespace checks.
- Runtime verification is blocked by Windows CodeIntegrity 0x800711C7: Release test assembly blocked before discovery; Debug integration fixture blocked loading Infrastructure (four scenarios reported failed without exercising their assertions); unit assembly blocked before discovery. Actual Visual Studio F5 also stopped at Infrastructure.dll before startup; event 3077 confirmed policy [policy identifier retained only in ignored evidence].
- No Windows security policy was changed or bypassed. Requested user-side release of the new assemblies; server/browser validation remains pending until Windows permits execution. This is not a passing integration run.
- Authentication/API/security/study documentation and README examples now describe cookies, CSRF, /me restoration and logout limitations. Prior unrelated audit/concurrency findings and existing user/formatting edits are preserved. No commit created.
