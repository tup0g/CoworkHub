using CoworkHub.Core.Exceptions;
using CoworkHub.Core.Models;
using Moq;

namespace CoworkHub.UnitTests;

/// <summary>Фіча 6 «Скасування»: дозволене не пізніше ніж за 2 години до початку.</summary>
public class BookingServiceCancelTests : BookingServiceTestBase
{
    private Booking ActiveBookingStartingIn(TimeSpan delta)
    {
        var booking = new Booking
        {
            Id = 7, RoomId = 1, MemberId = 10, Start = Now + delta, End = Now + delta + TimeSpan.FromHours(1),
            Guests = 2, Status = BookingStatus.Active
        };
        Bookings.Setup(b => b.GetByIdAsync(7)).ReturnsAsync(booking);
        return booking;
    }

    /// <summary>Позитивний: за 3 год до початку бронювання скасовується, зберігається і надсилається сповіщення.</summary>
    [Fact]
    public async Task CancelAsync_ThreeHoursBefore_CancelsAndNotifies()
    {
        // Arrange
        ActiveBookingStartingIn(TimeSpan.FromHours(3));
        var service = CreateService();

        // Act
        var result = await service.CancelAsync(7);

        // Assert
        Assert.Equal(BookingStatus.Cancelled, result.Status);
        Assert.Equal(Now, result.CancelledAt);
        Bookings.Verify(b => b.UpdateAsync(It.Is<Booking>(x => x.Id == 7 && x.Status == BookingStatus.Cancelled)), Times.Once);
        Notifier.Verify(n => n.BookingCancelledAsync(It.IsAny<Booking>()), Times.Once);
    }

    /// <summary>Межа: рівно за 2 год до початку скасування ще дозволене.</summary>
    [Fact]
    public async Task CancelAsync_ExactlyTwoHoursBefore_IsAllowed()
    {
        // Arrange
        ActiveBookingStartingIn(TimeSpan.FromHours(2));
        var service = CreateService();

        // Act
        var result = await service.CancelAsync(7);

        // Assert
        Assert.Equal(BookingStatus.Cancelled, result.Status);
    }

    /// <summary>Негативний: за 1 год 59 хв скасування відхиляється, стан і сховище не змінюються.</summary>
    [Fact]
    public async Task CancelAsync_LessThanTwoHoursBefore_Throws()
    {
        // Arrange
        var booking = ActiveBookingStartingIn(TimeSpan.FromMinutes(119));
        var service = CreateService();

        // Act
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CancelAsync(7));

        // Assert
        Assert.Contains("2 години", ex.Message);
        Assert.Equal(BookingStatus.Active, booking.Status);
        Bookings.Verify(b => b.UpdateAsync(It.IsAny<Booking>()), Times.Never);
        Notifier.Verify(n => n.BookingCancelledAsync(It.IsAny<Booking>()), Times.Never);
    }

    /// <summary>Негативний: повторне скасування вже скасованого бронювання.</summary>
    [Fact]
    public async Task CancelAsync_AlreadyCancelled_Throws()
    {
        // Arrange
        var booking = ActiveBookingStartingIn(TimeSpan.FromDays(1));
        booking.Status = BookingStatus.Cancelled;
        var service = CreateService();

        // Act
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CancelAsync(7));

        // Assert
        Assert.Equal("Бронювання вже скасоване", ex.Message);
    }

    /// <summary>Негативний: неіснуюче бронювання — EntityNotFoundException.</summary>
    [Fact]
    public async Task CancelAsync_UnknownId_ThrowsNotFound()
    {
        // Arrange
        var service = CreateService();

        // Act
        var act = () => service.CancelAsync(12345);

        // Assert
        await Assert.ThrowsAsync<EntityNotFoundException>(act);
    }

    /// <summary>CanCancel: true за 2 год і більше, false менше ніж за 2 год.</summary>
    [Fact]
    public void CanCancel_DependsOnTimeLeft()
    {
        // Arrange
        var service = CreateService();
        var far = new Booking { Start = Now.AddHours(2), Status = BookingStatus.Active };
        var near = new Booking { Start = Now.AddMinutes(90), Status = BookingStatus.Active };

        // Act
        var farResult = service.CanCancel(far);
        var nearResult = service.CanCancel(near);

        // Assert
        Assert.True(farResult);
        Assert.False(nearResult);
    }
}
