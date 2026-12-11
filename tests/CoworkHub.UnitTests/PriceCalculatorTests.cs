using CoworkHub.Core.Models;
using CoworkHub.Core.Services;

namespace CoworkHub.UnitTests;

/// <summary>Фіча 5 «Розрахунок вартості»: ставка × години, знижки 10 % (від 4 год) і 20 % (Преміум).</summary>
public class PriceCalculatorTests
{
    private readonly PriceCalculator _calculator = new();

    /// <summary>Позитивний: 2 години за ставкою 150 грн коштують 300 грн без знижок.</summary>
    [Fact]
    public void Calculate_BasicTwoHours_ReturnsRateTimesHours()
    {
        // Arrange
        const decimal rate = 150m;

        // Act
        var price = _calculator.Calculate(rate, 120, MembershipTier.Basic);

        // Assert
        Assert.Equal(300m, price);
    }

    /// <summary>Параметризований: знижки для різних тривалостей і тарифів, включно з межею рівно 4 год.</summary>
    [Theory]
    [InlineData(60, MembershipTier.Basic, 150)]      // без знижок
    [InlineData(210, MembershipTier.Basic, 525)]     // 3,5 год — ще без знижки за тривалість
    [InlineData(240, MembershipTier.Basic, 540)]     // рівно 4 год — межа, знижка 10 %
    [InlineData(60, MembershipTier.Premium, 120)]    // Преміум −20 %
    [InlineData(240, MembershipTier.Premium, 420)]   // 4 год + Преміум = −30 %
    public void Calculate_AppliesDiscounts(int minutes, MembershipTier tier, decimal expected)
    {
        // Arrange
        const decimal rate = 150m;

        // Act
        var price = _calculator.Calculate(rate, minutes, tier);

        // Assert
        Assert.Equal(expected, price);
    }

    /// <summary>Ціна для Преміум відрізняється від ціни для Базового тарифу за тих самих умов.</summary>
    [Fact]
    public void Calculate_PremiumPrice_IsNotEqualToBasicPrice()
    {
        // Arrange
        const decimal rate = 250m;

        // Act
        var basic = _calculator.Calculate(rate, 90, MembershipTier.Basic);
        var premium = _calculator.Calculate(rate, 90, MembershipTier.Premium);

        // Assert
        Assert.NotEqual(basic, premium);
        Assert.True(premium < basic);
    }

    /// <summary>Негативний: нульова або від'ємна тривалість — виняток ArgumentOutOfRangeException.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public void Calculate_NonPositiveDuration_Throws(int minutes)
    {
        // Arrange
        const decimal rate = 150m;

        // Act
        Action act = () => _calculator.Calculate(rate, minutes, MembershipTier.Basic);

        // Assert
        var ex = Assert.Throws<ArgumentOutOfRangeException>(act);
        Assert.Equal("durationMinutes", ex.ParamName);
    }

    /// <summary>Негативний: ставка 0 грн неприпустима.</summary>
    [Fact]
    public void Calculate_ZeroRate_Throws()
    {
        // Arrange
        const decimal rate = 0m;

        // Act
        Action act = () => _calculator.Calculate(rate, 60, MembershipTier.Basic);

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }
}
