namespace ProstoERP.Framework.Communication.InMemory.Options;

/// <summary>
/// Settings for the in-memory event bus worker pool, bound from the "InMemoryBus" section of appsettings.json.
/// </summary>
public class InMemoryBusOptions
{
    public const string SectionName = "InMemoryBus";

    /// <summary>
    /// How many dedicated threads the bus runs, i.e. how many event handlers may run at the same time. The threads
    /// are created once at startup and never grow, so a burst of events can no longer exhaust the server. Minimum 1.
    /// </summary>
    public int MaxConcurrency { get; set; } = 50;

    /// <summary>
    /// How many handler invocations may wait in the queue for a free thread. The API never waits on this queue:
    /// once it is full, further events are dropped with an error log instead of blocking the request or growing
    /// memory without a bound. Values below <see cref="MaxConcurrency"/> are raised to it.
    /// </summary>
    public int QueueCapacity { get; set; } = 10000;

    /// <summary>Send the failure email (to "LoggerEmail:Email") when a handler throws. Errors are always logged.</summary>
    public bool SendErrorEmails { get; set; } = true;

    /// <summary><see cref="MaxConcurrency"/> guarded against non-positive configuration values.</summary>
    public int ResolveMaxConcurrency() => Math.Max(1, MaxConcurrency);

    /// <summary><see cref="QueueCapacity"/> guarded so it is never smaller than the worker count.</summary>
    public int ResolveQueueCapacity() => Math.Max(ResolveMaxConcurrency(), QueueCapacity);
}
