# AssetControl — project rules

- C# / .NET 10, SQL Server, EF Core, Controllers, Identity and JWT. UI uses HTML, CSS and native JavaScript modules only.
- Domain has no external dependencies. Application depends only on Domain. Controllers call application services, never DbContext or repositories.
- Keep business transitions in domain methods, persistence in Infrastructure, DTOs at the HTTP boundary. Use English identifiers and Portuguese user-facing messages.
- Preserve history. Never hard-delete assets, assignments, maintenance or audit records. Never log credentials or tokens.
- Propagate CancellationToken; use bounded pagination, deterministic ordering, decimal money and UTC timestamps.
- Protect concurrency with SQL rowversion, unique filtered indexes and atomic SaveChanges. Test relational rules against a dedicated SQL Server database only.
- Do not commit secrets, build output or local databases. No public registration, browser token persistence, permissive CORS or mock production data.
- Update PLANS.md with actual checks and blockers. Never claim an unexecuted check passed.
- Do not modify existing databases or install privileged prerequisites without explicit authorization.
