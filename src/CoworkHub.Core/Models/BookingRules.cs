namespace CoworkHub.Core.Models;

/// <summary>Числові правила бізнес-логіки бронювання (одне місце для всіх меж).</summary>
public static class BookingRules
{
    public static readonly TimeOnly OpeningTime = new(8, 0);
    public static readonly TimeOnly ClosingTime = new(22, 0);

    public const int SlotMinutes = 30;
    public const int MinDurationMinutes = 30;
    public const int MaxDurationMinutes = 8 * 60;

    /// <summary>Скасувати можна не пізніше ніж за 2 години до початку.</summary>
    public static readonly TimeSpan CancellationNotice = TimeSpan.FromHours(2);

    /// <summary>Знижка за довге бронювання діє від 4 годин включно.</summary>
    public const int LongBookingMinutes = 4 * 60;
    public const decimal LongBookingDiscount = 0.10m;
    public const decimal PremiumDiscount = 0.20m;

    /// <summary>Максимум активних майбутніх бронювань на одного учасника.</summary>
    public static int MaxActiveBookings(MembershipTier tier) => tier == MembershipTier.Premium ? 5 : 3;
}
