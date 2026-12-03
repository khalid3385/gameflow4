using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using RestaurantSim.Models;

namespace RestaurantSim.Data;

public class ApplicationDbContext : IdentityDbContext<IdentityUser>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<GameSession> GameSessions => Set<GameSession>();
    public DbSet<SessionParticipant> SessionParticipants =>
        Set<SessionParticipant>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<Goal> Goals => Set<Goal>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // These properties are written using DateTime.UtcNow.
        // SQL Server does not preserve DateTime.Kind.
        var utcConverter = new ValueConverter<DateTime, DateTime>(
            value => value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

        builder.Entity<GameSession>(session =>
        {
            session.Property(s => s.JoinCode)
                .IsRequired()
                .HasMaxLength(6);

            session.HasIndex(s => s.JoinCode)
                .IsUnique();

            session.Property(s => s.CreatorId)
                .IsRequired();

            session.Property(s => s.CreatedAtUtc)
                .HasConversion(utcConverter);

            session.Property(s => s.StartedAtUtc)
                .HasConversion(utcConverter);

            session.HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(s => s.CreatorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SessionParticipant>(participant =>
        {
            participant.Property(p => p.Nickname)
                .IsRequired();

            participant.Property(p => p.JoinedAtUtc)
                .HasConversion(utcConverter);

            participant.HasOne<GameSession>()
                .WithMany()
                .HasForeignKey(p => p.GameSessionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Team>(team =>
        {
            team.Property(t => t.Name)
                .IsRequired()
                .HasMaxLength(50);

            team.Property(t => t.JoinCode)
                .IsRequired()
                .HasMaxLength(6);

            team.HasIndex(t => t.JoinCode)
                .IsUnique();

            team.HasOne(t => t.GameSession)
                .WithMany(s => s.Teams)
                .HasForeignKey(t => t.GameSessionId)
                .OnDelete(DeleteBehavior.Cascade);

            team.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_Teams_ProfileNumber",
                    "[ProfileNumber] BETWEEN 1 AND 8");
            });
        });

        builder.Entity<TeamMember>(member =>
        {
            member.Property(m => m.Name)
                .IsRequired()
                .HasMaxLength(50);

            member.HasOne(m => m.Team)
                .WithMany(t => t.Members)
                .HasForeignKey(m => m.TeamId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Goal>(goal =>
        {
            goal.Property(g => g.Description)
                .IsRequired()
                .HasMaxLength(200);

            goal.HasOne(g => g.Team)
                .WithMany(t => t.Goals)
                .HasForeignKey(g => g.TeamId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}