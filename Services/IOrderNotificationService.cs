namespace NorthwindWeb.Services;

public interface IOrderNotificationService
{
    Task SendOrderCreatedAsync(NorthwindWeb.Models.Order order);
}
