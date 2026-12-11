using OpenQA.Selenium;

namespace CoworkHub.UiTests;

/// <summary>
/// Базові UI-сценарії: одна сторінка або одна форма, позитивні й негативні перевірки.
/// Початкові дані (після /__test/reset): 4 кімнати, 3 учасники, бронювання №1 (Атлас, сьогодні 10:00–11:00)
/// і №2 (Борисфен, завтра 14:00–16:00). «Зараз» = 15.03.2027 09:00.
/// </summary>
public class BasicScenarioTests : UiTestBase
{
    public BasicScenarioTests(AppServerFixture app) : base(app) { }

    /// <summary>Б1. Головна сторінка показує статистику і сьогоднішнє бронювання.</summary>
    [Fact]
    public void HomePage_ShowsStatisticsAndTodayBooking()
    {
        // Arrange
        Open("/");

        // Act
        var rooms = Visible(By.Id("stat-rooms")).Text;
        var members = Visible(By.Id("stat-members")).Text;
        var upcoming = Visible(By.Id("stat-upcoming")).Text;
        var today = Visible(By.Id("today-table")).Text;

        // Assert
        Assert.Equal("4", rooms);
        Assert.Equal("3", members);
        Assert.Equal("2", upcoming);
        Assert.Contains("Атлас", today);
        Assert.Contains("Олена Коваль", today);
        Screenshot("B1_home");
    }

    /// <summary>Б2. Нова кімната з'являється у списку з повідомленням про успіх і ціною у форматі «220.50 грн».</summary>
    [Fact]
    public void Rooms_CreateValidRoom_AppearsInList()
    {
        // Arrange
        Open("/Rooms/Create");

        // Act
        Type(By.Id("Name"), "Дніпро");
        Type(By.Id("Capacity"), "6");
        Type(By.Id("HourlyRate"), "220.50");
        Type(By.Id("Description"), "Кімната з видом на річку");
        Submit(By.Id("room-save"));

        // Assert
        WaitText(By.Id("alert-success"), "Кімнату «Дніпро» додано");
        var row = Visible(By.CssSelector("tr[data-room='Дніпро']"));
        Assert.Equal("6", row.FindElement(By.ClassName("room-capacity")).Text);
        Assert.Equal("220.50 грн", row.FindElement(By.ClassName("room-rate")).Text);
        Screenshot("B2_room_created");
    }

    /// <summary>Б3. Негативний: порожня назва, місткість 0 і нечислова ціна — три повідомлення українською.</summary>
    [Fact]
    public void Rooms_CreateWithInvalidFields_ShowsValidationErrors()
    {
        // Arrange
        Open("/Rooms/Create");

        // Act
        Type(By.Id("Name"), "");
        Type(By.Id("Capacity"), "0");
        Type(By.Id("HourlyRate"), "дорого");
        Submit(By.Id("room-save"));

        // Assert
        WaitText(By.Id("error-name"), "Вкажіть назву кімнати");
        WaitText(By.Id("error-capacity"), "Місткість має бути від 1 до 50 осіб");
        WaitText(By.Id("error-rate"), "має бути числом");
        Screenshot("B3_room_validation");
        Open("/Rooms");
        Assert.Equal(4, Count(By.CssSelector("#rooms-table tbody tr")));
    }

    /// <summary>Б4. Негативний: назва, що відрізняється лише регістром («атлас»), вважається дублікатом.</summary>
    [Fact]
    public void Rooms_CreateDuplicateNameInOtherCase_ShowsError()
    {
        // Arrange
        Open("/Rooms/Create");

        // Act
        Type(By.Id("Name"), "атлас");
        Type(By.Id("Capacity"), "3");
        Type(By.Id("HourlyRate"), "120");
        Submit(By.Id("room-save"));

        // Assert
        WaitText(By.Id("error-name"), "вже існує");
        Screenshot("B4_room_duplicate");
    }

    /// <summary>Б5. Негативний: невірний формат email під час реєстрації учасника.</summary>
    [Fact]
    public void Members_RegisterWithInvalidEmail_ShowsError()
    {
        // Arrange
        Open("/Members/Create");

        // Act
        Type(By.Id("FullName"), "Богдан Ткач");
        Type(By.Id("Email"), "bogdan.example.com");
        Submit(By.Id("member-save"));

        // Assert
        WaitText(By.Id("error-email"), "Невірний формат email");
        Assert.Contains("/Members/Create", Driver.Url);
        Screenshot("B5_member_invalid_email");
    }

    /// <summary>Б6. Негативний: email наявного учасника великими літерами — дублікат; позитивний: зміна тарифу учасника.</summary>
    [Fact]
    public void Members_DuplicateEmailRejected_TierChangeSaved()
    {
        // Arrange
        Open("/Members/Create");

        // Act
        Type(By.Id("FullName"), "Олена Друга");
        Type(By.Id("Email"), "OLENA.KOVAL@example.com");
        Submit(By.Id("member-save"));

        // Assert
        WaitText(By.Id("error-email"), "вже зареєстрований");
        Screenshot("B6_member_duplicate");

        // Act: Ірина переходить на Преміум
        Open("/Members");
        Click(By.LinkText("Ірина Бондар"));
        Click(By.Id("member-edit"));
        SelectValue(By.Id("Tier"), "Premium");
        Submit(By.Id("member-save"));

        // Assert
        WaitText(By.Id("alert-success"), "Дані учасника оновлено");
        Assert.Equal("Преміум", Visible(By.Id("member-tier")).Text);
    }

    /// <summary>Б7. Неіснуюча кімната відкриває власну сторінку 404, з якої можна повернутися на головну.</summary>
    [Fact]
    public void UnknownRoom_ShowsCustomNotFoundPage()
    {
        // Arrange
        Open("/Rooms/Details/999");

        // Act
        var text = Visible(By.Id("not-found")).Text;

        // Assert
        Assert.Contains("не знайдено", text);
        Screenshot("B7_not_found");
        Click(By.LinkText("На головну"));
        Assert.Equal("4", Visible(By.Id("stat-rooms")).Text);
    }

    /// <summary>Б8. Фільтр списку бронювань за кімнатою показує лише бронювання цієї кімнати.</summary>
    [Fact]
    public void Bookings_FilterByRoom_ShowsOnlyThatRoom()
    {
        // Arrange
        Open("/Bookings");
        Assert.Equal(2, Count(By.CssSelector("tr.booking-row")));

        // Act
        SelectText(By.Id("roomId"), "Борисфен");
        Submit(By.Id("filter-apply"));
        WaitUrlContains("roomId=");

        // Assert
        var rooms = Driver.FindElements(By.CssSelector("tr.booking-row .booking-room")).Select(e => e.Text).ToList();
        Assert.Single(rooms);
        Assert.All(rooms, r => Assert.Equal("Борисфен", r));
        Screenshot("B8_filter");
    }
}
