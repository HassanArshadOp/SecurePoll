using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SecurePoll.Models;

namespace SecurePoll.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Poll> Polls { get; set; }
        public DbSet<PollOption> PollOptions { get; set; }
        public DbSet<Vote> Votes { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Poll>(entity =>
            {
                entity.HasOne(p => p.CreatedBy)
                    .WithMany(u => u.Polls)
                    .HasForeignKey(p => p.CreatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasMany(p => p.Options)
                    .WithOne(o => o.Poll)
                    .HasForeignKey(o => o.PollId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(p => p.Votes)
                    .WithOne(v => v.Poll)
                    .HasForeignKey(v => v.PollId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<Vote>(entity =>
            {
                entity.HasOne(v => v.PollOption)
                    .WithMany(o => o.Votes)
                    .HasForeignKey(v => v.PollOptionId)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(v => v.User)
                    .WithMany()
                    .HasForeignKey(v => v.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
