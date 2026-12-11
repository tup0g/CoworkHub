using OpenQA.Selenium;

namespace CoworkHub.UiTests;

/// <summary>
/// Комплексні UI-сценарії: кілька сторінок і сутностей за один тест, перевірка бізнес-правил
/// (ціна зі знижками, перетини, скасування, місткість, ліміт, захист від видалення).
/// </summary>
public class ComplexScenarioTests : UiTestBase
{
    public ComplexScenarioTests(AppServerFixture app) : base(app) { }

    /// <summary>К1. Кімната → учасник Преміум → бронювання на 4 год: ціна 300×4×0,7 = 840 грн, розклад і слоти оновлені.</summary>
    [Fact]
    public void FullFlow_RoomMemberBooking_PriceAndScheduleAreCorrect()
    {
        // Arrange: нова кімната і новий учасник
        Open("/Rooms/Create");
        Type(By.Id("Name"), "Говерла");
        Type(By.Id("Capacity"), "10");
        Type(By.Id("HourlyRate"), "300");
        Submit(By.Id("room-save"));
        WaitText(By.Id("alert-success"), "Говерла");

        Open("/Members/Create");
        Type(By.Id("FullName"), "Марко Левицький");
        Type(By.Id("Email"), "marko@example.com");
        SelectValue(By.Id("Tier"), "Premium");
        Submit(By.Id("member-save"));
        WaitText(By.Id("alert-success"), "Марко Левицький");

        // Act: бронювання на завтра 10:00, 4 год, 8 осіб
        NewBooking().Room("Говерла").Member("Марко Левицький").Date("2027-03-16")
            .Start("10:00").Duration(240).Guests(8).Purpose("Стратегічна сесія").Submit();

        // Assert: деталі бронювання
        WaitText(By.Id("alert-success"), "Вартість: 840.00 грн");
        Assert.Equal("840.00 грн", Visible(By.Id("info-price")).Text);
        Assert.Equal("16.03.2027 10:00–14:00", Visible(By.Id("info-time")).Text);
        Assert.Equal("Активне", Visible(By.Id("info-status")).Text);
        Screenshot("C1_booking_details");

        // Assert: розклад кімнати на цю дату
        Click(By.CssSelector("#info-room a"));
        Visible(By.CssSelector("tr.schedule-row[data-start='10:00']"));
        var slots = Driver.FindElements(By.CssSelector(".free-slot")).Select(e => e.GetAttribute("data-time")).ToList();
        Assert.DoesNotContain("10:00", slots);
        Assert.DoesNotContain("13:30", slots);
        Assert.Contains("14:00", slots);
        Assert.Equal(20, slots.Count); // 28 слотів − 8 зайнятих
        Screenshot("C1_room_schedule");
    }

    /// <summary>К2. Перетин 12:30 з 12:00–13:00 відхиляється, суміжне бронювання з 13:00 приймається.</summary>
    [Fact]
    public void Booking_OverlapRejected_AdjacentAccepted()
    {
        // Arrange: Ірина бронює Атлас на 12:00–13:00
        NewBooking().Room("Атлас").Member("Ірина Бондар").Date("2027-03-16").Start("12:00").Duration(60).Guests(2).Submit();
        WaitText(By.Id("alert-success"), "створено");

        // Act: Андрій пробує 12:30
        var form = NewBooking().Room("Атлас").Member("Андрій Мельник").Date("2027-03-16").Start("12:30").Duration(60).Guests(3);
        form.Submit();

        // Assert: помилка перетину, форма зберегла введені дані
        WaitText(By.Id("error-time"), "вже заброньована на 12:00–13:00");
        Screenshot("C2_overlap_error");

        // Act: виправлення часу на 13:00 (суміжний інтервал)
        form.Start("13:00").Submit();

        // Assert
        WaitText(By.Id("alert-success"), "створено");
        Assert.Equal("16.03.2027 13:00–14:00", Visible(By.Id("info-time")).Text);
        Open("/Bookings?roomId=1");
        Assert.Equal(3, Count(By.CssSelector("tr.booking-row")));
    }

