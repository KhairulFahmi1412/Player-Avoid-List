using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PlayerAvoidList.Data;
using PlayerAvoidList.Models;
using PlayerAvoidList.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PlayerAvoidList.Controllers
{
    [Authorize]
    public class PlayersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly SteamService _steamService;
        private readonly SteamNameSyncService _steamNameSyncService;

        public PlayersController(
            ApplicationDbContext context,
            SteamService steamService,
            SteamNameSyncService steamNameSyncService)
        {
            _context = context;
            _steamService = steamService;
            _steamNameSyncService = steamNameSyncService;
        }

        // GET: Players
        public async Task<IActionResult> Index()
        {
            var applicationDbContext = _context.Players
                .Include(p => p.Game)
                .Include(p => p.CreatedByUser);
            return View(await applicationDbContext.ToListAsync());
        }

        // GET: Players/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var player = await _context.Players
                .Include(p => p.Game)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (player == null)
            {
                return NotFound();
            }

            return View(player);
        }

        // GET: Players/Create
        public IActionResult Create()
        {
            ViewData["GameId"] = new SelectList(_context.Games, "Id", "Name");
            return View();
        }

        // POST: Players/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,PlayerName,SteamProfileUrl,Notes,GameId")] Player player)
        {
            // Validate Steam profile URL if provided.
            if (!string.IsNullOrWhiteSpace(player.SteamProfileUrl))
            {
                var steamId64 = await _steamService.ResolveSteamId64Async(
                    player.SteamProfileUrl);

                if (string.IsNullOrWhiteSpace(steamId64))
                {
                    ModelState.AddModelError(
                        nameof(player.SteamProfileUrl),
                        "Unable to resolve this Steam profile. Please check the URL.");
                }
                else
                {
                    player.SteamId64 = steamId64;
                }
            }

            if (ModelState.IsValid)
            {
                var subject = User.FindFirst("sub")?.Value
                    ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrEmpty(subject))
                {
                    return Forbid();
                }

                var palUser = await _context.PalUsers
                    .SingleOrDefaultAsync(u => u.SsoSubject == subject);

                if (palUser == null)
                {
                    return Forbid();
                }

                player.CreatedByUserId = palUser.Id;

                _context.Players.Add(player);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            ViewData["GameId"] = new SelectList(
                _context.Games, "Id", "Name", player.GameId);

            return View(player);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var player = await _context.Players.FindAsync(id);
            if (player == null)
            {
                return NotFound();
            }
            ViewData["GameId"] = new SelectList(_context.Games, "Id", "Name", player.GameId);
            return View(player);
        }

        // POST: Players/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,PlayerName,SteamProfileUrl,Notes,GameId")] Player player)
        {
            if (id != player.Id)
            {
                return NotFound();
            }

            var existingPlayer = await _context.Players.FindAsync(id);

            if (existingPlayer == null)
            {
                return NotFound();
            }

            // Keep the existing SteamID64 unless the URL changes.
            string? resolvedSteamId64 = existingPlayer.SteamId64;

            if (!string.IsNullOrWhiteSpace(player.SteamProfileUrl))
            {
                bool steamUrlChanged = !string.Equals(
                    player.SteamProfileUrl.Trim(),
                    existingPlayer.SteamProfileUrl?.Trim(),
                    StringComparison.OrdinalIgnoreCase);

                if (steamUrlChanged)
                {
                    resolvedSteamId64 = await _steamService.ResolveSteamId64Async(
                        player.SteamProfileUrl);

                    if (string.IsNullOrWhiteSpace(resolvedSteamId64))
                    {
                        ModelState.AddModelError(
                            nameof(player.SteamProfileUrl),
                            "Unable to resolve this Steam profile. Please check the URL.");
                    }
                }
            }
            else
            {
                resolvedSteamId64 = null;
            }

            if (ModelState.IsValid)
            {
                // Remember the old SteamID64 before updating.
                bool steamAccountChanged = !string.Equals(
                    existingPlayer.SteamId64,
                    resolvedSteamId64,
                    StringComparison.Ordinal);

                existingPlayer.PlayerName = player.PlayerName;
                existingPlayer.SteamProfileUrl = player.SteamProfileUrl;
                existingPlayer.SteamId64 = resolvedSteamId64;
                existingPlayer.Notes = player.Notes;
                existingPlayer.GameId = player.GameId;

                // Clear old Steam name data if the account changed.
                if (steamAccountChanged)
                {
                    existingPlayer.LatestSteamName = null;
                    existingPlayer.SteamNameLastUpdated = null;
                }

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            ViewData["GameId"] = new SelectList(
                _context.Games, "Id", "Name", player.GameId);

            return View(player);
        }


        // GET: Players/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var player = await _context.Players
                .Include(p => p.Game)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (player == null)
            {
                return NotFound();
            }

            return View(player);
        }

        // POST: Players/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var player = await _context.Players.FindAsync(id);
            if (player != null)
            {
                _context.Players.Remove(player);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool PlayerExists(int id)
        {
            return _context.Players.Any(e => e.Id == id);
        }

        //[Authorize(Roles = "Admin")]
        public async Task<IActionResult> TestSteam(int id)
        {
            var player = await _context.Players.FindAsync(id);

            if (player == null)
                return NotFound("Player not found.");

            if (string.IsNullOrWhiteSpace(player.SteamProfileUrl))
                return BadRequest("This player has no Steam profile URL.");

            // Resolve SteamID64 if it hasn't been saved yet
            if (string.IsNullOrWhiteSpace(player.SteamId64))
            {
                var steamId64 = await _steamService.ResolveSteamId64Async(
                    player.SteamProfileUrl);

                if (string.IsNullOrWhiteSpace(steamId64))
                    return BadRequest("Could not resolve SteamID64 from the profile URL.");

                player.SteamId64 = steamId64;
            }

            // Retrieve latest Steam name
            var latestName = await _steamService.GetLatestSteamNameAsync(
                player.SteamId64);

            if (string.IsNullOrWhiteSpace(latestName))
                return BadRequest("Could not retrieve the latest Steam name.");

            player.LatestSteamName = latestName;
            player.SteamNameLastUpdated = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Content(
                $"Player: {player.PlayerName}\n" +
                $"SteamID64: {player.SteamId64}\n" +
                $"Latest Steam Name: {player.LatestSteamName}\n" +
                $"Updated: {player.SteamNameLastUpdated:yyyy-MM-dd HH:mm:ss} UTC");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResyncSteamNames(
            CancellationToken cancellationToken)
        {
            var updatedCount = await _steamNameSyncService
                .SyncSteamNamesAsync(cancellationToken);

            TempData["SuccessMessage"] =
                $"Steam sync completed. Successfully synced {updatedCount} player(s).";

            return RedirectToAction(nameof(Index));
        }

        public IActionResult TestAuth()
        {
            return Content(
                $"Authenticated: {User.Identity?.IsAuthenticated}\n" +
                $"Username: {User.Identity?.Name}\n" +
                $"Claims: {string.Join(", ", User.Claims.Select(c => $"{c.Type}={c.Value}"))}"
            );
        }
    }
}
