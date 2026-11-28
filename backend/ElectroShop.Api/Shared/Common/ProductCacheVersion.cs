namespace ElectroShop.Api.Shared.Common;

public sealed class ProductCacheVersion
{
    private long _value;
    public long Value => Interlocked.Read(ref _value);
    public void Invalidate() => Interlocked.Increment(ref _value);
}
