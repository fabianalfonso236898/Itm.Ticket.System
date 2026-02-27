using System.Net;
using Itm.Booking.Api.Dtos;
using Microsoft.Extensions.Http.Resilience;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services
    .AddHttpClient("EventClient", client =>
    {
        client.BaseAddress = new Uri("http://localhost:5010");
        client.Timeout = TimeSpan.FromSeconds(5);
    })
    .AddStandardResilienceHandler();

builder.Services
    .AddHttpClient("DiscountClient", client =>
    {
        client.BaseAddress = new Uri("http://localhost:5240");
        client.Timeout = TimeSpan.FromSeconds(5);
    })
    .AddStandardResilienceHandler();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapPost("/api/bookings", async (BookingRequestDto request, IHttpClientFactory factory) =>
{

    var eventClient = factory.CreateClient("EventClient");
    var discountClient = factory.CreateClient("DiscountClient");

    try
    {
        var eventHttpTask = eventClient.GetAsync($"/api/events/{request.EventId}");
        var discountHttpTask = discountClient.GetAsync($"/api/discounts/{request.DiscountCode}");

        await Task.WhenAll(eventHttpTask, discountHttpTask);

        var eventHttpResponse = await eventHttpTask;
        var discountHttpResponse = await discountHttpTask;

        if (eventHttpResponse.StatusCode == HttpStatusCode.NotFound)
        {
            return Results.NotFound(new { Message = "Evento no encontrado" });
        }

        if (!eventHttpResponse.IsSuccessStatusCode)
        {
            return Results.Problem($"Error consultando evento: {(int)eventHttpResponse.StatusCode}");
        }

        if (discountHttpResponse.StatusCode == HttpStatusCode.NotFound)
        {
            return Results.NotFound(new { Message = "Código de descuento no válido" });
        }

        if (!discountHttpResponse.IsSuccessStatusCode)
        {
            return Results.Problem($"Error consultando descuento: {(int)discountHttpResponse.StatusCode}");
        }

        var evento = await eventHttpResponse.Content.ReadFromJsonAsync<EventDto>();
        var descuento = await discountHttpResponse.Content.ReadFromJsonAsync<DiscountDto>();

        if (evento is null)
        {
            return Results.Problem("Evento esta vacio");
        }

        if (descuento is null)
        {
            return Results.Problem("No hay descuento disponible");
        }

        var subtotal = evento.PrecioBase * request.Tickets;
        var valorDescuento = subtotal * descuento.Porcentaje;
        var totalPagar = subtotal - valorDescuento;

        var reservaRequest = new EventSillasRequestDto(request.EventId, request.Tickets);

        var reserveResponse = await eventClient.PostAsJsonAsync("/api/events/reserve", reservaRequest);

        if (!reserveResponse.IsSuccessStatusCode)
        {
            return Results.BadRequest(new { Message = "No hay sillas suficientes" });
        }

        try
        {
            var pagoExitoso = Random.Shared.Next(1, 11) > 5;

            if (!pagoExitoso)
            {
                throw new Exception("Pago rechazado");
            }

            var factura = new BookingInvoiceDto(
                "Exito",
                "¡Disfruta el concierto ITM!",
                evento.Id,
                evento.Nombre,
                request.Tickets,
                evento.PrecioBase,
                subtotal,
                descuento.Porcentaje,
                valorDescuento,
                totalPagar,
                DateTime.UtcNow
            );

            return Results.Ok(factura);
        }
        catch (Exception ex)
        {
            await eventClient.PostAsJsonAsync("/api/events/release", reservaRequest);

            return Results.Problem(
                title: "Pago rechazado",
                detail: $"El pago falló y las sillas fueron devueltas.",
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }
    catch (Exception ex)
    {
        return Results.Problem($"Error inesperado {ex.Message}");
    }
})
.WithName("CreateBooking")
.WithOpenApi();

app.Run();