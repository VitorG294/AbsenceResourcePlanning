# Railway deployment

The application is deployed as one Railway service with a PostgreSQL service. The API serves the built React client from the same origin. Railway provides HTTPS at the edge and assigns the API port through `PORT`; the container binds to that port.

## Create the Railway project

1. Create a Railway project and add a PostgreSQL service.
2. Add a service from this GitHub repository, using the repository root. Railway detects the root `Dockerfile` and builds both the client and API.
3. Generate a public domain for the application service. The client calls the API on the same origin.
4. Configure the application service variables:

| Name | Value |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | `Host=${{Postgres.PGHOST}};Port=${{Postgres.PGPORT}};Database=${{Postgres.PGDATABASE}};Username=${{Postgres.PGUSER}};Password=${{Postgres.PGPASSWORD}};SSL Mode=Prefer` |
| `Jwt__Key` | A private random signing key of at least 32 bytes |
| `Jwt__Issuer` | `AbsenceResourcePlanning` |
| `Jwt__Audience` | `AbsenceResourcePlanningClient` |

Use the exact PostgreSQL service name in place of `Postgres` if it differs. Keep credentials and signing keys in Railway variables; never commit them.

5. Set the service health-check path to `/health`. Railway supplies `PORT`; do not hardcode a production port.
6. Connect the GitHub repository to Railway and choose the deployment branch. Railway deploys on pushes to that branch; GitHub Actions CI runs separately and does not automatically gate Railway deployments.

The API applies EF Core migrations at startup. The database and application must be in the same Railway project/environment so the private PostgreSQL host resolves. The old SQL Server migrations were replaced with a PostgreSQL baseline because no Azure database had been deployed; there is no production data migration step.

## Local development and tests

The API keeps SQLite for integration tests. Production and CI use PostgreSQL. Set `ConnectionStrings__DefaultConnection` to a PostgreSQL connection string and configure the JWT values before running the API directly. In development, the Vite client calls `http://localhost:5091`; in the Railway build it calls the API on the current origin.

Railway plans and service limits can change. Review the current pricing and resource limits before deploying.
