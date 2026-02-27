namespace Itm.Booking.Api.Dtos;

public record BookingInvoiceDto(
    string Estado,
    string Mensaje,
    int EventId,
    string Evento,
    int Tickets,
    decimal PrecioBase,
    decimal Subtotal,
    decimal PorcentajeDescuento,
    decimal ValorDescuento,
    decimal TotalPagar,
    DateTime FechaUtc);