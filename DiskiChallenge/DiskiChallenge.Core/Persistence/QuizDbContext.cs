using DiskiChallenge.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace DiskiChallenge.Core.Persistence;

public sealed class QuizDbContext(DbContextOptions<QuizDbContext> options) : DbContext(options)
{
    public DbSet<GuessSubmission> Guesses => Set<GuessSubmission>();
    public DbSet<GameRound> Rounds => Set<GameRound>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<PlayerSession> Players => Set<PlayerSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var guess = modelBuilder.Entity<GuessSubmission>();
        guess.ToTable("Guesses");
        guess.HasKey(value => new { value.PlayerId, value.RequestId });
        guess.HasIndex(value => new { value.RoundId, value.PlayerId, value.AttemptNumber }).IsUnique();
        guess.HasIndex(value => new { value.RoundId, value.PlayerId }).IsUnique().HasFilter("\"Correct\" = TRUE");
        guess.HasOne<PlayerSession>().WithMany().HasForeignKey(value => value.PlayerId).OnDelete(DeleteBehavior.Cascade);
        guess.HasOne<GameRound>().WithMany().HasForeignKey(value => value.RoundId).OnDelete(DeleteBehavior.Cascade);

        var round = modelBuilder.Entity<GameRound>();
        round.ToTable("Rounds");
        round.HasKey(value => value.Id);
        round.Property(value => value.QuestionBankId).HasMaxLength(64).HasDefaultValue("sample-v1");
        round.Property(value => value.TotalRounds).HasDefaultValue(3);
        round.Property(value => value.QuestionId).HasMaxLength(64).IsRequired();
        round.Property(value => value.GameNumber).HasDefaultValue(1);
        round.HasIndex(value => new { value.RoomId, value.GameNumber, value.Number }).IsUnique();
        round.HasOne<Room>().WithMany().HasForeignKey(value => value.RoomId).OnDelete(DeleteBehavior.Cascade);

        var room = modelBuilder.Entity<Room>();
        room.ToTable("Rooms");
        room.HasKey(value => value.Id);
        room.Property(value => value.IsSinglePlayer).HasDefaultValue(false);
        room.Property(value => value.RoundCount).HasDefaultValue(5);
        room.Property(value => value.RoundDurationSeconds).HasDefaultValue(120);
        room.Property(value => value.Code).HasMaxLength(6).IsRequired();
        room.HasIndex(value => value.Code).IsUnique();
        room.Property(value => value.HostTokenHash).HasMaxLength(64).IsRequired();
        room.HasIndex(value => value.ExpiresAt);

        var player = modelBuilder.Entity<PlayerSession>();
        player.ToTable("Players");
        player.HasKey(value => value.Id);
        player.Property(value => value.Nickname).HasMaxLength(24).IsRequired();
        player.Property(value => value.NormalizedNickname).HasMaxLength(48).IsRequired();
        player.Property(value => value.TokenHash).HasMaxLength(64).IsRequired();
        player.HasIndex(value => new { value.RoomId, value.NormalizedNickname }).IsUnique();
        player.HasOne<Room>().WithMany().HasForeignKey(value => value.RoomId).OnDelete(DeleteBehavior.Cascade);
    }
}
