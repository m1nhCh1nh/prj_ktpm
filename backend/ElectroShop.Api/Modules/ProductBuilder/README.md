# TV2 - ProductBuilder

Owns product factories, PC configuration Builder, pricing Decorators, and build preview/save endpoints. Use shared catalog contracts; do not modify the shared Product entity.

## Design patterns

| Pattern | Classes | Role |
| --- | --- | --- |
| Factory Method | `ProductFactory` → `LaptopFactory`, `SmartphoneFactory`, `ComponentFactory`; `ProductFactoryProvider` | Turns a `ProductDto` into `LaptopItem` / `SmartphoneItem` / `ComponentItem` with type-specific specs (socket, DDR, wattage, power draw) and the add-ons allowed for that type. |
| Builder | `IPcBuildBuilder`, `PcBuildBuilder`, `PcBuild`, `PcDirector` | Director assembles CPU → Main → RAM → VGA → PSU (→ SSD, case, cooler); each step checks compatibility with the parts already placed. `ConstructSuggested` builds the cheapest compatible office/gaming PC. |
| Decorator | `IProductPricing`, `BaseProductPricing`, `ProductPricingDecorator` → `WarrantyDecorator`, `ScreenProtectorDecorator`; `AddonCatalog` | Base price + add-on services, applied in a fixed order. Gold warranty = 5% of base price (min 199,000đ, rounded up to 1,000đ); screen protector = 250,000đ laptop / 150,000đ phone. |

Specs are parsed from product names and `SpecsJson` (`ComponentSpecParser`): explicit value in name → in specs → inferred from model/chipset. Unknown values become warnings, never silent passes.

## API

| Method | Route | Auth |
| --- | --- | --- |
| GET | `/api/build-pc/slots` | – |
| GET | `/api/build-pc/parts?slot=cpu\|mainboard\|ram\|vga\|psu\|storage\|case\|cooler&q=` | – |
| POST | `/api/build-pc/preview` (`{ cpuId, mainboardId, ramId, vgaId, psuId, storageId, caseId, coolerId }`) | – |
| GET | `/api/build-pc/suggest?profile=office\|gaming` | – |
| GET / POST / DELETE | `/api/build-pc/builds`, `/api/build-pc/builds/{id}` | Customer (own builds only, max 20) |
| GET | `/api/product-addons/{productId}` | – |
| POST | `/api/product-addons/quote` (`{ productId, addonCodes }`) | – |

Prices always come from the server. Incompatible builds cannot be saved.

## Integration notes

- New shared contract `IProductPricingService` (`Shared/Contracts/ProductBuilderContracts.cs`). TV3 should call `QuoteAsync(productId, addonCodes)` in checkout instead of trusting a client-sent surcharge; `AddonServicesSummary` fits the existing `CartItemDto`.
- Table `PcBuilds` (FK `Users`, cascade) via migration `ProductBuilderPcBuilds` — needs TV1 review because migrations/snapshot are core files.
- `Program.cs`: one line `AddProductBuilderModule()` — needs TV1 review.
- Tests: `dotnet test backend/ElectroShop.ProductBuilder.Tests` (factory/spec parsing on real catalog names, decorators, builder/director).
