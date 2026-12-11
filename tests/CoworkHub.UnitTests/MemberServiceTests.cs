using CoworkHub.Core.Abstractions;
using CoworkHub.Core.Exceptions;
using CoworkHub.Core.Models;
using CoworkHub.Core.Services;
using Moq;

namespace CoworkHub.UnitTests;

/// <summary>Фіча 8 для учасників: унікальний email без урахування регістру, захист від видалення.</summary>
public class MemberServiceTests
{
    private static readonly DateTime Now = new(2027, 3, 15, 9, 0, 0);
    private readonly Mock<IMemberRepository> _members = new();
    private readonly Mock<IBookingRepository> _bookings = new();
    private readonly Mock<IClock> _clock = new();

    public MemberServiceTests() => _clock.Setup(c => c.Now).Returns(Now);

    private MemberService CreateService() => new(_members.Object, _bookings.Object, _clock.Object);

    /// <summary>Позитивний: email обрізається і зберігається в нижньому регістрі.</summary>
    [Fact]
    public async Task CreateAsync_NormalizesEmail()
    {
        // Arrange
        var service = CreateService();

        // Act
        await service.CreateAsync(new Member { FullName = " Тарас Шевчук ", Email = "  Taras@Example.COM " });

        // Assert
        _members.Verify(m => m.AddAsync(It.Is<Member>(x => x.Email == "taras@example.com" && x.FullName == "Тарас Шевчук")), Times.Once);
    }

    /// <summary>Негативний: email, що відрізняється лише регістром, вважається дублікатом.</summary>
    [Fact]
    public async Task CreateAsync_DuplicateEmailDifferentCase_Throws()
    {
        // Arrange
        _members.Setup(m => m.GetByEmailAsync("olena@example.com"))
            .ReturnsAsync(new Member { Id = 1, FullName = "Олена Коваль", Email = "olena@example.com" });
        var service = CreateService();

        // Act
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CreateAsync(new Member { FullName = "Інша Олена", Email = "OLENA@example.com" }));

        // Assert
        Assert.Equal(nameof(Member.Email), ex.Field);
        _members.Verify(m => m.GetByEmailAsync(It.Is<string>(e => e == "olena@example.com")), Times.Once);
        _members.Verify(m => m.AddAsync(It.IsAny<Member>()), Times.Never);
    }

    /// <summary>Позитивний: учасник може зберегти свій же email під час редагування (зміна тарифу).</summary>
    [Fact]
    public async Task UpdateAsync_SameEmailForSameMember_IsAllowed()
    {
        // Arrange
        var stored = new Member { Id = 5, FullName = "Ірина Бондар", Email = "iryna@example.com", Tier = MembershipTier.Basic };
        _members.Setup(m => m.GetByIdAsync(5)).ReturnsAsync(stored);
        _members.Setup(m => m.GetByEmailAsync("iryna@example.com")).ReturnsAsync(stored);
        var service = CreateService();

        // Act
        var updated = await service.UpdateAsync(new Member { Id = 5, FullName = "Ірина Бондар", Email = "iryna@example.com", Tier = MembershipTier.Premium });

        // Assert
        Assert.Equal(MembershipTier.Premium, updated.Tier);
        _members.Verify(m => m.UpdateAsync(stored), Times.Once);
    }

    /// <summary>Негативний: учасника з майбутніми бронюваннями видалити не можна.</summary>
    [Fact]
    public async Task DeleteAsync_MemberWithUpcomingBookings_Throws()
    {
        // Arrange
        _members.Setup(m => m.GetByIdAsync(5)).ReturnsAsync(new Member { Id = 5, FullName = "Ірина Бондар", Email = "iryna@example.com" });
        _bookings.Setup(b => b.HasActiveUpcomingForMemberAsync(5, Now)).ReturnsAsync(true);
        var service = CreateService();

        // Act
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(5));

        // Assert
        Assert.Contains("майбутні активні бронювання", ex.Message);
        _members.Verify(m => m.DeleteAsync(It.IsAny<Member>()), Times.Never);
    }

    /// <summary>Список учасників повертається зі сховища без змін.</summary>
    [Fact]
    public async Task GetAllAsync_ReturnsMembersFromRepository()
    {
        // Arrange
        var olena = new Member { Id = 1, FullName = "Олена Коваль", Email = "olena@example.com" };
        _members.Setup(m => m.GetAllAsync()).ReturnsAsync(new List<Member> { olena });
        var service = CreateService();

        // Act
        var list = await service.GetAllAsync();

        // Assert
        Assert.NotEmpty(list);
        Assert.Contains(olena, list);
    }
}
