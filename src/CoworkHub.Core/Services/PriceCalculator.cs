using CoworkHub.Core.Models;

namespace CoworkHub.Core.Services;

/// <summary>
/// Фіча «Розрахунок вартості»: ціна = ставка × години, мінус знижки.
/// Знижка 10 % за бронювання від 4 годин, 20 % для тарифу «Преміум»; знижки додаються.
/// </summary>
public class PriceCalculator
{
    public decimal Calculate(decimal hourlyRate, int durationMinutes, MembershipTier tier)
    {
        if (hourlyRate <= 0)
            throw new ArgumentOutOfRangeException(nameof(hourlyRate), "Ставка має бути додатною");
        if (durationMinutes <= 0)
            throw new ArgumentOutOfRangeException(nameof(durationMinutes), "Тривалість має бути додатною");

        var basePrice = hourlyRate * durationMinutes / 60m;
        var discount = 0m;
        if (durationMinutes >= BookingRules.LongBookingMinutes)
            discount += BookingRules.LongBookingDiscount;
        if (tier == MembershipTier.Premium)
            discount += BookingRules.PremiumDiscount;

        return Math.Round(basePrice * (1 - discount), 2, MidpointRounding.AwayFromZero);
    }
}
