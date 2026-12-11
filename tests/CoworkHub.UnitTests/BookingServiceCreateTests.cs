using CoworkHub.Core.Exceptions;
using CoworkHub.Core.Models;
using Moq;

namespace CoworkHub.UnitTests;

/// <summary>Створення бронювання: фічі 1–5 і 7 (тривалість, години, місткість, перетини, ціна, ліміт).</summary>
public class BookingServiceCreateTests : BookingServiceTestBase
{
    /// <summary>Позитивний: коректний запит зберігається один раз, учасник отримує одне підтвердження.</summary>
    [Fact]
    public async Task CreateAsync_ValidRequest_SavesBookingAndNotifies()
    {
        // Arrange
        var service = CreateService();
        var request = Request(10, duration: 60, guests: 2, purpose: "   ");

        // Act
        var booking = await service.CreateAsync(request);

        // Assert
        Assert.NotNull(booking);
        Assert.Equal(150m, booking.Price);
        Assert.Equal(BookingStatus.Active, booking.Status);
        Assert.Null(booking.Purpose); // порожня мета не зберігається
        Bookings.Verify(b => b.AddAsync(It.Is<Booking>(x => x.RoomId == 1 && x.Guests == 2 && x.End == x.Start.AddHours(1))), Times.Once);
        Notifier.Verify(n => n.BookingConfirmedAsync(It.IsAny<Booking>()), Times.Once);
        Bookings.Verify(b => b.GetForRoomAsync(1, It.IsAny<DateTime>(), It.IsAny<DateTime>()), Times.AtMost(1));
    }

    /// <summary>Межі фічі 1: рівно 30 хв і рівно 8 год дозволені.</summary>
    [Theory]
    [InlineData(30)]
    [InlineData(480)]
    public async Task CreateAsync_DurationOnBoundary_IsAccepted(int minutes)
    {
        // Arrange
        var service = CreateService();

        // Act
        var booking = await service.CreateAsync(Request(9, duration: minutes));

        // Assert
        Assert.Equal(minutes, (int)booking.Duration.TotalMinutes);
    }

    /// <summary>Негативний фічі 1: 0, 15, 45 хв (не кратні 30 або менше мінімуму) і 510 хв (понад 8 год) відхиляються.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(15)]
    [InlineData(45)]
    [InlineData(510)]
    public async Task CreateAsync_InvalidDuration_ThrowsAndDoesNotSave(int minutes)
    {
        // Arrange
        var service = CreateService();

        // Act
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(Request(9, duration: minutes)));

