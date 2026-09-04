using CampusBookExchange.Data;
using CampusBookExchange.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace CampusBookExchange.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        public AdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        // ==========================================
        // ADMIN DASHBOARD
        // ==========================================
        public async Task<IActionResult> Index()
        {
            var totalUsers = await _userManager.Users.CountAsync();

            var totalBooks = await _context.Books.CountAsync();

            var availableBooks = await _context.Books
                .CountAsync(b =>
                    b.Status == AvailabilityStatus.Available);

            var soldBooks = await _context.Books
                .CountAsync(b =>
                    b.Status == AvailabilityStatus.Sold);

            var exchangedBooks = await _context.Books
                .CountAsync(b =>
                    b.Status == AvailabilityStatus.Exchanged);

            var totalMessages =
                await _context.Messages.CountAsync();

            var activeUsers = await _userManager.Users
                .CountAsync(u => u.IsActive);

            var inactiveUsers = await _userManager.Users
                .CountAsync(u => !u.IsActive);

            ViewBag.TotalUsers = totalUsers;
            ViewBag.ActiveUsers = activeUsers;
            ViewBag.InactiveUsers = inactiveUsers;

            ViewBag.TotalBooks = totalBooks;
            ViewBag.AvailableBooks = availableBooks;
            ViewBag.SoldBooks = soldBooks;
            ViewBag.ExchangedBooks = exchangedBooks;

            ViewBag.TotalMessages = totalMessages;

            return View();
        }


        // ==========================================
        // MANAGE BOOKS
        // ==========================================
        public async Task<IActionResult> Books()
        {
            var books = await _context.Books
                .Include(b => b.Seller)
                .OrderByDescending(b => b.DatePosted)
                .AsNoTracking()
                .ToListAsync();

            return View(books);
        }


        // ==========================================
        // DELETE BOOK
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteBook(int id)
        {
            // Find the book
            var book = await _context.Books
                .FirstOrDefaultAsync(b => b.Id == id);

            // Book not found
            if (book == null)
            {
                TempData["Error"] = "Book not found.";

                return RedirectToAction(nameof(Books));
            }

            // Save image path before deleting book
            var imagePath = book.ImagePath;

            // Remove book from database
            _context.Books.Remove(book);

            await _context.SaveChangesAsync();


            // ==========================================
            // DELETE ASSOCIATED IMAGE
            // ==========================================

            if (!string.IsNullOrWhiteSpace(imagePath))
            {
                var relativePath = imagePath
                    .TrimStart('/', '\\')
                    .Replace(
                        '/',
                        Path.DirectorySeparatorChar
                    );

                var fullPath = Path.GetFullPath(
                    Path.Combine(
                        _environment.WebRootPath,
                        relativePath
                    )
                );

                // Absolute wwwroot path
                var webRootPath = Path.GetFullPath(
                    _environment.WebRootPath
                    + Path.DirectorySeparatorChar
                );

                // Security check:
                // Only delete files inside wwwroot
                if (fullPath.StartsWith(
                        webRootPath,
                        StringComparison.OrdinalIgnoreCase)
                    &&
                    System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }
            }


            TempData["Success"] =
                "Book and associated image deleted successfully.";

            return RedirectToAction(nameof(Books));
        }


        // ==========================================
        // MANAGE USERS
        // ==========================================
        public async Task<IActionResult> Users()
        {
            var users = await _userManager.Users
                .OrderBy(u => u.Email)
                .AsNoTracking()
                .ToListAsync();

            var userRoles =
                new Dictionary<string, IList<string>>();

            foreach (var user in users)
            {
                userRoles[user.Id] =
                    await _userManager.GetRolesAsync(user);
            }

            ViewBag.UserRoles = userRoles;

            return View(users);
        }


        // ==========================================
        // ACTIVATE USER
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActivateUser(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return BadRequest();
            }

            var user =
                await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            user.IsActive = true;

            var result =
                await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                TempData["Error"] =
                    "Unable to activate the user.";

                return RedirectToAction(nameof(Users));
            }

            TempData["Success"] =
                $"{user.Email} has been activated.";

            return RedirectToAction(nameof(Users));
        }


        // ==========================================
        // DEACTIVATE USER
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateUser(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return BadRequest();
            }

            var currentAdminId =
                _userManager.GetUserId(User);

            // Admin cannot deactivate himself
            if (id == currentAdminId)
            {
                TempData["Error"] =
                    "You cannot deactivate your own admin account.";

                return RedirectToAction(nameof(Users));
            }

            var user =
                await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            var roles =
                await _userManager.GetRolesAsync(user);

            // Do not deactivate another Admin
            if (roles.Contains("Admin"))
            {
                TempData["Error"] =
                    "Admin accounts cannot be deactivated.";

                return RedirectToAction(nameof(Users));
            }

            user.IsActive = false;

            var result =
                await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                TempData["Error"] =
                    "Unable to deactivate the user.";

                return RedirectToAction(nameof(Users));
            }

            TempData["Success"] =
                $"{user.Email} has been deactivated.";

            return RedirectToAction(nameof(Users));
        }


        // ==========================================
        // MAKE ADMIN
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MakeAdmin(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return BadRequest();
            }

            var user =
                await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            // Inactive users cannot become Admin
            if (!user.IsActive)
            {
                TempData["Error"] =
                    "An inactive user cannot be made an admin.";

                return RedirectToAction(nameof(Users));
            }

            var isAdmin =
                await _userManager.IsInRoleAsync(
                    user,
                    "Admin");

            if (isAdmin)
            {
                TempData["Error"] =
                    "This user is already an admin.";

                return RedirectToAction(nameof(Users));
            }

            var result =
                await _userManager.AddToRoleAsync(
                    user,
                    "Admin");

            if (!result.Succeeded)
            {
                TempData["Error"] =
                    "Unable to assign the Admin role.";

                return RedirectToAction(nameof(Users));
            }

            TempData["Success"] =
                $"{user.Email} is now an Admin.";

            return RedirectToAction(nameof(Users));
        }


        // ==========================================
        // REMOVE ADMIN ROLE
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveAdmin(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return BadRequest();
            }

            var currentAdminId =
                _userManager.GetUserId(User);

            // Prevent removing your own Admin role
            if (id == currentAdminId)
            {
                TempData["Error"] =
                    "You cannot remove your own Admin role.";

                return RedirectToAction(nameof(Users));
            }

            var user =
                await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            var isAdmin =
                await _userManager.IsInRoleAsync(
                    user,
                    "Admin");

            if (!isAdmin)
            {
                TempData["Error"] =
                    "This user is not an Admin.";

                return RedirectToAction(nameof(Users));
            }

            // Get all Admin users
            var admins =
                await _userManager.GetUsersInRoleAsync(
                    "Admin");

            // Do not remove the last Admin
            if (admins.Count <= 1)
            {
                TempData["Error"] =
                    "The last Admin cannot be removed.";

                return RedirectToAction(nameof(Users));
            }

            var result =
                await _userManager.RemoveFromRoleAsync(
                    user,
                    "Admin");

            if (!result.Succeeded)
            {
                TempData["Error"] =
                    "Unable to remove the Admin role.";

                return RedirectToAction(nameof(Users));
            }

            TempData["Success"] =
                $"{user.Email} is no longer an Admin.";

            return RedirectToAction(nameof(Users));
        }
    }
}