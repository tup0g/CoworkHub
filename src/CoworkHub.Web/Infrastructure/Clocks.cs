using CoworkHub.Core.Abstractions;

namespace CoworkHub.Web.Infrastructure;

public class SystemClock : IClock
{
    public DateTime Now => DateTime.Now;
}

/// <summary>Зафіксований час для UI-тестів (налаштування Clock:FixedNow).</summary>
public class FixedClock : IClock
{
    public FixedClock(DateTime now) => Now = now;
    public DateTime Now { get; }
}
