# ElectroShop

Monorepo starter for the five-person ElectroShop project (ASP.NET Core Web API + React SPA).

## Requirements
- .NET 10 SDK
- Node.js 20.19+ or 22.12+

## Run the scaffold
1. Start the API: `cd backend` then `dotnet run --project ElectroShop.Api`.
2. Open Swagger at `http://localhost:5247/swagger`; `GET /health` checks that the API is up.
3. In another terminal, run `cd frontend`, `npm install`, then `npm run dev`.
4. Open the Vite app at `http://localhost:5173`.

The `main` branch is the shared project scaffold: API/SPA projects, common response and contracts, fakes, folder ownership, and team rules. TV1's Catalog/Auth implementation is developed separately on `feature/tv1-catalog`.

## Team branches

| Member | Branch | Backend | Frontend |
| --- | --- | --- | --- |
| TV1 | `feature/tv1-catalog` | Catalog, auth, shared core | `features/catalog/`, `src/shared/` |
| TV2 | `feature/tv2-buildpc` | ProductBuilder | `features/build-pc/` |
| TV3 | `feature/tv3-checkout` | Checkout | `features/checkout/` |
| TV4 | `feature/tv4-orders` | OrderTracking | `features/orders/` |
| TV5 | `feature/tv5-admin` | Admin | `features/admin/` |

Use pull requests into `main`; do not push directly to `main`. See [AI_RULES.md](./AI_RULES.md) for module boundaries and shared contracts.
