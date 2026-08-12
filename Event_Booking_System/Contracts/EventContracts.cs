using Event_Booking_System.Models;

namespace Event_Booking_System.Contracts;

/// <summary>Payload for creating a new event.</summary>
public record CreateEventRequest(
    string Name,
    string Venue,
    DateTimeOffset StartsAtUtc,
    int TotalSeats);

/// <summary>Payload for reserving one or more seats on an event.</summary>
public record ReserveSeatRequest(int Seats = 1);

/// <summary>What we return to callers. Keeps the xmin token out of the public shape.</summary>
public record EventResponse(
    Guid Id,
    string Name,
    string Venue,
    DateTimeOffset StartsAtUtc,
    int TotalSeats,
    int AvailableSeats)
{
    public static EventResponse From(Event e) =>
        new(e.Id, e.Name, e.Venue, e.StartsAtUtc, e.TotalSeats, e.AvailableSeats);
}
