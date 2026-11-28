# ElectroShop - team coding rules

## Stack and run locations
- Backend: ASP.NET Core Web API on .NET 10, Entity Framework Core, SQLite, JWT Bearer, Swagger.
- Frontend: Next.js App Router, React, TypeScript, Tailwind CSS. All customer-facing copy is Vietnamese.
- Keep the repository as a monorepo. Run commands from `backend/` or `frontend/` as appropriate.

## Ownership and module boundaries
- TV1 owns `Program.cs`, `Shared/`, the `Product` entity, `AppDbContext`, root frontend routes, and `frontend/src/shared/`.
- TV1: `Modules/Catalog/` and `frontend/src/features/catalog/`.
- TV2: `Modules/ProductBuilder/` and `frontend/src/features/build-pc/`.
- TV3: `Modules/Checkout/` and `frontend/src/features/checkout/`.
- TV4: `Modules/OrderTracking/` and `frontend/src/features/orders/`.
- TV5: `Modules/Admin/` and `frontend/src/features/admin/`.
- Other members must not edit another member's module or locked core files without coordinating with TV1 first.
- Backend modules may reference their own code and `ElectroShop.Api.Shared.Contracts`; do not reference another module's implementation.
- Frontend features may import from their own feature and `src/shared/` only.
- Discuss contract or dependency changes with the team before implementation.

## API and security
- Use `ApiResponse<T>` for successful JSON responses. JSON uses camelCase; errors use RFC 7807 Problem Details.
- Frontend HTTP calls must use `@/shared/apiClient`; do not create another Axios client or use ad-hoc `fetch`.
- Authenticated requests use the shared JWT bearer interceptor. Never trust a client-supplied user ID; use the authenticated claims.
- Do not commit real credentials, production keys, tokens, or database files. The development JWT key is only for local development.
- Validate all input and enforce role-based authorization on protected endpoints.

## Business rules
- Price order: base price -> TV2 decorator add-ons -> TV3 discount -> TV1 VAT -> TV3 shipping fee.
- Only TV4's `InventoryUpdateObserver` adjusts stock when an order is confirmed/cancelled. Checkout must not change stock.
- Cross-module work goes through interfaces in `Shared/Contracts/`.

## Design and changes
- Implement each assigned GoF pattern explicitly through the relevant interface/abstraction.
- Register each module through its own `Add<Module>Module` service extension.
- Keep changes within your assigned files, follow existing naming and formatting, and add focused tests for new behavior.
- Before opening a PR, run `dotnet build backend/ElectroShop.sln` and `npm run build` in `frontend/`.

## Authorized integration changes on feature/tv5-admin-nextjs
- The user requested the Next.js migration and complete admin management, including categories, accounts and vouchers.
- This includes root routing, frontend dependencies, shared auth/session/cache integration, SQLite configuration and the AdminManagement migration.
- Keep other modules' implementation behind shared contracts. Orders remain explicitly marked development fixtures until TV4 is integrated.
