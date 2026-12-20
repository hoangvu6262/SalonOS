# Backend instructions

These instructions extend `../AGENTS.md`. Follow `../docs/tech/project-structure.md`, `../docs/tech/backend/clean-architecture.md`, and relevant rules in `../docs/tech/coding-conventions.md`.

## Architecture and organization

- Use .NET 10 and Clean Architecture in the TempoDesk-style modular monolith. Api, Application, Domain, and Infrastructure are separate projects; Worker and DocumentProcessing exist only when required by real behavior.
- Dependencies point inward: Domain has no project/framework dependencies; Application depends only on Domain; Infrastructure implements Application abstractions and may depend on Application and Domain; Api depends on Application and references Infrastructure only at the composition root for DI. Worker may depend on Application and Infrastructure, and DocumentProcessing on Application, when needed.
- Organize Domain by business feature and Application as `<Feature>/<UseCase>/`. Align API contracts/controllers and Infrastructure adapters, repositories, mappings, and queries with their feature. A use case contains only the request/command/query, handler, result, and validation it needs; do not create empty files or one oversized service for a module.
- Domain owns entities, value objects, invariants, and domain rules. Application owns use-case orchestration, transactions through abstractions, and business authorization. Define abstractions in the consuming layer and implement them in Infrastructure or the appropriate adapter.
- Keep controllers and worker handlers thin: map transport/job input, invoke Application use cases, and map results. Workers reuse use cases rather than duplicating API logic. Keep HTTP DTOs separate from persistence entities and never return EF entities directly.
- Keep EF Core, DbContext, SQL, generated persistence models, and external SDKs out of Domain and Application. Controllers must not access DbContext or repository implementations. Infrastructure owns persistence entities/mappings and external adapters; mappers belong there when needed. Prefer purpose-specific aggregate repositories and separate reporting query paths over a forced generic repository.
- MediatR, AutoMapper, and CQRS libraries are optional; use-case organization does not require them.

## Database First and authorization

Versioned SQL scripts own the schema. After SQL changes, synchronize explicit EF entities and mappings in Infrastructure. Persistence and Domain models need not match one-to-one. Scaffolding is optional reference output; do not manually edit generated files. Never use EF Code First migrations, `Database.Migrate()`, `EnsureCreated()`, or runtime schema creation. See `../docs/tech/database/database-first.md` and `../database/AGENTS.md` for database work.

For every use case, enforce authenticated organization membership, selected branch/record scope where applicable, stable permission codes, and organization feature availability. Never authorize by a fixed role display name, trust organization/branch IDs from the client, or rely on controller/UI checks alone. Preserve tenant filters and constraints in reads, writes, and relationships; audit security-sensitive changes when required.

## Verification

Run targeted `dotnet` build/tests for affected projects first. Verify project-reference direction; unit test Domain and Application rules; integration test persistence and permissions against a real database when affected; and test API contracts, access boundaries, cross-organization isolation, constraints, concurrency, and scheduling conflicts as relevant. Add business tests with each feature.
