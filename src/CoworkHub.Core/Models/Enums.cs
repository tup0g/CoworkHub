using System.ComponentModel.DataAnnotations;

namespace CoworkHub.Core.Models;

/// <summary>Тариф учасника коворкінгу.</summary>
public enum MembershipTier
{
    [Display(Name = "Базовий")] Basic = 0,
    [Display(Name = "Преміум")] Premium = 1
}

/// <summary>Стан бронювання.</summary>
public enum BookingStatus
{
    [Display(Name = "Активне")] Active = 0,
    [Display(Name = "Скасоване")] Cancelled = 1
}