        // Assert
        Assert.Equal(nameof(BookingRequest.DurationMinutes), ex.Field);
        Bookings.Verify(b => b.AddAsync(It.IsAny<Booking>()), Times.Never);
    }

    /// <summary>Межа фічі 2: бронювання, що закінчується рівно о 22:00, дозволене.</summary>
    [Fact]
    public async Task CreateAsync_EndsExactlyAtClosingTime_IsAccepted()
    {
        // Arrange
        var service = CreateService();

        // Act
        var booking = await service.CreateAsync(Request(21, 0, duration: 60));

        // Assert
        Assert.Equal(new DateTime(2027, 3, 16, 22, 0, 0), booking.End);
    }

    /// <summary>Негативний фічі 2: початок до 08:00 або завершення після 22:00 відхиляються.</summary>
    [Theory]
    [InlineData(7, 30, 60)]
    [InlineData(21, 30, 60)]
    [InlineData(22, 0, 30)]
    public async Task CreateAsync_OutsideWorkingHours_Throws(int hour, int minute, int duration)
    {
        // Arrange
        var service = CreateService();

        // Act
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(Request(hour, minute, duration)));

        // Assert
        Assert.Contains("08:00 до 22:00", ex.Message);
    }

    /// <summary>Негативний фічі 2: не можна бронювати час, що вже минув (сьогодні 08:30, зараз 09:00).</summary>
    [Fact]
    public async Task CreateAsync_StartInPast_Throws()
    {
        // Arrange
        var service = CreateService();

        // Act
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(Request(8, 30, date: Today)));

        // Assert
        Assert.Contains("минулому", ex.Message);
        Notifier.Verify(n => n.BookingConfirmedAsync(It.IsAny<Booking>()), Times.Never);
    }

    /// <summary>Межа фічі 2: початок рівно в поточний момент (09:00) ще дозволений.</summary>
    [Fact]
    public async Task CreateAsync_StartExactlyNow_IsAccepted()
    {
        // Arrange
        var service = CreateService();

        // Act
        var booking = await service.CreateAsync(Request(9, 0, date: Today));

        // Assert
        Assert.Equal(Now, booking.Start);
    }

    /// <summary>Межа фічі 3: кількість осіб рівно дорівнює місткості кімнати (4).</summary>
    [Fact]
    public async Task CreateAsync_GuestsEqualToCapacity_IsAccepted()
    {
        // Arrange
        var service = CreateService();

        // Act
        var booking = await service.CreateAsync(Request(10, guests: Room.Capacity));

        // Assert
        Assert.Equal(4, booking.Guests);
    }

    /// <summary>Негативний фічі 3: місткість + 1 та 0 осіб відхиляються з полем Guests.</summary>
    [Theory]
    [InlineData(5)]
    [InlineData(0)]
    public async Task CreateAsync_InvalidGuests_Throws(int guests)
    {
        // Arrange
        var service = CreateService();

        // Act
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(Request(10, guests: guests)));

        // Assert
        Assert.Equal(nameof(BookingRequest.Guests), ex.Field);
        Bookings.Verify(b => b.AddAsync(It.IsAny<Booking>()), Times.Never);
    }

    /// <summary>Негативний фічі 4: запит 10:30–11:30 перетинається з активним бронюванням 10:00–11:00.</summary>
    [Fact]
    public async Task CreateAsync_OverlappingActiveBooking_Throws()
    {
        // Arrange
        RoomHas(Existing(Tomorrow, 10, 0, 60));
        var service = CreateService();

        // Act
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(Request(10, 30)));

        // Assert
        Assert.Contains("10:00–11:00", ex.Message);
        Bookings.Verify(b => b.AddAsync(It.IsAny<Booking>()), Times.Never);
    }

    /// <summary>Межа фічі 4: бронювання, що починається рівно в момент завершення іншого (11:00), дозволене.</summary>
    [Fact]
    public async Task CreateAsync_AdjacentBooking_IsAccepted()
    {
        // Arrange
        RoomHas(Existing(Tomorrow, 10, 0, 60));
        var service = CreateService();

        // Act
        var booking = await service.CreateAsync(Request(11, 0));

        // Assert
        Assert.Equal(new DateTime(2027, 3, 16, 11, 0, 0), booking.Start);
        Bookings.Verify(b => b.AddAsync(It.IsAny<Booking>()), Times.Once);
    }

    /// <summary>Фіча 4: скасоване бронювання не блокує той самий час.</summary>
    [Fact]
    public async Task CreateAsync_CancelledBookingInSameSlot_IsIgnored()
    {
        // Arrange
        RoomHas(Existing(Tomorrow, 10, 0, 60, BookingStatus.Cancelled));
        var service = CreateService();

        // Act
        var booking = await service.CreateAsync(Request(10, 0));

        // Assert
        Assert.NotNull(booking);
    }

    /// <summary>Фіча 5: Преміум-учасник на 4 год отримує обидві знижки (150 × 4 × 0,7 = 420).</summary>
    [Fact]
    public async Task CreateAsync_PremiumLongBooking_GetsBothDiscounts()
    {
        // Arrange
        var service = CreateService();

        // Act
        var booking = await service.CreateAsync(Request(12, duration: 240, memberId: PremiumMember.Id));

        // Assert
        Assert.Equal(420m, booking.Price);
    }

    /// <summary>Межа фічі 7: учасник з кількістю бронювань на одиницю менше за ліміт ще може бронювати.</summary>
    [Theory]
    [InlineData(10, 2)] // Базовий: ліміт 3
    [InlineData(11, 4)] // Преміум: ліміт 5
    public async Task CreateAsync_MemberBelowLimit_IsAccepted(int memberId, int activeCount)
    {
        // Arrange
        Bookings.Setup(b => b.CountActiveUpcomingForMemberAsync(memberId, Now)).ReturnsAsync(activeCount);
        var service = CreateService();

        // Act
        var booking = await service.CreateAsync(Request(10, memberId: memberId));

        // Assert
        Assert.Equal(memberId, booking.MemberId);
    }

    /// <summary>Негативний фічі 7: учасник, що досяг ліміту свого тарифу, не може бронювати.</summary>
    [Theory]
    [InlineData(10, 3)]
    [InlineData(11, 5)]
    public async Task CreateAsync_MemberAtLimit_Throws(int memberId, int activeCount)
    {
        // Arrange
        Bookings.Setup(b => b.CountActiveUpcomingForMemberAsync(memberId, Now)).ReturnsAsync(activeCount);
        var service = CreateService();

        // Act
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(Request(10, memberId: memberId)));

        // Assert
        Assert.Equal(nameof(BookingRequest.MemberId), ex.Field);
        Assert.Contains("ліміт", ex.Message);
    }

    /// <summary>Негативний: вимкнену кімнату не можна бронювати; подальші перевірки навіть не виконуються.</summary>
    [Fact]
    public async Task CreateAsync_InactiveRoom_Throws()
    {
        // Arrange
        Room.IsActive = false;
        var service = CreateService();

        // Act
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(Request(10)));

        // Assert
        Assert.Equal(nameof(BookingRequest.RoomId), ex.Field);
        Bookings.Verify(b => b.CountActiveUpcomingForMemberAsync(It.IsAny<int>(), It.IsAny<DateTime>()), Times.Never);
    }

    /// <summary>Негативний: неіснуючий учасник — помилка поля MemberId.</summary>
    [Fact]
    public async Task CreateAsync_UnknownMember_Throws()
    {
        // Arrange
        var service = CreateService();

        // Act
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(Request(10, memberId: 404)));

        // Assert
        Assert.Equal(nameof(BookingRequest.MemberId), ex.Field);
    }

    /// <summary>Два послідовні успішні бронювання — сервіс надсилає рівно два підтвердження.</summary>
    [Fact]
    public async Task CreateAsync_TwoValidBookings_NotifiesExactlyTwice()
    {
        // Arrange
        var service = CreateService();

        // Act
        await service.CreateAsync(Request(10));
        await service.CreateAsync(Request(14));

        // Assert
        Notifier.Verify(n => n.BookingConfirmedAsync(It.IsAny<Booking>()), Times.Exactly(2));
        Bookings.Verify(b => b.AddAsync(It.IsAny<Booking>()), Times.AtLeastOnce);
    }
}
