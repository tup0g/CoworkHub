using CoworkHub.Core.Abstractions;
using CoworkHub.Core.Exceptions;
using CoworkHub.Core.Models;
using CoworkHub.Core.Services;
using Moq;

namespace CoworkHub.UnitTests;

/// <summary>Фіча 8 для кімнат: унікальна назва, заборона видалення або вимкнення кімнати з майбутніми бронюваннями.</summary>
public class RoomServiceTests
{
    private static readonly DateTime Now = new(2027, 3, 15, 9, 0, 0);
    private readonly Mock<IRoomRepository> _rooms = new();
    private readonly Mock<IBookingRepository> _bookings = new();
    private readonly Mock<IClock> _clock = new();
    private readonly Room _room = new() { Id = 3, Name = "Карпати", Capacity = 12, HourlyRate = 400, IsActive = true };

    public RoomServiceTests()
    {
        _clock.Setup(c => c.Now).Returns(Now);
        _rooms.Setup(r => r.GetByIdAsync(3)).ReturnsAsync(_room);
    }

    private RoomService CreateService() => new(_rooms.Object, _bookings.Object, _clock.Object);

    /// <summary>Позитивний: назва обрізається від пробілів і кімната зберігається.</summary>
    [Fact]
    public async Task CreateAsync_UniqueName_TrimsAndSaves()
    {
        // Arrange
        _rooms.Setup(r => r.NameExistsAsync("Нова", null)).ReturnsAsync(false);
        var service = CreateService();

        // Act
        await service.CreateAsync(new Room { Name = "  Нова  ", Capacity = 6, HourlyRate = 200 });

        // Assert
        _rooms.Verify(r => r.AddAsync(It.Is<Room>(x => x.Name == "Нова")), Times.Once);
    }

    /// <summary>Негативний: кімнату з назвою, що вже існує, не створюють.</summary>
    [Fact]
    public async Task CreateAsync_DuplicateName_Throws()
    {
        // Arrange
        _rooms.Setup(r => r.NameExistsAsync("Атлас", null)).ReturnsAsync(true);
        var service = CreateService();

        // Act
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(new Room { Name = "Атлас", Capacity = 2, HourlyRate = 100 }));

        // Assert
        Assert.Equal(nameof(Room.Name), ex.Field);
        _rooms.Verify(r => r.AddAsync(It.IsAny<Room>()), Times.Never);
    }

    /// <summary>Позитивний: кімнату без майбутніх бронювань видаляють.</summary>
    [Fact]
    public async Task DeleteAsync_RoomWithoutUpcomingBookings_Deletes()
    {
        // Arrange
        _bookings.Setup(b => b.HasActiveUpcomingForRoomAsync(3, Now)).ReturnsAsync(false);
        var service = CreateService();

        // Act
        await service.DeleteAsync(3);

        // Assert
        _rooms.Verify(r => r.DeleteAsync(_room), Times.Once);
        _bookings.Verify(b => b.HasActiveUpcomingForRoomAsync(3, It.IsAny<DateTime>()), Times.AtLeastOnce);
    }

    /// <summary>Негативний: кімнату з майбутніми активними бронюваннями видалити не можна.</summary>
    [Fact]
    public async Task DeleteAsync_RoomWithUpcomingBookings_Throws()
    {
        // Arrange
        _bookings.Setup(b => b.HasActiveUpcomingForRoomAsync(3, Now)).ReturnsAsync(true);
        var service = CreateService();

        // Act
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(3));

        // Assert
        Assert.Contains("Карпати", ex.Message);
        _rooms.Verify(r => r.DeleteAsync(It.IsAny<Room>()), Times.Never);
    }

    /// <summary>Негативний: вимкнути кімнату з майбутніми бронюваннями не можна.</summary>
    [Fact]
    public async Task UpdateAsync_DeactivateRoomWithUpcomingBookings_Throws()
    {
        // Arrange
        _bookings.Setup(b => b.HasActiveUpcomingForRoomAsync(3, Now)).ReturnsAsync(true);
        var service = CreateService();
        var changes = new Room { Id = 3, Name = "Карпати", Capacity = 12, HourlyRate = 400, IsActive = false };

        // Act
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpdateAsync(changes));

        // Assert
        Assert.Equal(nameof(Room.IsActive), ex.Field);
        Assert.True(_room.IsActive);
        _rooms.Verify(r => r.UpdateAsync(It.IsAny<Room>()), Times.Never);
    }

    /// <summary>Негативний: видалення неіснуючої кімнати — EntityNotFoundException.</summary>
    [Fact]
    public async Task DeleteAsync_UnknownRoom_ThrowsNotFound()
    {
        // Arrange
        var service = CreateService();

        // Act
        var act = () => service.DeleteAsync(999);

        // Assert
        await Assert.ThrowsAsync<EntityNotFoundException>(act);
    }
}
