using Itm.Discount.Api.Dtos;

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

var descuentos = new List<DiscountDto>
{
    new("ITM50", 0.5m)
};

app.MapGet("/api/discounts/{code}", (string code) =>
{
    var descuento = descuentos.FirstOrDefault(d =>
        d.Codigo.Equals(code, StringComparison.OrdinalIgnoreCase));

    return descuento is null
        ? Results.NotFound(new { Message = "Código de descuento no existe" })
        : Results.Ok(descuento);
})
.WithName("GetDiscountByCode")
.WithOpenApi();

app.Run();