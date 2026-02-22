using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecurePoll.Data;
using SecurePoll.Models;
using SecurePoll.Models.ViewModels;
using SecurePoll.Services;

namespace SecurePoll.Controllers
{
    public class PollsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly CaptchaService _captcha;
        private readonly IConfiguration _config;
        private const int MaxPollsPerUser = 5;

        public PollsController(ApplicationDbContext db,
            UserManager<ApplicationUser> userManager,
            CaptchaService captcha,
            IConfiguration config)
        {
            _db = db;
            _userManager = userManager;
            _captcha = captcha;
            _config = config;
        }

        // ─── Public Poll List ─────────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Index(string? search)
        {
            var query = _db.Polls
                .Include(p => p.CreatedBy)
                .Include(p => p.Options).ThenInclude(o => o.Votes)
                .Include(p => p.Votes)
                .Where(p => p.IsActive)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(p => p.Title.Contains(search) ||
                    (p.Description != null && p.Description.Contains(search)));

            var polls = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();
            ViewBag.Search = search;
            return View(polls);
        }

        // ─── Dashboard ────────────────────────────────────────────────────────
        [Authorize, HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var userId = _userManager.GetUserId(User)!;

            var myPolls = await _db.Polls
                .Include(p => p.Options).ThenInclude(o => o.Votes)
                .Include(p => p.Votes)
                .Where(p => p.CreatedByUserId == userId)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            var recentVotes = await _db.Votes
                .Include(v => v.Poll)
                .Include(v => v.PollOption)
                .Include(v => v.User)
                .Where(v => v.Poll!.CreatedByUserId == userId)
                .OrderByDescending(v => v.VotedAt)
                .Take(15)
                .ToListAsync();

            var vm = new DashboardViewModel
            {
                MyPolls = myPolls,
                PollsCreated = myPolls.Count,
                PollsRemaining = Math.Max(0, MaxPollsPerUser - myPolls.Count),
                TotalVotesReceived = myPolls.Sum(p => p.Votes?.Count ?? 0),
                RecentVotes = recentVotes
            };

            return View(vm);
        }

