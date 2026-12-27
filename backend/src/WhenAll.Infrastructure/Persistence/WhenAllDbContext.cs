using Microsoft.EntityFrameworkCore;
using WhenAll.Domain.Entities;

namespace WhenAll.Infrastructure.Persistence;

public sealed class WhenAllDbContext(DbContextOptions<WhenAllDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<RoomDay> RoomDays => Set<RoomDay>();
    public DbSet<Participant> Participants => Set<Participant>();
    public DbSet<AvailabilityBlock> AvailabilityBlocks => Set<AvailabilityBlock>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WhenAllDbContext).Assembly);
    }
}
