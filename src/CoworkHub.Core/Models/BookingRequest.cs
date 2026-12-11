using System.ComponentModel.DataAnnotations;

namespace CoworkHub.Core.Models;

/// <summary>Дані форми створення бронювання.</summary>
public class BookingRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть кімнату")]
    [Display(Name = "Кімната")]
    public int RoomId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Оберіть учасника")]
    [Display(Name = "Учасник")]
    public int MemberId { get; set; }

    [Required(ErrorMessage = "Вкажіть дату")]
    [Display(Name = "Дата")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Оберіть час початку")]
    [Display(Name = "Час початку")]
    public TimeOnly? StartTime { get; set; }

    [Display(Name = "Тривалість, хв")]
    public int DurationMinutes { get; set; } = 60;

    [Display(Name = "Кількість осіб")]
    public int Guests { get; set; } = 1;

    [StringLength(120, ErrorMessage = "Мета не довша за 120 символів")]
    [Display(Name = "Мета зустрічі")]
    public string? Purpose { get; set; }
}
