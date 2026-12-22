namespace NorthwindWeb.Services;

public interface IOrderNotificationService
{
    /// <summary>
    /// Avisa que el pedido ya quedó guardado. Devuelve false si no hay
    /// destinatario configurado. Una falla SMTP se propaga y no revierte el pedido.
    /// </summary>
    Task<bool> SendOrderCreatedAsync(NorthwindWeb.Models.Order order);
}
