# AssetControl — project rules

- C# / .NET 10, SQL Server, EF Core, Controllers, Identity and JWT. UI uses HTML, CSS and native JavaScript modules only.
- Domain has no external dependencies. Application depends only on Domain. Controllers call application services, never DbContext or repositories.
- Keep business transitions in domain methods, persistence in Infrastructure, DTOs at the HTTP boundary. Use English identifiers and Portuguese user-facing messages.
- Preserve history. Never hard-delete assets, assignments, maintenance or audit records. Never log credentials or tokens.
- Propagate CancellationToken; use bounded pagination, deterministic ordering, decimal money and UTC timestamps.
- Protect concurrency with SQL rowversion, unique filtered indexes and atomic SaveChanges. Test relational rules against a dedicated SQL Server database only.
- Do not commit secrets, build output or local databases. No public registration, JavaScript token storage, permissive CORS or mock production data. Same-origin JWT authentication uses an HttpOnly/Secure/Strict cookie and native ASP.NET Core CSRF validation.
- Update PLANS.md with actual checks and blockers. Never claim an unexecuted check passed.
- Do not modify existing databases or install privileged prerequisites without explicit authorization.

## Security by design

- Treat all browser inputs as untrusted. Enforce roles and resource ownership in the backend; UI visibility is not authorization.
- Keep DTOs explicit, bind only intended properties, validate domain transitions and bound input sizes and query pagination.
- Use parameterized EF queries and safe DOM text APIs. Never insert user data through HTML, executable attributes or dynamic code.
- Keep native CSRF validation on unsafe methods, including login/logout. Never bypass a failed security check to make a test pass.
- Apply least privilege to SQL runtime identities and CI permissions. Keep operational/migration privileges separate from application execution.
- Use secure defaults and defense in depth: HTTPS, protected cookies, generic errors, immutable history and atomic transactions.
- Check direct/transitive package advisories and publication candidates/history before release. Run scripts/check-publication.cjs with --history; keep detailed evidence only in ignored local directories.
- Document threat-model changes, regression tests, actual results and residual risks. Remote security services are not enabled merely by adding configuration files.

## Formatting and readability

- Follow .editorconfig: four spaces for C#, Allman braces, and two spaces for HTML, CSS and JavaScript. Use 120 columns as a readability reference; do not split literals or add artificial line breaks.
- Keep a blank line between constructors, methods and distinct member groups. Keep related properties together and preserve concise expressions when they are easier to read.
- Separate preparation, validation, queries, state changes, persistence and returns visually. Avoid multiple statements on one line or unnecessary blank lines within a single operation.
- Wrap long signatures, argument lists, initializers and LINQ chains so their structure is easy to follow. Keep imports consistent, with System directives first in C#.
- Separate test Arrange, Act and Assert stages with blank lines when applicable, without changing assertion order or test data.
- Preserve frontend semantics and layout. Keep one CSS declaration per line, separate functions and logical steps in JavaScript, and maintain the HTML hierarchy.
- Prefer clear names already established by the project, maintainability and ease of study. Add comments only for decisions that are not evident from the code.
- Limit formatting tools to hand-written sources. Do not edit generated files, migrations, third-party libraries or minified assets during a formatting review. Inspect the full diff and verify that literals, contracts and behavior remain unchanged.