        // ─── Create Poll ──────────────────────────────────────────────────────
        [Authorize, HttpGet]
        public async Task<IActionResult> Create()
        {
            var userId = _userManager.GetUserId(User)!;
            var count = await _db.Polls.CountAsync(p => p.CreatedByUserId == userId);

            if (count >= MaxPollsPerUser)
            {
                TempData["Error"] = $"You have reached the maximum of {MaxPollsPerUser} polls. Delete one to create a new poll.";
                return RedirectToAction(nameof(Dashboard));
            }

            return View(new CreatePollViewModel());
        }

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreatePollViewModel model)
        {
            var userId = _userManager.GetUserId(User)!;

            var count = await _db.Polls.CountAsync(p => p.CreatedByUserId == userId);
            if (count >= MaxPollsPerUser)
            {
                ModelState.AddModelError(string.Empty, $"Maximum of {MaxPollsPerUser} polls reached.");
                return View(model);
            }

            // Validate options: need at least 2 non-blank
            var validOptions = model.Options
                .Where(o => !string.IsNullOrWhiteSpace(o.OptionText))
                .ToList();

            if (validOptions.Count < 2)
            {
                ModelState.AddModelError(string.Empty, "Please provide at least 2 options.");
                return View(model);
            }

            // Validate imgur URLs
            foreach (var opt in validOptions.Where(o => !string.IsNullOrWhiteSpace(o.ImageUrl)))
            {
                if (!IsImgurUrl(opt.ImageUrl!))
                {
                    ModelState.AddModelError(string.Empty,
                        $"Option image for \"{opt.OptionText}\" must be an imgur link (e.g. https://imgur.com/abc or https://i.imgur.com/abc.jpg).");
                    return View(model);
                }
            }

            if (!string.IsNullOrWhiteSpace(model.ImageUrl) && !IsImgurUrl(model.ImageUrl))
            {
                ModelState.AddModelError(nameof(model.ImageUrl), "Cover image must be an imgur link.");
                return View(model);
            }

            if (!ModelState.IsValid) return View(model);

            var poll = new Poll
            {
                Title = model.Title.Trim(),
                Description = model.Description?.Trim(),
                ImageUrl = model.ImageUrl?.Trim(),
                RequireCaptcha = model.RequireCaptcha,
                AllowMultipleVotes = model.AllowMultipleVotes,
                ExpiresAt = model.ExpiresAt,
                CreatedByUserId = userId,
                Options = validOptions.Select(o => new PollOption
                {
                    OptionText = o.OptionText.Trim(),
                    ImageUrl = string.IsNullOrWhiteSpace(o.ImageUrl) ? null : o.ImageUrl.Trim()
                }).ToList()
            };

            _db.Polls.Add(poll);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Poll created successfully!";
            return RedirectToAction(nameof(Dashboard));
        }

        // ─── Vote (GET) — requires login ──────────────────────────────────────
        [Authorize, HttpGet]
        public async Task<IActionResult> Vote(int id)
        {
            var poll = await _db.Polls
                .Include(p => p.Options).ThenInclude(o => o.Votes)
                .Include(p => p.Votes)
                .Include(p => p.CreatedBy)
                .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

            if (poll == null) return NotFound();

            var userId = _userManager.GetUserId(User)!;
            bool alreadyVoted = false;

            if (!poll.AllowMultipleVotes)
                alreadyVoted = await _db.Votes.AnyAsync(v => v.PollId == id && v.UserId == userId);

            var user = await _userManager.GetUserAsync(User);

            var vm = new CastVoteViewModel
            {
                PollId = poll.Id,
                PollTitle = poll.Title,
                PollDescription = poll.Description,
                PollImageUrl = poll.ImageUrl,
                RequireCaptcha = poll.RequireCaptcha,
                AllowMultipleVotes = poll.AllowMultipleVotes,
                IsOpen = poll.IsOpen,
                CreatedByName = poll.CreatedBy?.FullName,
                CreatedAt = poll.CreatedAt,
                ExpiresAt = poll.ExpiresAt,
                Options = poll.Options.ToList(),
                VoterDisplayName = user?.FullName ?? user?.Email ?? "Unknown",
                AlreadyVoted = alreadyVoted
            };

            ViewBag.RecaptchaSiteKey = _config["ReCaptcha:SiteKey"];
            return View(vm);
        }

        // ─── Vote (POST) — requires login ─────────────────────────────────────
        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Vote(int id, CastVoteViewModel model)
        {
            var poll = await _db.Polls
                .Include(p => p.Options).ThenInclude(o => o.Votes)
                .Include(p => p.Votes)
                .Include(p => p.CreatedBy)
                .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

            if (poll == null) return NotFound();

            var userId = _userManager.GetUserId(User)!;
            var user = await _userManager.GetUserAsync(User);

            // Re-populate display fields for re-render
            model.PollId = id;
            model.PollTitle = poll.Title;
            model.PollDescription = poll.Description;
            model.PollImageUrl = poll.ImageUrl;
            model.RequireCaptcha = poll.RequireCaptcha;
            model.AllowMultipleVotes = poll.AllowMultipleVotes;
            model.IsOpen = poll.IsOpen;
            model.CreatedByName = poll.CreatedBy?.FullName;
            model.CreatedAt = poll.CreatedAt;
            model.ExpiresAt = poll.ExpiresAt;
            model.Options = poll.Options.ToList();
            model.VoterDisplayName = user?.FullName ?? user?.Email ?? "Unknown";

            ViewBag.RecaptchaSiteKey = _config["ReCaptcha:SiteKey"];

            if (!poll.IsOpen)
            {
                ModelState.AddModelError(string.Empty, "This poll is no longer accepting votes.");
                return View(model);
            }

            // Verify CAPTCHA
            if (poll.RequireCaptcha)
            {
                var token = Request.Form["g-recaptcha-response"].ToString();
                var valid = await _captcha.VerifyAsync(token, GetIpAddress());
                if (!valid)
                {
                    ModelState.AddModelError(string.Empty, "CAPTCHA verification failed. Please try again.");
                    return View(model);
                }
            }

            var option = poll.Options.FirstOrDefault(o => o.Id == model.SelectedOptionId);
            if (option == null)
            {
                ModelState.AddModelError("SelectedOptionId", "Invalid option selected.");
                return View(model);
            }

            // Prevent duplicate votes
            if (!poll.AllowMultipleVotes)
            {
                bool alreadyVoted = await _db.Votes.AnyAsync(v => v.PollId == id && v.UserId == userId);
                if (alreadyVoted)
                {
                    TempData["Info"] = "You have already voted in this poll.";
                    return RedirectToAction(nameof(Results), new { id });
                }
            }

            var vote = new Vote
            {
                PollId = id,
                PollOptionId = model.SelectedOptionId,
                UserId = userId
            };

            _db.Votes.Add(vote);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Your vote has been recorded!";
            return RedirectToAction(nameof(Results), new { id });
        }

        // ─── Results ──────────────────────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Results(int id)
        {
            var poll = await _db.Polls
                .Include(p => p.Options).ThenInclude(o => o.Votes)
                .Include(p => p.Votes)
                .Include(p => p.CreatedBy)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (poll == null) return NotFound();

            var totalVotes = poll.Votes.Count;
            var userId = _userManager.GetUserId(User);

            var results = poll.Options.Select(o => new OptionResult
            {
                OptionId = o.Id,
                OptionText = o.OptionText,
                ImageUrl = o.DirectImageUrl,
                VoteCount = o.Votes.Count,
                Percentage = totalVotes > 0 ? Math.Round((double)o.Votes.Count / totalVotes * 100, 1) : 0
            }).OrderByDescending(o => o.VoteCount).ToList();

            var recentVotes = await _db.Votes
                .Include(v => v.User)
                .Include(v => v.PollOption)
                .Where(v => v.PollId == id)
                .OrderByDescending(v => v.VotedAt)
                .Take(20)
                .ToListAsync();

            var vm = new PollResultsViewModel
            {
                Poll = poll,
                OptionResults = results,
                TotalVotes = totalVotes,
                RecentVotes = recentVotes,
                IsOwner = poll.CreatedByUserId == userId
            };

            return View(vm);
        }

        // ─── Delete ───────────────────────────────────────────────────────────
        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User)!;
            var poll = await _db.Polls.FirstOrDefaultAsync(p => p.Id == id && p.CreatedByUserId == userId);
            if (poll == null) return NotFound();

            _db.Polls.Remove(poll);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Poll deleted successfully.";
            return RedirectToAction(nameof(Dashboard));
        }

        // ─── Toggle Active ─────────────────────────────────────────────────────
        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var userId = _userManager.GetUserId(User)!;
            var poll = await _db.Polls.FirstOrDefaultAsync(p => p.Id == id && p.CreatedByUserId == userId);
            if (poll == null) return NotFound();

            poll.IsActive = !poll.IsActive;
            await _db.SaveChangesAsync();

            TempData["Success"] = poll.IsActive ? "Poll is now open for voting." : "Poll has been closed.";
            return RedirectToAction(nameof(Dashboard));
        }

        // ─── Share Link ────────────────────────────────────────────────────────
        [HttpGet]
        public IActionResult ShareLink(int id)
        {
            var url = Url.Action(nameof(Vote), "Polls", new { id }, Request.Scheme);
            return Json(new { url });
        }

        // ─── Helpers ──────────────────────────────────────────────────────────
        private string GetIpAddress() =>
            HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        private static bool IsImgurUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return true; // blank = fine (optional)
            return url.Contains("imgur.com", StringComparison.OrdinalIgnoreCase) ||
                   url.Contains("i.imgur.com", StringComparison.OrdinalIgnoreCase);
        }
    }
}
