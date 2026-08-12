using Event_Booking_System.Contracts;
using Event_Booking_System.Data;
using Event_Booking_System.Models;
using Microsoft.EntityFrameworkCore;

namespace Event_Booking_System.Endpoints;

public static class EventEndpoints
{
    public static IEndpointRouteBuilder MapEventEndpoints(this IEndpointRouteBuilder app)
    {
        var events = app.MapGroup("/events").WithTags("Events");

        events.MapGet("/", GetAllEvents);
        events.MapGet("/{id:guid}", GetEventById);
        events.MapPost("/", CreateEvent);
        events.MapPost("/{id:guid}/reserve-seat", ReserveSeat);

        return app;
    }

    private static async Task<IResult> GetAllEvents(EventDbContext db, CancellationToken ct)
    {
        var results = await db.Events
            .AsNoTracking()
            .OrderBy(e => e.StartsAtUtc)
            .Select(e => EventResponse.From(e))
            .ToListAsync(ct);

        return Results.Ok(results);
    }

    private static async Task<IResult> GetEventById(Guid id, EventDbContext db, CancellationToken ct)
    {
        var ev = await db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);
        return ev is null ? Results.NotFound() : Results.Ok(EventResponse.From(ev));
    }

    private static async Task<IResult> CreateEvent(
        CreateEventRequest request, EventDbContext db, ILogger<Program> logger, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["name"] = ["Name is required."]
            });

        if (request.TotalSeats <= 0)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["totalSeats"] = ["TotalSeats must be greater than zero."]
            });

        var ev = new Event
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Venue = request.Venue.Trim(),
            StartsAtUtc = request.StartsAtUtc,
            TotalSeats = request.TotalSeats,
            AvailableSeats = request.TotalSeats
        };

        db.Events.Add(ev);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Created event {EventId} '{EventName}' with {TotalSeats} seats",
            ev.Id, ev.Name, ev.TotalSeats);

        return Results.Created($"/events/{ev.Id}", EventResponse.From(ev));
    }

    /// <summary>
    /// Reserves seats on an event: read, check availability, decrement, save.
    /// NOTE: this is intentionally NOT concurrency-safe yet — two callers racing
    /// for the last seat can both succeed. Optimistic concurrency (xmin token +
    /// retry) is planned for a later phase; see the TODO in EventDbContext.
    /// </summary>
    private static async Task<IResult> ReserveSeat(
        Guid id,
        ReserveSeatRequest request,
        EventDbContext db,
        ILogger<Program> logger,
        CancellationToken ct)
    {
        var seatsWanted = request.Seats <= 0 ? 1 : request.Seats;

        var ev = await db.Events.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (ev is null)
            return Results.NotFound();

        if (ev.AvailableSeats < seatsWanted)
        {
            logger.LogInformation(
                "Reservation rejected for event {EventId}: wanted {Wanted}, only {Available} left",
                id, seatsWanted, ev.AvailableSeats);
            return Results.Conflict(new
            {
                message = "Not enough seats available.",
                requested = seatsWanted,
                available = ev.AvailableSeats
            });
        }

        ev.AvailableSeats -= seatsWanted;
        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Reserved {Seats} seat(s) on event {EventId}; {Remaining} remaining",
            seatsWanted, id, ev.AvailableSeats);
        return Results.Ok(EventResponse.From(ev));
    }
}
