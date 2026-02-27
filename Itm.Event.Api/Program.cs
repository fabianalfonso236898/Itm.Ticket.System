using Itm.Event.Api.Dtos;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

var eventos = new List<EventDto>
{
    new(1, "Concierto ITM", 50000m, 100)
};

app.MapGet("/api/events/{id:int}", (int id) =>
{
    var evento = eventos.FirstOrDefault(e => e.Id == id);

    return evento is null
        ? Results.NotFound(new { Message = "Evento no encontrado" })
        : Results.Ok(evento);
})
.WithName("GetEventById")
.WithOpenApi();

app.MapPost("/api/events/reserve", (EventSillasRequest request) =>
{
    var index = eventos.FindIndex(e => e.Id == request.EventId);

    if (index < 0)
    {
        return Results.BadRequest(new { Message = "Evento no existe" });
    }

    var evento = eventos[index];

    if (request.Quantity <= 0)
    {
        return Results.BadRequest(new { Message = "La cantidad debe ser mayor a cero" });
    }

    if (evento.SillasDisponibles < request.Quantity)
    {
        return Results.BadRequest(new { Message = "No hay sillas suficientes" });
    }

    var actualizado = evento with
    {
        SillasDisponibles = evento.SillasDisponibles - request.Quantity
    };

    eventos[index] = actualizado;

    return Results.Ok(actualizado);
})
.WithName("ReserveSeats")
.WithOpenApi();

app.MapPost("/api/events/release", (EventSillasRequest request) =>
{
    var index = eventos.FindIndex(e => e.Id == request.EventId);

    if (index < 0)
    {
        return Results.BadRequest(new { Message = "Evento no existe" });
    }

    if (request.Quantity <= 0)
    {
        return Results.BadRequest(new { Message = "La cantidad debe ser mayor a cero" });
    }

    var evento = eventos[index];

    var actualizado = evento with
    {
        SillasDisponibles = evento.SillasDisponibles + request.Quantity
    };

    eventos[index] = actualizado;

    return Results.Ok(actualizado);
})
.WithName("ReleaseSeats")
.WithOpenApi();

app.Run();