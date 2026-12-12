# Database migrations

Application DB schema changes are versioned SQL scripts managed by Evolve. Place scripts in this directory using Evolve's migration naming convention.

After applying a schema change, regenerate the corresponding EF Core context and entity types from PostgreSQL with Database First scaffolding. EF Core migrations are not used.

These scripts manage only the application-owned database. The corporate analytics schema is read-only and is not changed by this service.