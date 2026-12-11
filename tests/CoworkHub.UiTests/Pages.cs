using OpenQA.Selenium;

namespace CoworkHub.UiTests;

/// <summary>Сторінка-об'єкт форми бронювання: кроки заповнення в одному місці.</summary>
public class BookingForm
{
    private readonly UiActions _ui;
    public BookingForm(UiActions ui) => _ui = ui;

    public BookingForm Room(string name) { _ui.SelectText(By.Id("RoomId"), name); return this; }
    public BookingForm Member(string name) { _ui.SelectText(By.Id("MemberId"), name); return this; }
    public BookingForm Date(string iso) { _ui.SetDate(By.Id("Date"), iso); return this; }
    public BookingForm Start(string hhmm) { _ui.SelectValue(By.Id("StartTime"), hhmm); return this; }
    public BookingForm Duration(int minutes) { _ui.SelectValue(By.Id("DurationMinutes"), minutes.ToString()); return this; }
    public BookingForm Guests(int n) { _ui.Type(By.Id("Guests"), n.ToString()); return this; }
    public BookingForm Purpose(string text) { _ui.Type(By.Id("Purpose"), text); return this; }
    public void Submit() => _ui.Submit(By.Id("booking-save"));
}

/// <summary>Мінімальний набір дій, які сторінки-об'єкти беруть із базового класу тесту.</summary>
public interface UiActions
{
    void SelectText(By by, string text);
    void SelectValue(By by, string value);
    void SetDate(By by, string isoDate);
    void Type(By by, string text);
    void Click(By by);
    void Submit(By button);
}
