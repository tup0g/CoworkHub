using System.ComponentModel.DataAnnotations;

namespace CoworkHub.Core.Models;

/// <summary>Учасник (резидент) коворкінгу, який бронює кімнати.</summary>
public class Member
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Вкажіть ім'я та прізвище")]
    [StringLength(80, MinimumLength = 3, ErrorMessage = "Ім'я має містити від 3 до 80 символів")]
    [Display(Name = "Ім'я та прізвище")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Вкажіть email")]
    [EmailAddress(ErrorMessage = "Невірний формат email")]
    [StringLength(120)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Тариф")]
    public MembershipTier Tier { get; set; } = MembershipTier.Basic;

    public List<Booking> Bookings { get; set; } = new();
}
