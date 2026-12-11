using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using CoworkHub.Core.Models;

namespace CoworkHub.Web.Infrastructure;

/// <summary>Форматування значень для сторінок українською.</summary>
public static class Format
{
    public static string Money(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture) + " грн";
    public static string DateTime(DateTime value) => value.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
    public static string Date(DateOnly value) => value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
    public static string Time(DateTime value) => value.ToString("HH:mm", CultureInfo.InvariantCulture);

    public static string Duration(int minutes)
    {
        var h = minutes / 60;
        var m = minutes % 60;
        if (h == 0) return $"{m} хв";
        return m == 0 ? $"{h} год" : $"{h} год {m} хв";
    }

    public static string Name(Enum value) =>
        value.GetType().GetMember(value.ToString())[0].GetCustomAttribute<DisplayAttribute>()?.Name ?? value.ToString();

    public static string Tier(MembershipTier tier) => Name(tier);
    public static string Status(BookingStatus status) => Name(status);
}
