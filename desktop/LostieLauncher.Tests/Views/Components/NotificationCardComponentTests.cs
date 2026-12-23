using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using LostieLauncher.Models;
using LostieLauncher.Views.Components;
using System.Globalization;

namespace LostieLauncher.Tests.Views.Components;

[Collection(AvaloniaCollection.Name)]
public class NotificationCardComponentTests(AvaloniaApplicationFixture fixture)
{
    [Theory]
    [InlineData(NotificationType.Info, "#FF4CAF50")]
    [InlineData(NotificationType.Warning, "#FFFFC107")]
    [InlineData(NotificationType.Exclamation, "#FFF44336")]
    public Task Card_ShowsItsTextsAndTheColorOfItsType(NotificationType type, string color) => fixture.Dispatch(() =>
    {
        var window = ThemedWindow.Create(new NotificationCardComponent { Title = "Title", Message = "Message", NotificationType = type, Date = new DateTime(2026, 12, 5) }, AppTheme.Volcarona);
        window.Show();

        var texts = window.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text);
        var stripe = window.GetVisualDescendants().OfType<Border>().Single(border => border.Width == 4);

        texts.ShouldBe(["Title", "Message", "05 Dec"]);
        stripe.Background.ShouldBeAssignableTo<ISolidColorBrush>()!.Color.ShouldBe(Color.Parse(color));
        window.Close();
    });

    [Fact]
    public Task Dates_WithASpanishSystem_AreStillInEnglish() => fixture.Dispatch(() =>
    {
        TestData.SettingsViewModel();
        var previous = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("es-ES");

        try
        {
            var dates = Enumerable.Range(1, 12).Select(month => new DateTime(2026, month, 5)).ToList();
            var cards = new StackPanel();
            cards.Children.AddRange(dates.Select(date => new NotificationCardComponent { Date = date }));
            cards.Children.AddRange(dates.Select(date => new NewsCardComponent { Date = date }));
            var window = ThemedWindow.Create(cards, AppTheme.Volcarona);
            window.Show();

            var shown = window.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).Where(text => text?.StartsWith("05 ") == true);

            string[] months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
            shown.ShouldBe([.. months.Select(month => $"05 {month}"), .. months.Select(month => $"05 {month} 2026")]);
            window.Close();
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = previous;
        }
    });
}
