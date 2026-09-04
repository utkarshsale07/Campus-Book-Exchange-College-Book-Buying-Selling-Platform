using CampusBookExchange.Data;
using CampusBookExchange.Models;
using CampusBookExchange.Services;
using CampusBookExchange.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusBookExchange.Controllers
{
    [Authorize]
    public class BooksController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IImageService _imageService;

        public BooksController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IImageService imageService)
        {
            _context = context;
            _userManager = userManager;
            _imageService = imageService;
        }


        // =========================================================
        // GET: /Books
        // Browse all available books
        // =========================================================

        [AllowAnonymous]
        public async Task<IActionResult> Index(
            string? search,
            string? department,
            int? semester,
            string? condition,
            string? listingType,
            decimal? minPrice,
            decimal? maxPrice,
            string? sortOrder)
        {
            var query = _context.Books
                .Include(b => b.Seller)
                .AsQueryable();


            // Search
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(b =>
                    b.Title.Contains(search) ||
                    b.Author.Contains(search) ||
                    b.Subject.Contains(search));
            }


            // Department filter
            if (!string.IsNullOrWhiteSpace(department))
            {
                query = query.Where(b =>
                    b.Department == department);
            }


            // Semester filter
            if (semester.HasValue)
            {
                query = query.Where(b =>
                    b.Semester == semester.Value);
            }


            // Condition filter
            if (!string.IsNullOrWhiteSpace(condition) &&
                Enum.TryParse<BookCondition>(
                    condition,
                    true,
                    out var selectedCondition))
            {
                query = query.Where(b =>
                    b.Condition == selectedCondition);
            }


            // Listing type filter
            if (!string.IsNullOrWhiteSpace(listingType) &&
                Enum.TryParse<ListingType>(
                    listingType,
                    true,
                    out var selectedListingType))
            {
                query = query.Where(b =>
                    b.ListingType == selectedListingType);
            }


            // Minimum price
            if (minPrice.HasValue)
            {
                query = query.Where(b =>
                    b.Price >= minPrice.Value);
            }


            // Maximum price
            if (maxPrice.HasValue)
            {
                query = query.Where(b =>
                    b.Price <= maxPrice.Value);
            }


            // Only show available books
            query = query.Where(b =>
                b.Status == AvailabilityStatus.Available);


            // Sorting
            query = sortOrder switch
            {
                "price_asc" =>
                    query.OrderBy(b => b.Price),

                "price_desc" =>
                    query.OrderByDescending(b => b.Price),

                "title" =>
                    query.OrderBy(b => b.Title),

                _ =>
                    query.OrderByDescending(b => b.DatePosted)
            };


            var books = await query.ToListAsync();


            // Preserve filter values
            ViewBag.Search = search;
            ViewBag.Department = department;
            ViewBag.Semester = semester;
            ViewBag.Condition = condition;
            ViewBag.ListingType = listingType;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.SortOrder = sortOrder;


            return View(books);
        }


        // =========================================================
        // GET: /Books/Create
        // Display Add Book form
        // =========================================================

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }


        // =========================================================
        // POST: /Books/Create
        // Save new book
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            BookCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }


            try
            {
                // Save uploaded image
                var imagePath =
                    await _imageService.SaveImageAsync(model.Image);


                // Get logged-in user's ID
                var userId =
                    _userManager.GetUserId(User);


                if (string.IsNullOrEmpty(userId))
                {
                    return Challenge();
                }


                // Create Book entity
                var book = new Book
                {
                    Title = model.Title,
                    Author = model.Author,
                    Description = model.Description,
                    ISBN = model.ISBN,
                    Price = model.Price,
                    Condition = model.Condition,
                    Department = model.Department,
                    Semester = model.Semester,
                    Subject = model.Subject,
                    ImagePath = imagePath,
                    ListingType = model.ListingType,

                    // New listings are available
                    Status = AvailabilityStatus.Available,

                    DatePosted = DateTime.Now,

                    // Current logged-in student
                    SellerId = userId
                };


                _context.Books.Add(book);

                await _context.SaveChangesAsync();


                TempData["Success"] =
                    "Book listed successfully!";


                return RedirectToAction(
                    nameof(MyListings));
            }
            catch
            {
                ModelState.AddModelError(
                    "",
                    "Unable to save the book. Please try again.");

                return View(model);
            }
        }


        // =========================================================
        // GET: /Books/MyListings
        // Display current user's books
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> MyListings()
        {
            var userId =
                _userManager.GetUserId(User);


            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }


            var books = await _context.Books
                .Where(b => b.SellerId == userId)
                .OrderByDescending(b => b.DatePosted)
                .AsNoTracking()
                .ToListAsync();


            return View(books);
        }

        // GET: /Books/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);

            var book = await _context.Books
                .FirstOrDefaultAsync(b =>
                    b.Id == id &&
                    b.SellerId == userId);

            if (book == null)
            {
                return NotFound();
            }

            var model = new BookCreateViewModel
            {
                Title = book.Title,
                Author = book.Author,
                Description = book.Description,
                ISBN = book.ISBN,
                Price = book.Price,
                Condition = book.Condition,
                Department = book.Department,
                Semester = book.Semester,
                Subject = book.Subject,
                ListingType = book.ListingType
            };

            ViewBag.BookId = book.Id;
            ViewBag.ExistingImagePath = book.ImagePath;

            return View(model);
        }


        // POST: /Books/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            BookCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = _userManager.GetUserId(User);

            var book = await _context.Books
                .FirstOrDefaultAsync(b =>
                    b.Id == id &&
                    b.SellerId == userId);

            if (book == null)
            {
                return NotFound();
            }

            try
            {
                // Store the old image path
                var oldImagePath = book.ImagePath;

                // Update book information
                book.Title = model.Title;
                book.Author = model.Author;
                book.Description = model.Description;
                book.ISBN = model.ISBN;
                book.Price = model.Price;
                book.Condition = model.Condition;
                book.Department = model.Department;
                book.Semester = model.Semester;
                book.Subject = model.Subject;
                book.ListingType = model.ListingType;

                string? newImagePath = null;

                // Replace image only when a new image is selected
                if (model.Image != null && model.Image.Length > 0)
                {
                    // Save new image
                    newImagePath =
                        await _imageService.SaveImageAsync(model.Image);

                    // Store new image path
                    book.ImagePath = newImagePath;
                }

                // Save database changes
                await _context.SaveChangesAsync();

                // Delete old image after successful database update
                if (!string.IsNullOrWhiteSpace(newImagePath) &&
                    !string.IsNullOrWhiteSpace(oldImagePath))
                {
                    var oldImageFullPath = Path.Combine(
                        Directory.GetCurrentDirectory(),
                        "wwwroot",
                        oldImagePath
                            .TrimStart('/')
                            .Replace(
                                '/',
                                Path.DirectorySeparatorChar
                            )
                    );

                    if (System.IO.File.Exists(oldImageFullPath))
                    {
                        System.IO.File.Delete(oldImageFullPath);
                    }
                }

                TempData["Success"] =
                    "Book listing updated successfully.";

                return RedirectToAction(nameof(MyListings));
            }
            catch (Exception)
            {
                ModelState.AddModelError(
                    "",
                    "Unable to update the book. Please try again.");

                return View(model);
            }
        }

        // =========================================================
        // GET: /Books/Delete/5
        // Display delete confirmation
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }


            var userId =
                _userManager.GetUserId(User);


            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }


            // Only owner can delete
            var book = await _context.Books
                .FirstOrDefaultAsync(b =>
                    b.Id == id &&
                    b.SellerId == userId);


            if (book == null)
            {
                return NotFound();
            }


            return View(book);
        }


        // =========================================================
        // POST: /Books/Delete/5
        // Delete book permanently
        // =========================================================

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = _userManager.GetUserId(User);

            var book = await _context.Books
                .FirstOrDefaultAsync(b =>
                    b.Id == id &&
                    b.SellerId == userId);

            if (book == null)
            {
                return NotFound();
            }

            var imagePath = book.ImagePath;

            // Delete database record first
            _context.Books.Remove(book);
            await _context.SaveChangesAsync();

            // Delete associated image file
            if (!string.IsNullOrWhiteSpace(imagePath))
            {
                var fullImagePath = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "wwwroot",
                    imagePath.TrimStart('/')
                        .Replace('/', Path.DirectorySeparatorChar)
                );

                if (System.IO.File.Exists(fullImagePath))
                {
                    System.IO.File.Delete(fullImagePath);
                }
            }

            TempData["Success"] = "Book deleted successfully!";

            return RedirectToAction(nameof(MyListings));
        }


        // =========================================================
        // POST: /Books/ChangeStatus
        // Change book status
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(
            int id,
            AvailabilityStatus status)
        {
            var userId =
                _userManager.GetUserId(User);


            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }


            var book = await _context.Books
                .FirstOrDefaultAsync(b =>
                    b.Id == id &&
                    b.SellerId == userId);


            if (book == null)
            {
                return NotFound();
            }


            book.Status = status;


            await _context.SaveChangesAsync();


            TempData["Success"] =
                "Book status updated successfully!";


            return RedirectToAction(
                nameof(MyListings));
        }


        // =========================================================
        // GET: /Books/Details/5
        // Display book details
        // =========================================================

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }


            var book = await _context.Books
                .Include(b => b.Seller)
                .AsNoTracking()
                .FirstOrDefaultAsync(b =>
                    b.Id == id);


            if (book == null)
            {
                return NotFound();
            }


            return View(book);
        }


        // =========================================================
        // POST: /Books/MarkSold/5
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkSold(int id)
        {
            var userId =
                _userManager.GetUserId(User);


            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }


            var book = await _context.Books
                .FirstOrDefaultAsync(b =>
                    b.Id == id &&
                    b.SellerId == userId);


            if (book == null)
            {
                return NotFound();
            }


            book.Status =
                AvailabilityStatus.Sold;


            await _context.SaveChangesAsync();


            TempData["Success"] =
                "Book marked as sold successfully!";


            return RedirectToAction(
                nameof(MyListings));
        }


        // =========================================================
        // POST: /Books/MarkExchanged/5
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkExchanged(
            int id)
        {
            var userId =
                _userManager.GetUserId(User);


            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }


            var book = await _context.Books
                .FirstOrDefaultAsync(b =>
                    b.Id == id &&
                    b.SellerId == userId);


            if (book == null)
            {
                return NotFound();
            }


            book.Status =
                AvailabilityStatus.Exchanged;


            await _context.SaveChangesAsync();


            TempData["Success"] =
                "Book marked as exchanged successfully!";


            return RedirectToAction(
                nameof(MyListings));
        }


        // =========================================================
        // POST: /Books/MarkAvailable/5
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAvailable(
            int id)
        {
            var userId =
                _userManager.GetUserId(User);


            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }


            var book = await _context.Books
                .FirstOrDefaultAsync(b =>
                    b.Id == id &&
                    b.SellerId == userId);


            if (book == null)
            {
                return NotFound();
            }


            book.Status =
                AvailabilityStatus.Available;


            await _context.SaveChangesAsync();


            TempData["Success"] =
                "Book is available again.";


            return RedirectToAction(
                nameof(MyListings));
        }
    }
}