using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Identity.UI.Services;
using NorthwindWeb.Models;

namespace NorthwindWeb.Services;

public sealed class OrderNotificationService : IOrderNotificationService
{
    private readonly IEmailSender _emailSender;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<OrderNotificationService> _logger;

    public OrderNotificationService(
        IEmailSender emailSender,
        IConfiguration config,
        IWebHostEnvironment env,
        ILogger<OrderNotificationService> logger)
    {
        _emailSender = emailSender;
        _config = config;
        _env = env;
        _logger = logger;
    }

    public async Task<bool> SendOrderCreatedAsync(Order order)
    {
        var recipient = _config["Email:NotificationTo"];
        if (string.IsNullOrWhiteSpace(recipient))
        {
            _logger.LogWarning(
                "Email:NotificationTo no está configurado. No se enviará notificación para el pedido {OrderId}.",
                order.OrderId);
            return false;
        }

        var html = await BuildOrderCreatedHtmlAsync(order);

        var subject = $"Northwind — Nuevo Pedido #{order.OrderId}";

        // Si el envío falla, la excepción sale hacia el controlador.
        await _emailSender.SendEmailAsync(recipient, subject, html);
        return true;
    }

    public async Task<string> BuildOrderCreatedHtmlAsync(Order order)
    {
        var templatePath = Path.Combine(
            _env.ContentRootPath, "Services", "EmailTemplates", "PedidoCreado.html");

        var html = await File.ReadAllTextAsync(templatePath);

        var enc = HtmlEncoder.Default;

        // --- Valores del pedido ---
        html = html.Replace("{{OrderId}}",
            enc.Encode(order.OrderId.ToString()));

        html = html.Replace("{{OrderDate}}",
            enc.Encode(order.OrderDate.HasValue
                ? order.OrderDate.Value.ToString("dd/MM/yyyy")
                : "—"));

        html = html.Replace("{{CustomerId}}",
            enc.Encode(order.CustomerId ?? "—"));

        html = html.Replace("{{CustomerName}}",
            enc.Encode(order.Customer?.CompanyName ?? "—"));

        html = html.Replace("{{ShipCity}}",
            enc.Encode(order.ShipCity ?? "—"));

        html = html.Replace("{{ShipCountry}}",
            enc.Encode(order.ShipCountry ?? "—"));

        html = html.Replace("{{ShipName}}",
            enc.Encode(order.ShipName ?? "—"));

        html = html.Replace("{{Freight}}",
            enc.Encode(order.Freight.HasValue
                ? order.Freight.Value.ToString("F2")
                : "—"));

        // --- Tabla de detalles ---
        var detailsHtml = BuildDetailsTable(order.OrderDetails, enc);
        html = html.Replace("{{OrderDetailsTable}}", detailsHtml);

        html = html.Replace("{{GeneratedAt}}",
            enc.Encode(DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss")));

        return html;
    }

    private static string BuildDetailsTable(
        IEnumerable<OrderDetail> details,
        HtmlEncoder enc)
    {
        if (!details.Any())
        {
            return "<tr><td colspan=\"5\" style=\"padding:10px 12px;text-align:center;color:#888888;\">"
                 + "Sin líneas de detalle"
                 + "</td></tr>";
        }

        var sb = new StringBuilder();
        bool alt = false;

        foreach (var d in details)
        {
            var importe = d.Quantity * d.UnitPrice * (1 - d.Discount);
            var rowBg = alt ? "background-color:#f0f7f4;" : "background-color:#ffffff;";
            alt = !alt;

            sb.Append("<tr style=\"").Append(rowBg).AppendLine("\">");

            var producto = string.IsNullOrWhiteSpace(d.Product?.ProductName)
                ? d.ProductId.ToString()
                : d.Product.ProductName;
            sb.Append("  <td style=\"padding:9px 12px;border-bottom:1px solid #e8e8e8;\">")
              .Append(enc.Encode(producto))
              .AppendLine("</td>");

            // Cantidad
            sb.Append("  <td style=\"padding:9px 12px;text-align:center;border-bottom:1px solid #e8e8e8;\">")
              .Append(enc.Encode(d.Quantity.ToString()))
              .AppendLine("</td>");

            // Precio unitario
            sb.Append("  <td style=\"padding:9px 12px;text-align:right;border-bottom:1px solid #e8e8e8;\">")
              .Append(enc.Encode(d.UnitPrice.ToString("F2")))
              .AppendLine("</td>");

            // Descuento
            sb.Append("  <td style=\"padding:9px 12px;text-align:right;border-bottom:1px solid #e8e8e8;\">")
              .Append(enc.Encode((d.Discount * 100).ToString("F1")))
              .Append("%")
              .AppendLine("</td>");

            // Importe
            sb.Append("  <td style=\"padding:9px 12px;text-align:right;border-bottom:1px solid #e8e8e8;\">")
              .Append(enc.Encode(importe.ToString("F2")))
              .AppendLine("</td>");

            sb.AppendLine("</tr>");
        }

        return sb.ToString();
    }
}
