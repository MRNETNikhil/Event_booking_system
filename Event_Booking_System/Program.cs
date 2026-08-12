using Event_Booking_System.Data;
using Event_Booking_System.Endpoints;
using Event_Booking_System.Middleware;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// --- Logging -------------------------------------------------------------
// Structured logging with scopes so the correlation id flows into every line.
// JSON console output makes this greppable now and ready for log aggregation later.
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.JsonWriterOptions = new System.Text.Json.JsonWriterOptions { Indented = false };
});

// --- Services ------------------------------------------------------------
builder.Services.AddDbContext<EventDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("EventDb")));

builder.Services.AddOpenApi();

var app = builder.Build();

// --- Middleware pipeline -------------------------------------------------
app.UseMiddleware<CorrelationIdMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // OpenAPI JSON at /openapi/v1.json
}

// Apply any pending migrations on startup. Fine for a learning project; in
// production you'd run migrations as a separate step, not on app boot.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EventDbContext>();
    db.Database.Migrate();
}

// --- Endpoints -----------------------------------------------------------
app.MapGet("/health", () => Results.Ok(new { status = "healthy" })).WithTags("Health");
app.MapEventEndpoints();

app.Run();
