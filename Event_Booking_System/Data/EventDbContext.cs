using Event_Booking_System.Models;
using Microsoft.EntityFrameworkCore;

namespace Event_Booking_System.Data;

public class EventDbContext(DbContextOptions<EventDbContext> options) : DbContext(options)
{
    public DbSet<Event> Events => Set<Event>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Venue).IsRequired().HasMaxLength(200);

            // TODO (concurrency / later phase): the "two users grab the last seat"
            // race is deliberately NOT handled yet. Planned approach is to use
            // PostgreSQL's xmin system column as an optimistic-concurrency token
            // (Npgsql's UseXminAsConcurrencyToken / property mapping) so a stale
            // write throws DbUpdateConcurrencyException and the reserve endpoint
            // retries. Left out of Phase 1 to keep the first build simple.
        });
    }
}
