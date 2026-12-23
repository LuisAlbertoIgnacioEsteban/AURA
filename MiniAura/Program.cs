using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.MapPost("/pedidos", async (Pedido pedido, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(pedido.Cliente))
        return Results.Problem("El cliente es requerido.", statusCode: 400);

    db.Pedidos.Add(pedido);
    await db.SaveChangesAsync();
    return Results.Created($"/pedidos/{pedido.Id}", pedido);
});

app.MapGet("/pedidos", async (HttpContext ctx, AppDbContext db) =>
{
    var rol = Rol(ctx);
    var taller = Taller(ctx);

    return await db.Pedidos.AsNoTracking()
        .Where(p => rol == "Admin" || p.TallerId == taller)
        .ToListAsync();
});


app.MapGet("/pedidos/{id:int}", async (int id, AppDbContext db) =>
{
    var pedido = await db.Pedidos.FindAsync(id);
    return pedido is null ? Results.NotFound() : Results.Ok(pedido);
});

app.MapPut("/pedidos/{id:int}", async (int id, Pedido datos, AppDbContext db) =>
{
    var pedido = await db.Pedidos.FindAsync(id);
    if (pedido is null) return Results.NotFound();

    pedido.Cliente = datos.Cliente;
    pedido.Pieza = datos.Pieza;
    pedido.Cantidad = datos.Cantidad;
    pedido.Precio = datos.Precio;
    pedido.TallerId = datos.TallerId;
    pedido.CustomFields = datos.CustomFields;

    await db.SaveChangesAsync();
    return Results.Ok(pedido);
});

app.MapDelete("/pedidos/{id:int}", async (int id, HttpContext ctx, AppDbContext db) =>
{
    if (Rol(ctx) != "Admin") return Results.StatusCode(403);

    var pedido = await db.Pedidos.FindAsync(id);
    if (pedido is null) return Results.NotFound();

    db.Pedidos.Remove(pedido);
    await db.SaveChangesAsync();
    return Results.NoContent();
});


app.MapGet("/metadata/entities", () => new[]
{
    new { name = "pedido", label = "Pedidos", endpoint = "/pedidos" }
});

app.MapGet("/metadata/pedido/fields", () => new object[]
{
    new { name = "cliente", label = "Cliente", type = "string", required = true },
    new { name = "pieza", label = "Pieza", type = "string", required = true },
    new { name = "cantidad", label = "Cantidad", type = "int", required = true },
    new { name = "precio", label = "Precio", type = "decimal", required = true },
    new { name = "material", label = "Material", type = "string", required = false, custom = true },
    new { name = "color", label = "Color", type = "string", required = false, custom = true }
});

app.MapGet("/metadata/pedido/form-config", () => new
{
    entity = "pedido",
    fields = new object[]
    {
        new { name = "cliente", control = "text", required = true },
        new { name = "pieza", control = "text", required = true },
        new { name = "cantidad", control = "number", required = true, min = 1 },
        new { name = "precio", control = "currency", required = true },
        new { name = "material", control = "select", options = new[] { "PLA", "PETG", "ABS" } },
        new { name = "color", control = "color" }
    }
});

app.MapGet("/metadata/pedido/list-config", () => new
{
    entity = "pedido",
    columns = new[]
    {
        new { name = "id", label = "Folio" },
        new { name = "cliente", label = "Cliente" },
        new { name = "pieza", label = "Pieza" },
        new { name = "cantidad", label = "Cantidad" },
        new { name = "precio", label = "Precio" }
    }
});

app.MapPost("/pedidos/bulk", async (List<Pedido> pedidos, HttpContext ctx, AppDbContext db) =>
{
    if (!PuedeEscribir(ctx)) return Results.StatusCode(403);

    db.Pedidos.AddRange(pedidos);
    await db.SaveChangesAsync();
    return Results.Created("/pedidos", pedidos);
});

static string Rol(HttpContext ctx) =>
    ctx.Request.Headers["X-Rol"].FirstOrDefault() ?? "Vendedor";

static int Taller(HttpContext ctx) =>
    int.TryParse(ctx.Request.Headers["X-TallerId"].FirstOrDefault(), out var t) ? t : 0;

static bool PuedeEscribir(HttpContext ctx) =>
    Rol(ctx) is "Admin" or "Gerente";

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
