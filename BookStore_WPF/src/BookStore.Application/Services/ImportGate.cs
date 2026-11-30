namespace BookStore.Application.Services;

public sealed class ImportGate
{
    public SemaphoreSlim Semaphore { get; } = new(1, 1);
}
