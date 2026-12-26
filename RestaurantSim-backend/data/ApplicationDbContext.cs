using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using RestaurantSim.Models;
using RestaurantSim.Models.restaurant;

namespace RestaurantSim.Data;

public class ApplicationDbContext : IdentityDbContext<IdentityUser>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<GameSession> GameSessions => Set<GameSession>();
    public DbSet<Ronde> Rondes => Set<Ronde>();
    public DbSet<Beslissing> Beslissingen => Set<Beslissing>();
    public DbSet<KPI> KPIs => Set<KPI>();
    public DbSet<Feedback> Feedbacks => Set<Feedback>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<SessionParticipant> SessionParticipants =>
        Set<SessionParticipant>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<Goal> Goals => Set<Goal>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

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

            participant.HasOne<Team>()
                .WithMany()
                .HasForeignKey(p => p.TeamId)
                .OnDelete(DeleteBehavior.Restrict);

        });

        builder.Entity<Team>(team =>
        {
            team.HasKey(t => t.Id);

            team.Property(t => t.Name)
                .IsRequired()
                .HasMaxLength(50);

            team.Property(t => t.JoinCode)
                .IsRequired()
                .HasMaxLength(6);

            team.HasIndex(t => t.JoinCode)
                .IsUnique();

            team.Property(t => t.Strategie)
                .IsRequired();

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
        
        builder.Entity<Restaurant>(restaurant =>
        {
            restaurant.HasKey(r => r.Id);

            restaurant.Property(r => r.Naam)
                .IsRequired()
                .HasMaxLength(100);

            restaurant.Property(r => r.Kas)
                .HasPrecision(18, 2);

            // 1-to-1 link naar Team
            restaurant.HasOne(r => r.Team)
                .WithOne(t => t.Restaurant)
                .HasForeignKey<Restaurant>(r => r.TeamId)
                .OnDelete(DeleteBehavior.Cascade);

            restaurant.HasIndex(r => r.TeamId)
                .IsUnique();

            // Owned types 
            restaurant.OwnsOne(r => r.Keuken, k =>
            {
                k.Property(x => x.IngredientenHoeveelheid).HasPrecision(18, 2);
            });

            restaurant.OwnsOne(r => r.Vloer);

            restaurant.OwnsOne(r => r.Sales, s =>
            {
                s.Property(x => x.Advertenties).HasPrecision(18, 2);
                s.Property(x => x.Events).HasPrecision(18, 2);
                s.Property(x => x.SalesStaffSalaris).HasPrecision(18, 2);
                s.Property(x => x.GemiddeldePrijs).HasPrecision(18, 2);
            });

            restaurant.OwnsOne(r => r.Hr, h =>
            {
                h.Property(x => x.Trainingsbudget).HasPrecision(18, 2);
                h.Property(x => x.Personeelsvoorzieningen).HasPrecision(18, 2);
                h.Property(x => x.PersoneelZorg).HasPrecision(18, 2);
            });

            restaurant.OwnsOne(r => r.Financien, f =>
            {
                f.Property(x => x.LeningAanvragen).HasPrecision(18, 2);
                f.Property(x => x.Aflossen).HasPrecision(18, 2);
                f.Property(x => x.Investeren).HasPrecision(18, 2);
            });

            restaurant.OwnsOne(r => r.Statistieken, st =>
            {
                st.Property(x => x.TotaleKosten).HasPrecision(18, 2);
                st.Property(x => x.TotaleInkomsten).HasPrecision(18, 2);
                st.Property(x => x.SalarisKosten).HasPrecision(18, 2);
            });
        });

        builder.Entity<Ronde>(ronde =>
        {
            ronde.HasKey(r => r.Id);

            ronde.Property(r => r.RondeStatus)
                .IsRequired();

            ronde.HasIndex(r => new { r.GameSessionId, r.RondeNummer })
                .IsUnique();

            ronde.HasOne<GameSession>()
                .WithMany()
                .HasForeignKey(r => r.GameSessionId)
                .OnDelete(DeleteBehavior.Cascade);

            ronde.HasOne<Event>()
                .WithMany()
                .HasForeignKey(r => r.EventId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Beslissing>(beslissing =>
        {
            beslissing.HasKey(b => b.Id);

            beslissing.Property(b => b.Aspect)
                .IsRequired();

            beslissing.Property(b => b.Keuze)
                .IsRequired();

            beslissing.HasOne<Team>()
                .WithMany()
                .HasForeignKey(b => b.TeamId)
                .OnDelete(DeleteBehavior.Restrict);

            beslissing.HasOne<Ronde>()
                .WithMany()
                .HasForeignKey(b => b.RondeId)
                .OnDelete(DeleteBehavior.Restrict);

            beslissing.HasIndex(b => new { b.TeamId, b.RondeId })
                .IsUnique();
        });

        builder.Entity<Feedback>(feedback =>
        {
            feedback.HasKey(f => f.Id);

            feedback.Property(f => f.Feedback_Tekst)
                .IsRequired();

            feedback.HasOne<Team>()
                .WithMany()
                .HasForeignKey(f => f.TeamId)
                .OnDelete(DeleteBehavior.Restrict);

            feedback.HasOne<Ronde>()
                .WithMany()
                .HasForeignKey(f => f.RondeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Event>(gameEvent =>
        {
            gameEvent.HasKey(e => e.Id);

            gameEvent.Property(e => e.E_naam)
                .IsRequired();

            gameEvent.Property(e => e.Beschrijving)
                .IsRequired();

            gameEvent.Property(e => e.Effect)
                .IsRequired();

            gameEvent.HasOne<GameSession>()
                .WithMany()
                .HasForeignKey(e => e.GameSessionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<KPI>(kpi =>
        {
            kpi.HasKey(k => k.Id);

            kpi.Property(k => k.Waarde)
                .HasPrecision(18, 2);

            kpi.Property(k => k.KPI_Naam)
                .IsRequired();

            kpi.HasOne<Team>()
                .WithMany()
                .HasForeignKey(k => k.TeamId)
                .OnDelete(DeleteBehavior.Restrict);

            kpi.HasOne<Ronde>()
                .WithMany()
                .HasForeignKey(k => k.RondeId)
                .OnDelete(DeleteBehavior.Restrict);

            kpi.HasIndex(k => new
            {
                k.TeamId,
                k.RondeId,
                k.KPI_Naam
            }).IsUnique();
        });
    }
}