using System.ComponentModel.DataAnnotations;

namespace SecurePoll.Models.ViewModels
{
    // ─── Account ───────────────────────────────────────────────────────────────

    public class RegisterViewModel
    {
        [Required, MaxLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, MinLength(6)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Compare("Password", ErrorMessage = "Passwords do not match.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class LoginViewModel
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember me")]
        public bool RememberMe { get; set; }
    }

    // ─── Poll Creation ─────────────────────────────────────────────────────────

    /// <summary>Represents a single option row in the create-poll form.</summary>
    public class PollOptionInput
    {
        [Required(ErrorMessage = "Option text is required.")]
        [MaxLength(500)]
        [Display(Name = "Option Text")]
        public string OptionText { get; set; } = string.Empty;

        /// <summary>Optional imgur link for this option.</summary>
        [MaxLength(1000)]
        [Display(Name = "Image URL (imgur, optional)")]
        public string? ImageUrl { get; set; }
    }

    public class CreatePollViewModel
    {
        [Required, MaxLength(200)]
        [Display(Name = "Poll Question")]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        [Display(Name = "Description (optional)")]
        public string? Description { get; set; }

        /// <summary>Optional cover image for the poll itself (imgur link).</summary>
        [MaxLength(1000)]
        [Display(Name = "Cover Image URL (imgur, optional)")]
        public string? ImageUrl { get; set; }

        [Display(Name = "Require CAPTCHA for voters")]
        public bool RequireCaptcha { get; set; } = false;

        [Display(Name = "Allow multiple votes per person")]
        public bool AllowMultipleVotes { get; set; } = false;

        [Display(Name = "Poll closes at (leave blank for no expiry)")]
        public DateTime? ExpiresAt { get; set; }

        [Required]
        public List<PollOptionInput> Options { get; set; } = new()
        {
            new PollOptionInput(),
            new PollOptionInput()
        };
    }

    // ─── Voting ────────────────────────────────────────────────────────────────

    public class CastVoteViewModel
    {
        public int PollId { get; set; }
        public string PollTitle { get; set; } = string.Empty;
        public string? PollDescription { get; set; }
        public string? PollImageUrl { get; set; }
        public bool RequireCaptcha { get; set; }
        public bool AllowMultipleVotes { get; set; }
        public bool IsOpen { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public List<PollOption> Options { get; set; } = new();

        // The logged-in user's display name (shown, not editable)
        public string VoterDisplayName { get; set; } = string.Empty;

        // Form field – just the selected option
        [Required(ErrorMessage = "Please select an option.")]
        [Display(Name = "Your choice")]
        public int SelectedOptionId { get; set; }

        public string? CaptchaToken { get; set; }

        // Whether this user already voted (single-vote mode)
        public bool AlreadyVoted { get; set; }
    }

    // ─── Results ───────────────────────────────────────────────────────────────

    public class PollResultsViewModel
    {
        public Poll Poll { get; set; } = null!;
        public List<OptionResult> OptionResults { get; set; } = new();
        public int TotalVotes { get; set; }
        public List<Vote> RecentVotes { get; set; } = new();
        public bool IsOwner { get; set; }
    }

    public class OptionResult
    {
        public int OptionId { get; set; }
        public string OptionText { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public int VoteCount { get; set; }
        public double Percentage { get; set; }
    }

    // ─── Dashboard ─────────────────────────────────────────────────────────────

    public class DashboardViewModel
    {
        public List<Poll> MyPolls { get; set; } = new();
        public int PollsCreated { get; set; }
        public int PollsRemaining { get; set; }
        public int TotalVotesReceived { get; set; }
        public List<Vote> RecentVotes { get; set; } = new();
        public const int MaxPolls = 5;
    }
}
