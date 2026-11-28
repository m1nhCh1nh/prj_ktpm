# ElectroShop

Monorepo for the five-person ElectroShop project (ASP.NET Core Web API + React SPA).

## Requirements
- .NET 10 SDK
- Node.js 20.19+ or 22.12+

## Run locally
1. Start the API: `cd backend` then `dotnet run --project ElectroShop.Api`.
2. Open Swagger at `http://localhost:5247/swagger`; `GET /health` checks that the API is up.
3. In another terminal, run `cd frontend`, `npm install`, then `npm run dev`.
4. Open the Vite app at `http://localhost:5173`. Copy `frontend/.env.example` to `.env.local` if the API URL differs.

The development API applies EF Core migrations to a local SQLite database at `backend/ElectroShop.Api/App_Data/electroshop.db` and seeds sample categories/products. Registration creates customer accounts; admin roles are not self-assignable.

## Database migrations (TV1)
From the repository root, run `dotnet tool restore`, then `dotnet ef migrations add <MigrationName> --project backend/ElectroShop.Api`. Only TV1 should add migrations or edit the model snapshot; team members should submit entity configuration changes for coordination.

## Team branches

| Member | Branch | Backend | Frontend |
| --- | --- | --- | --- |
| TV1 | `feature/tv1-catalog` | Catalog, auth, shared core | `features/catalog/`, `src/shared/` |
| TV2 | `feature/tv2-buildpc` | ProductBuilder | `features/build-pc/` |
| TV3 | `feature/tv3-checkout` | Checkout | `features/checkout/` |
| TV4 | `feature/tv4-orders` | OrderTracking | `features/orders/` |
| TV5 | `feature/tv5-admin` | Admin | `features/admin/` |

Use pull requests into `main`; do not push directly to `main`. See [AI_RULES.md](./AI_RULES.md) for module boundaries, shared contracts, API conventions, and business rules.

## First-run demo
- Catalog endpoints and registration/login are backed by SQLite.
- `Shared/Contracts/Fakes/` provides ready-to-use cross-module service fakes until each team module is implemented.
- Swagger has a JWT Bearer **Authorize** button. Register a customer from the UI or API and authorize with the returned access token.
- Replace the development JWT signing key through environment configuration before any non-development deployment.
