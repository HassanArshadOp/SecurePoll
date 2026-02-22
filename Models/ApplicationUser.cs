using Microsoft.AspNetCore.Identity;

namespace SecurePoll.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public virtual ICollection<Poll> Polls { get; set; } = new List<Poll>();
    }
}
