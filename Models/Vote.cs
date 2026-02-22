using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SecurePoll.Models
{
    public class PollOption
    {
        public int Id { get; set; }

        [Required, MaxLength(500)]
        [Display(Name = "Option Text")]
        public string OptionText { get; set; } = string.Empty;

        /// <summary>
        /// Direct imgur image URL (i.imgur.com) shown alongside this option.
        /// Users should right-click the image and select "Copy Image Address".
        /// </summary>
        [MaxLength(1000)]
        [Display(Name = "Image URL (Direct Link)")]
        [RegularExpression(@"^https:\/\/i\.imgur\.com\/[a-zA-Z0-9]+\.(jpg|jpeg|png|gif|gifv|webp)$",
            ErrorMessage = "Please provide a direct imgur image link (https://i.imgur.com/...). Right-click an imgur image and select 'Copy Image Address'.")]
        public string? ImageUrl { get; set; }

        public int PollId { get; set; }

        [ForeignKey("PollId")]
        public virtual Poll? Poll { get; set; }

        public virtual ICollection<Vote> Votes { get; set; } = new List<Vote>();

        [NotMapped]
        public int VoteCount => Votes?.Count ?? 0;

        [NotMapped]
        public double Percentage { get; set; }

        /// <summary>Returns the direct image URL (already validated as direct link).</summary>
        [NotMapped]
        public string? DirectImageUrl => ImageUrl;
    }

    public class Vote
    {
        public int Id { get; set; }

        public DateTime VotedAt { get; set; } = DateTime.UtcNow;

        public int PollId { get; set; }
        [ForeignKey("PollId")]
        public virtual Poll? Poll { get; set; }

        public int PollOptionId { get; set; }
        [ForeignKey("PollOptionId")]
        public virtual PollOption? PollOption { get; set; }

        /// <summary>Every vote is tied to a registered account — never null.</summary>
        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey("UserId")]
        public virtual ApplicationUser? User { get; set; }
    }
}