    /// <summary>К3. Скасування за добу звільняє слот 14:00; бронювання через кнопку вільного слоту з попередньо заповненою формою.</summary>
    [Fact]
    public void Booking_CancelFreesSlot_ThenSlotCanBeRebooked()
    {
        // Arrange: бронювання №2 — Борисфен, завтра 14:00–16:00
        Open("/Bookings/Details/2");

        // Act
        Submit(By.Id("booking-cancel"));

        // Assert
        WaitText(By.Id("alert-success"), "скасовано");
        Assert.Equal("Скасоване", Visible(By.Id("info-status")).Text);
        Assert.Equal(0, Count(By.Id("booking-cancel")));
        Screenshot("C3_cancelled");

        // Act: відкриваємо розклад і натискаємо вільний слот 14:00
        Click(By.CssSelector("#info-room a"));
        Click(By.CssSelector(".free-slot[data-time='14:00']"));
        Visible(By.Id("booking-form"));
        Assert.Equal("14:00", new OpenQA.Selenium.Support.UI.SelectElement(Driver.FindElement(By.Id("StartTime"))).SelectedOption.Text);
        new BookingForm(this).Member("Олена Коваль").Guests(5).Submit();

        // Assert
        WaitText(By.Id("alert-success"), "створено");
        Assert.Contains("Борисфен", Visible(By.Id("info-room")).Text);
        Assert.Equal("16.03.2027 14:00–15:00", Visible(By.Id("info-time")).Text);
    }

    /// <summary>К4. Скасування менш ніж за 2 год (бронювання сьогодні 10:00, зараз 09:00) відхиляється.</summary>
    [Fact]
    public void Booking_CancelLessThanTwoHoursBefore_IsRejected()
    {
        // Arrange
        Open("/Bookings/Details/1");
        Visible(By.Id("cancel-hint"));

        // Act
        Submit(By.Id("booking-cancel"));

        // Assert
        WaitText(By.Id("alert-error"), "не пізніше ніж за 2 години");
        Assert.Equal("Активне", Visible(By.Id("info-status")).Text);
        Screenshot("C4_cancel_rejected");
        Open("/");
        Assert.Equal("2", Visible(By.Id("stat-upcoming")).Text);
    }

    /// <summary>К5. Місткість: 3 особи в «Тиша» (до 2) відхиляються; ліміт Базового тарифу (3 активні) не дає створити четверте.</summary>
    [Fact]
    public void Booking_CapacityAndMemberLimitRules()
    {
        // Arrange + Act: забагато осіб
        var form = NewBooking().Room("Тиша").Member("Олена Коваль").Date("2027-03-16").Start("09:00").Duration(30).Guests(3);
        form.Submit();

        // Assert
        WaitText(By.Id("error-guests"), "вміщує максимум 2 осіб");
        Screenshot("C5_capacity_error");

        // Act: виправлення кількості — друге активне бронювання Олени
        form.Guests(2).Submit();
        WaitText(By.Id("alert-success"), "створено");

        // Act: третє активне бронювання (межа ліміту 3)
        NewBooking().Room("Карпати").Member("Олена Коваль").Date("2027-03-17").Start("10:00").Duration(60).Guests(4).Submit();
        WaitText(By.Id("alert-success"), "створено");

        // Act: четверте — понад ліміт
        NewBooking().Room("Карпати").Member("Олена Коваль").Date("2027-03-18").Start("10:00").Duration(60).Guests(4).Submit();

        // Assert
        WaitText(By.Id("error-member"), "ліміт");
        Screenshot("C5_limit_error");
    }

    /// <summary>К6. Кімнату з майбутнім бронюванням не можна видалити; після скасування бронювання — можна.</summary>
    [Fact]
    public void Room_DeleteRejectedWhileBooked_AllowedAfterCancel()
    {
        // Arrange: Борисфен має бронювання №2 на завтра
        Open("/Rooms");
        Click(By.LinkText("Борисфен"));
        var roomUrl = Driver.Url;

        // Act: спроба видалення
        Click(By.Id("room-delete"));
        Submit(By.Id("room-delete-confirm"));

        // Assert
        WaitText(By.Id("alert-error"), "має майбутні активні бронювання");
        Screenshot("C6_delete_rejected");

        // Act: скасування бронювання і повторне видалення
        Open("/Bookings/Details/2");
        Submit(By.Id("booking-cancel"));
        WaitText(By.Id("alert-success"), "скасовано");
        Driver.Navigate().GoToUrl(roomUrl);
        Click(By.Id("room-delete"));
        Submit(By.Id("room-delete-confirm"));

        // Assert
        WaitText(By.Id("alert-success"), "Кімнату видалено");
        Assert.Equal(0, Count(By.CssSelector("tr[data-room='Борисфен']")));
        Open("/");
        Assert.Equal("3", Visible(By.Id("stat-rooms")).Text);
    }
}
