using ElectroShop.Api.Shared.Contracts;
using ElectroShop.Api.Shared.Data;
using Microsoft.EntityFrameworkCore;

namespace ElectroShop.Api.Modules.OrderTracking;

// Explicit demo-only seed: the caller supplies a real demo user, catalog product and computed totals.
// Never auto-seed orders for real customers; this does not adjust stock.
public sealed class OrderTrackingDataSeeder(AppDbContext db, IOrderLifecycleService lifecycle)
{
    public async Task<int> SeedDemoAsync(CheckoutRequest demoRequest, decimal subTotal,
        decimal discount, decimal vat, decimal shippingFee, CancellationToken ct = default)
    {
        var existing = await db.Set<Order>().AsNoTracking()
            .Where(x => x.UserId == demoRequest.UserId).OrderBy(x => x.Id)
            .Select(x => (int?)x.Id).FirstOrDefaultAsync(ct);
        return existing ?? await lifecycle.CreatePendingOrderAsync(demoRequest,
            subTotal, discount, vat, shippingFee, ct);
    }
}
