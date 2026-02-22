using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SecurePoll.Models
{
    public class Poll
    {
        public int Id { get; set; }

        [Required, MaxLength(200)]
        [Display(Name = "Poll Question")]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        [Display(Name = "Description (optional)")]
        public string? Description { get; set; }

        [Display(Name = "Require CAPTCHA for voters")]
        public bool RequireCaptcha { get; set; } = false;

        [Display(Name = "Allow multiple votes per user")]
        public bool AllowMultipleVotes { get; set; } = false;

        [Display(Name = "Poll closes at (optional)")]
        public DateTime? ExpiresAt { get; set; }

        /// <summary>Optional imgur image URL shown at the top of the poll.</summary>
        [MaxLength(1000)]
        [Display(Name = "Cover Image URL (imgur, optional)")]
        public string? ImageUrl { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Required]
        public string CreatedByUserId { get; set; } = string.Empty;

        [ForeignKey("CreatedByUserId")]
        public virtual ApplicationUser? CreatedBy { get; set; }

        public virtual ICollection<PollOption> Options { get; set; } = new List<PollOption>();
        public virtual ICollection<Vote> Votes { get; set; } = new List<Vote>();

        [NotMapped]
        public int TotalVotes => Votes?.Count ?? 0;

        [NotMapped]
        public bool IsExpired => ExpiresAt.HasValue && ExpiresAt.Value < DateTime.UtcNow;

        [NotMapped]
        public bool IsOpen => IsActive && !IsExpired;
    }
}
