using Core.Services;
using Xunit;

namespace Core.Tests.Services;

public class NotificationsServiceTests
{
    private readonly NotificationsService _service = new();

    [Fact]
    public void NotificationsService_History_IsInitiallyEmpty()
    {
        Assert.Empty(_service.History);
        Assert.Equal(0, _service.Unread);
    }

    [Fact]
    public void NotificationsService_Show_RaisesOnShow()
    {
        var shown = new List<Notification>();
        _service.OnShow += shown.Add;
        _service.Show("Title", "Content");

        var notification = Assert.Single(_service.History);
        Assert.Same(notification, Assert.Single(shown));
        Assert.Equal("Title", notification.Title);
        Assert.Equal("Content", notification.Message);
        Assert.Equal(1, _service.Unread);
    }

    [Fact]
    public void NotificationsService_MarkRead_KeepsHistory()
    {
        _service.Info("First");
        _service.Info("Second");
        Assert.Equal(2, _service.Unread);
        _service.MarkRead();

        Assert.Equal(0, _service.Unread);
        Assert.Equal(["Second", "First"], _service.History.Select(n => n.Title));
    }

    [Fact]
    public void NotificationsService_Clear_ResetsUnreadCount()
    {
        _service.Warning("Test");
        int calls = 0;
        _service.OnChanged += () => calls++;
        _service.Clear();

        Assert.Empty(_service.History);
        Assert.Equal(0, _service.Unread);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void NotificationsService_History_KeepsLastFiftyEntries()
    {
        for (int i = 0; i <= 50; i++)
            _service.Info(i.ToString());

        Assert.Equal(50, _service.History.Count);
        for (int i = 0; i < _service.History.Count; i++)
        {
            Assert.Equal((50 - i).ToString(), _service.History[i].Title);
        }
    }

    [Theory]
    [InlineData(NotificationType.Info, 2000)]
    [InlineData(NotificationType.Success, 2000)]
    [InlineData(NotificationType.Warning, 3000)]
    [InlineData(NotificationType.Error, 4000)]
    public void NotificationsService_Show_SetsTypeAndDuration(
        NotificationType type,
        int duration
    )
    {
        switch (type)
        {
            case NotificationType.Info:
                _service.Info("Test");
                break;
            case NotificationType.Success:
                _service.Success("Test");
                break;
            case NotificationType.Warning:
                _service.Warning("Test");
                break;
            case NotificationType.Error:
                _service.Error("Test");
                break;
        }

        var notification = Assert.Single(_service.History);
        Assert.Equal(type, notification.Type);
        Assert.Equal(duration, notification.DurationMs);
    }
}
