using System.ComponentModel.DataAnnotations;

namespace CoworkHub.Core.Models;

/// <summary>Бронювання кімнати учасником на інтервал часу [Start; End).</summary>
public class Booking
{
    public int Id { get; set; }

    public int RoomId { get; set; }
    public Room? Room { get; set; }

    public int MemberId { get; set; }
    public Member? Member { get; set; }

    [Display(Name = "Початок")]
    public DateTime Start { get; set; }

    [Display(Name = "Кінець")]
    public DateTime End { get; set; }

    [Display(Name = "Кількість осіб")]
    public int Guests { get; set; }

    [Display(Name = "Мета зустрічі")]
    public string? Purpose { get; set; }

    [Display(Name = "Вартість, грн")]
    public decimal Price { get; set; }

    [Display(Name = "Стан")]
    public BookingStatus Status { get; set; } = BookingStatus.Active;

    public DateTime CreatedAt { get; set; }
    public DateTime? CancelledAt { get; set; }

    public TimeSpan Duration => End - Start;
}
