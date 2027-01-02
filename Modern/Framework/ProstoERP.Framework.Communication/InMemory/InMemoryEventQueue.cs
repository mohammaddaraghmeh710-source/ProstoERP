using System.Collections.Concurrent;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProstoERP.Framework.Communication.InMemory.Options;

namespace ProstoERP.Framework.Communication.InMemory;

/// <summary>
/// Bounded work queue behind <see cref="InMemoryClient" />, drained by a fixed pool of dedicated threads
/// (see <see cref="InMemoryBusOptions.MaxConcurrency" />, 50 by default).
/// <para>
/// Two properties matter here. First, the threads are created once at startup and never grow, so a flood of
/// events costs queue entries instead of threads and can no longer exhaust the server. Second, the threads are
/// our own — not thread-pool threads — so event handlers never compete with ASP.NET for request-serving threads,
/// and producers hand work over with a non-blocking <see cref="TryEnqueue" /> that costs the API call nothing.
/// </para>
/// </summary>
public sealed class InMemoryEventQueue : IHostedService, IDisposable
{
    private readonly int _capacity;
    private readonly ILogger<InMemoryEventQueue> _logger;
    private readonly BlockingCollection<Func<Task>> _queue;
    private readonly Thread?[] _workers;
    private int _pendingCount;
    private long _droppedCount;
    private bool _started;
    private int _unstartedWarningLogged;

    public InMemoryEventQueue(ILogger<InMemoryEventQueue> logger, IOptions<InMemoryBusOptions> options)
    {
        _logger = logger;
        var value = options.Value;
        _capacity = value.ResolveQueueCapacity();
        _queue = new BlockingCollection<Func<Task>>(new ConcurrentQueue<Func<Task>>(), _capacity);
        _workers = new Thread?[value.ResolveMaxConcurrency()];
    }

    /// <summary>Number of handler invocations currently queued or running.</summary>
    public int PendingCount => Volatile.Read(ref _pendingCount);

    /// <summary>Number of events dropped so far because the queue was full.</summary>
    public long DroppedCount => Interlocked.Read(ref _droppedCount);

    public void Dispose()
    {
        _queue.Dispose();
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        for (var i = 0; i < _workers.Length; i++)
        {
            var index = i;
            var worker = new Thread(() => RunWorker(index))
            {
                // Background threads never hold up process exit, and a below-normal priority keeps event
                // handling from stealing CPU from the threads serving API requests.
                IsBackground = true,
                Priority = ThreadPriority.BelowNormal,
                Name = $"prostoerp-inmemory-bus-{index}"
            };
            _workers[i] = worker;
            worker.Start();
        }

        Volatile.Write(ref _started, true);

        _logger.LogInformation("In-memory bus started with {Workers} dedicated threads and a queue capacity of {Capacity}.",
            _workers.Length, _capacity);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Stops accepting new work and gives the threads a chance to drain what is already queued, bounded by the
    /// host shutdown timeout. The threads are background threads, so shutdown is never blocked by them.
    /// </summary>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        _queue.CompleteAdding();

        foreach (var worker in _workers)
        {
            if (worker is null || !worker.IsAlive)
                continue;

            if (cancellationToken.IsCancellationRequested)
                break;

            try
            {
                worker.Join(TimeSpan.FromSeconds(1));
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Failed to join in-memory bus thread {Worker} during shutdown.", worker.Name);
            }
        }

        if (PendingCount > 0)
            _logger.LogWarning("In-memory bus stopped with {Pending} event(s) still queued.", PendingCount);

        return Task.CompletedTask;
    }

    /// <summary>
    /// Hands work to the queue without ever blocking the caller — this runs on the API request path, so it must
    /// cost nothing. Returns false when the queue is full or the bus is shutting down; the caller logs the drop.
    /// </summary>
    public bool TryEnqueue(Func<Task> work)
    {
        ArgumentNullException.ThrowIfNull(work);

        WarnIfWorkersNotStarted();

        try
        {
            // TryAdd with no timeout returns immediately instead of waiting for a free slot.
            if (_queue.TryAdd(work))
            {
                Interlocked.Increment(ref _pendingCount);
                return true;
            }
        }
        catch (InvalidOperationException)
        {
            // Raised when the queue is completed or disposed (shutdown in progress).
            return false;
        }

        Interlocked.Increment(ref _droppedCount);
        return false;
    }

    /// <summary>
    /// Work accepted before <see cref="StartAsync" /> is only drained once the threads come up, and if this
    /// instance is never started as a hosted service it is drained by nobody — the queue silently swallows
    /// every event handed to it. That is a wiring mistake (a queue resolved from a provider the host does not
    /// run), so it is reported loudly, once, rather than left to look like a working bus.
    /// </summary>
    private void WarnIfWorkersNotStarted()
    {
        if (Volatile.Read(ref _started))
            return;

        if (Interlocked.Exchange(ref _unstartedWarningLogged, 1) != 0)
            return;

        _logger.LogError(
            "An event was queued on an in-memory bus whose worker threads have not started. If this instance was " +
            "never registered as a hosted service (for example because it came from a temporary service provider " +
            "built with BuildServiceProvider), nothing will ever drain this queue and the events are lost.");
    }

    /// <summary>
    /// One dedicated worker thread. It blocks on the queue while idle (costing no CPU and no thread-pool thread),
    /// runs one handler at a time, and swallows every failure so a bad event can never take the thread — or the
    /// process — down.
    /// </summary>
    private void RunWorker(int index)
    {
        try
        {
            // Blocks until an item is available; ends once the queue is completed and drained.
            foreach (var work in _queue.GetConsumingEnumerable())
                try
                {
                    // The handler is awaited on this thread on purpose: it keeps the whole invocation inside the
                    // pool of dedicated threads, so concurrency stays capped at the configured worker count.
                    work().GetAwaiter().GetResult();
                }
                catch (Exception e)
                {
                    _logger.LogError(e, "In-memory bus thread {Worker} failed to process a queued event.", index);
                }
                finally
                {
                    Interlocked.Decrement(ref _pendingCount);
                }
        }
        catch (ObjectDisposedException)
        {
            // Shutting down.
        }
        catch (Exception e)
        {
            _logger.LogCritical(e, "In-memory bus thread {Worker} stopped unexpectedly.", index);
        }
    }
}
