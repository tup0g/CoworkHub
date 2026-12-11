using System.ComponentModel.DataAnnotations;

namespace CoworkHub.Core.Models;

/// <summary>Переговорна кімната коворкінгу.</summary>
public class Room
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Вкажіть назву кімнати")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "Назва має містити від 2 до 60 символів")]
    [Display(Name = "Назва")]
    public string Name { get; set; } = string.Empty;

    [Range(1, 50, ErrorMessage = "Місткість має бути від 1 до 50 осіб")]
    [Display(Name = "Місткість, осіб")]
    public int Capacity { get; set; }

    [Range(typeof(decimal), "1", "5000", ErrorMessage = "Ціна за годину має бути від 1 до 5000 грн")]
    [Display(Name = "Ціна за годину, грн")]
    public decimal HourlyRate { get; set; }

    [StringLength(300, ErrorMessage = "Опис не довший за 300 символів")]
    [Display(Name = "Опис")]
    public string? Description { get; set; }

    [Display(Name = "Доступна для бронювання")]
    public bool IsActive { get; set; } = true;

    public List<Booking> Bookings { get; set; } = new();
}
