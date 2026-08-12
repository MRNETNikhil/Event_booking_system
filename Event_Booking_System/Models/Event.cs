namespace Event_Booking_System.Models;

/// <summary>
/// A bookable event with a fixed number of seats.
/// Seat availability is the interesting bit: two users can race to grab the
/// last seat, so PostgreSQL's <c>xmin</c> system column is used as an EF Core
/// concurrency token (a shadow property configured in
/// <see cref="Data.EventDbContext"/>) to detect conflicting writes.
/// </summary>
public class Event
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    public required string Venue { get; set; }

    public DateTimeOffset StartsAtUtc { get; set; }

    /// <summary>Total seats the venue holds for this event. Never changes after creation.</summary>
    public int TotalSeats { get; set; }

    /// <summary>Seats still available to book. Decremented on each reservation.</summary>
    public int AvailableSeats { get; set; }
}
