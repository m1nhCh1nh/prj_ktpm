namespace ElectroShop.Api.Modules.Checkout;

/// <summary>Khóa theo người dùng (striped) để hai lần bấm "Đặt hàng" cùng lúc không tạo hai đơn.</summary>
public sealed class CheckoutGate
{
    private readonly SemaphoreSlim[] _locks = Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    public async Task<IDisposable> EnterAsync(int userId, CancellationToken cancellationToken)
    {
        var gate = _locks[(uint)userId % (uint)_locks.Length];
        await gate.WaitAsync(cancellationToken);
        return new Releaser(gate);
    }

    private sealed class Releaser(SemaphoreSlim gate) : IDisposable
    {
        private int _released;
        public void Dispose() { if (Interlocked.Exchange(ref _released, 1) == 0) gate.Release(); }
    }
}
