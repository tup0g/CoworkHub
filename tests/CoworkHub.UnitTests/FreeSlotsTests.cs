using CoworkHub.Core.Models;

namespace CoworkHub.UnitTests;

/// <summary>Фіча 9 «Вільні слоти»: 30-хвилинні слоти з 08:00 до 21:30 без зайнятих і минулих.</summary>
public class FreeSlotsTests : BookingServiceTestBase
{
    /// <summary>Порожній майбутній день: 28 слотів, перший 08:00, останній 21:30.</summary>
    [Fact]
    public async Task GetFreeSlotsAsync_EmptyFutureDay_Returns28Slots()
    {
        // Arrange
        var service = CreateService();

        // Act
        var slots = await service.GetFreeSlotsAsync(1, Tomorrow);

        // Assert
        Assert.Equal(28, slots.Count);
        Assert.Equal(new TimeOnly(8, 0), slots.First());
        Assert.Equal(new TimeOnly(21, 30), slots.Last());
    }

    /// <summary>Бронювання 10:00–11:00 прибирає слоти 10:00 і 10:30, сусідні слоти лишаються.</summary>
    [Fact]
    public async Task GetFreeSlotsAsync_ExcludesBookedSlots()
    {
        // Arrange
        RoomHas(Existing(Tomorrow, 10, 0, 60));
        var service = CreateService();

        // Act
        var slots = await service.GetFreeSlotsAsync(1, Tomorrow);

        // Assert
        Assert.DoesNotContain(new TimeOnly(10, 0), slots);
        Assert.DoesNotContain(new TimeOnly(10, 30), slots);
        Assert.Contains(new TimeOnly(9, 30), slots);
        Assert.Contains(new TimeOnly(11, 0), slots);
    }

    /// <summary>Сьогодні о 09:00 слоти 08:00 і 08:30 вже минули й не показуються.</summary>
    [Fact]
    public async Task GetFreeSlotsAsync_Today_SkipsPastSlots()
    {
        // Arrange
        var service = CreateService();

        // Act
        var slots = await service.GetFreeSlotsAsync(1, Today);

        // Assert
        Assert.DoesNotContain(new TimeOnly(8, 30), slots);
        Assert.Equal(new TimeOnly(9, 0), slots.First());
    }

    /// <summary>Повністю зайнятий день (08:00–16:00 і 16:00–22:00) не має вільних слотів.</summary>
    [Fact]
    public async Task GetFreeSlotsAsync_FullyBookedDay_ReturnsEmpty()
    {
        // Arrange
        RoomHas(Existing(Tomorrow, 8, 0, 480), Existing(Tomorrow, 16, 0, 360));
        var service = CreateService();

        // Act
        var slots = await service.GetFreeSlotsAsync(1, Tomorrow);

        // Assert
        Assert.Empty(slots);
    }
}
