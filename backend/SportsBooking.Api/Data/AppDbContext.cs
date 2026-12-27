using Microsoft.EntityFrameworkCore;

namespace SportsBooking.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Court> Courts => Set<Court>();
    public DbSet<TimeSlot> TimeSlots => Set<TimeSlot>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<SlotReservation> SlotReservations => Set<SlotReservation>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<CourtBlock> CourtBlocks => Set<CourtBlock>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AppUser>().ToTable("Users", "users");
        modelBuilder.Entity<Court>().ToTable("Courts", "courts");
        modelBuilder.Entity<TimeSlot>().ToTable("TimeSlots", "schedules");
        modelBuilder.Entity<Booking>().ToTable("Bookings", "bookings");
        modelBuilder.Entity<SlotReservation>().ToTable("SlotReservations", "bookings");
        modelBuilder.Entity<Payment>().ToTable("Payments", "payments");
        modelBuilder.Entity<Notification>().ToTable("Notifications", "notifications");
        modelBuilder.Entity<OutboxMessage>().ToTable("OutboxMessages", "shared");
        modelBuilder.Entity<CourtBlock>().ToTable("CourtBlocks", "schedules");

        modelBuilder.Entity<AppUser>().HasIndex(x => x.Email).IsUnique();
        modelBuilder.Entity<AppUser>().Property(x => x.Email).HasMaxLength(200);
        modelBuilder.Entity<AppUser>().Property(x => x.FullName).HasMaxLength(150);

        modelBuilder.Entity<Court>().Property(x => x.PricePerHour).HasPrecision(12, 2);
        modelBuilder.Entity<Booking>().Property(x => x.TotalPrice).HasPrecision(12, 2);
        modelBuilder.Entity<Booking>().HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<Booking>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Booking>().HasOne(x => x.Court).WithMany().HasForeignKey(x => x.CourtId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Booking>().HasOne(x => x.TimeSlot).WithMany().HasForeignKey(x => x.SlotId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SlotReservation>().HasOne<Booking>().WithMany().HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<SlotReservation>().HasOne<Court>().WithMany().HasForeignKey(x => x.CourtId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SlotReservation>().HasOne<TimeSlot>().WithMany().HasForeignKey(x => x.SlotId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Payment>().HasOne<Booking>().WithMany().HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Notification>().HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<CourtBlock>().HasOne(x => x.Court).WithMany().HasForeignKey(x => x.CourtId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<CourtBlock>().HasOne<TimeSlot>().WithMany().HasForeignKey(x => x.SlotId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CourtBlock>().HasIndex(x => new { x.CourtId, x.BookingDate, x.SlotId });

        // PostgreSQL partial unique index: chỉ một lượt HELD/CONFIRMED cho cùng sân-ngày-khung giờ.
        modelBuilder.Entity<SlotReservation>()
            .HasIndex(x => new { x.CourtId, x.BookingDate, x.SlotId })
            .IsUnique()
            .HasFilter("\"Status\" IN ('HELD', 'CONFIRMED')");

        modelBuilder.Entity<SlotReservation>().HasIndex(x => new { x.Status, x.ExpiresAt });
        modelBuilder.Entity<Payment>().Property(x => x.Amount).HasPrecision(12, 2);
        modelBuilder.Entity<Payment>().HasIndex(x => x.ProviderTransactionId).IsUnique();
        modelBuilder.Entity<OutboxMessage>().HasIndex(x => new { x.ProcessedAt, x.CreatedAt });
        modelBuilder.Entity<Notification>().HasIndex(x => new { x.UserId, x.CreatedAt });
    }
}
