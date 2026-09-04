using CampusBookExchange.Data;
using CampusBookExchange.Models;
using CampusBookExchange.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusBookExchange.Controllers
{
    [Authorize]
    public class MessagesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MessagesController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // =========================
        // INBOX
        // =========================
        public async Task<IActionResult> Inbox()
        {
            var userId = _userManager.GetUserId(User);

            var messages = await _context.Messages
                .Include(m => m.Sender)
                .Include(m => m.Book)
                .Where(m => m.ReceiverId == userId)
                .OrderByDescending(m => m.SentAt)
                .ToListAsync();

            return View(messages);
        }

        // =========================
        // SENT
        // =========================
        public async Task<IActionResult> Sent()
        {
            var userId = _userManager.GetUserId(User);

            var messages = await _context.Messages
                .Include(m => m.Receiver)
                .Include(m => m.Book)
                .Where(m => m.SenderId == userId)
                .OrderByDescending(m => m.SentAt)
                .ToListAsync();

            return View(messages);
        }

        // =========================
        // SEND MESSAGE - GET
        // =========================
        [HttpGet]
        public async Task<IActionResult> Send(
            string receiverId,
            int? bookId)
        {
            var currentUserId = _userManager.GetUserId(User);

            if (string.IsNullOrWhiteSpace(receiverId))
            {
                return BadRequest("Receiver is required.");
            }

            if (receiverId == currentUserId)
            {
                TempData["Error"] = "You cannot send a message to yourself.";
                return RedirectToAction("Index", "Books");
            }

            var receiver = await _userManager.FindByIdAsync(receiverId);

            if (receiver == null)
            {
                return NotFound("Receiver not found.");
            }

            Book? book = null;

            if (bookId.HasValue)
            {
                book = await _context.Books
                    .FirstOrDefaultAsync(b => b.Id == bookId.Value);

                if (book == null)
                {
                    return NotFound("Book not found.");
                }

                // The receiver should be the seller of the book.
                if (book.SellerId != receiverId)
                {
                    return Forbid();
                }
            }

            var model = new SendMessageViewModel
            {
                ReceiverId = receiverId,
                BookId = bookId,
                ReceiverName = receiver.FullName ?? receiver.Email,
                BookTitle = book?.Title
            };

            return View(model);
        }

        // =========================
        // SEND MESSAGE - POST
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(SendMessageViewModel model)
        {
            var senderId = _userManager.GetUserId(User);

            if (senderId == model.ReceiverId)
            {
                ModelState.AddModelError(
                    "",
                    "You cannot send a message to yourself.");
            }

            var receiver = await _userManager.FindByIdAsync(model.ReceiverId);

            if (receiver == null)
            {
                ModelState.AddModelError(
                    "",
                    "Receiver not found.");
            }

            Book? book = null;

            if (model.BookId.HasValue)
            {
                book = await _context.Books
                    .FirstOrDefaultAsync(b => b.Id == model.BookId.Value);

                if (book == null)
                {
                    ModelState.AddModelError(
                        "",
                        "Book not found.");
                }
                else if (book.SellerId != model.ReceiverId)
                {
                    ModelState.AddModelError(
                        "",
                        "The selected receiver is not the seller of this book.");
                }
            }

            if (!ModelState.IsValid)
            {
                model.ReceiverName =
                    receiver?.FullName ?? receiver?.Email;

                model.BookTitle = book?.Title;

                return View(model);
            }

            var message = new Message
            {
                SenderId = senderId!,
                ReceiverId = model.ReceiverId,
                BookId = model.BookId,
                Content = model.Content.Trim(),
                SentAt = DateTime.Now,
                IsRead = false
            };

            _context.Messages.Add(message);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Message sent successfully.";

            return RedirectToAction(
                nameof(Conversation),
                new
                {
                    receiverId = model.ReceiverId,
                    bookId = model.BookId
                });
        }

        // =========================
        // CONVERSATION
        // =========================
        public async Task<IActionResult> Conversation(
            string receiverId,
            int? bookId)
        {
            var currentUserId = _userManager.GetUserId(User);

            if (string.IsNullOrWhiteSpace(receiverId))
            {
                return BadRequest();
            }

            if (receiverId == currentUserId)
            {
                return BadRequest();
            }

            var receiver = await _userManager.FindByIdAsync(receiverId);

            if (receiver == null)
            {
                return NotFound("User not found.");
            }

            var query = _context.Messages
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .Include(m => m.Book)
                .Where(m =>
                    (
                        m.SenderId == currentUserId &&
                        m.ReceiverId == receiverId
                    )
                    ||
                    (
                        m.SenderId == receiverId &&
                        m.ReceiverId == currentUserId
                    ));

            if (bookId.HasValue)
            {
                query = query.Where(m => m.BookId == bookId);
            }

            var messages = await query
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            // Mark received messages as read.
            var unreadMessages = messages
                .Where(m =>
                    m.ReceiverId == currentUserId &&
                    !m.IsRead)
                .ToList();

            foreach (var message in unreadMessages)
            {
                message.IsRead = true;
            }

            if (unreadMessages.Count > 0)
            {
                await _context.SaveChangesAsync();
            }

            ViewBag.OtherUserName =
                receiver.FullName ?? receiver.Email;

            ViewBag.OtherUserId = receiverId;
            ViewBag.BookId = bookId;

            var book = messages
                .Select(m => m.Book)
                .FirstOrDefault(b => b != null);

            ViewBag.BookTitle = book?.Title;

            return View(messages);
        }

        // =========================
        // REPLY
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reply(
            SendMessageViewModel model)
        {
            var senderId = _userManager.GetUserId(User);

            if (senderId == model.ReceiverId)
            {
                return BadRequest("Invalid receiver.");
            }

            var receiver = await _userManager.FindByIdAsync(
                model.ReceiverId);

            if (receiver == null)
            {
                return NotFound("Receiver not found.");
            }

            if (string.IsNullOrWhiteSpace(model.Content))
            {
                TempData["Error"] = "Message cannot be empty.";

                return RedirectToAction(
                    nameof(Conversation),
                    new
                    {
                        receiverId = model.ReceiverId,
                        bookId = model.BookId
                    });
            }

            if (model.Content.Length > 1000)
            {
                TempData["Error"] =
                    "Message cannot exceed 1000 characters.";

                return RedirectToAction(
                    nameof(Conversation),
                    new
                    {
                        receiverId = model.ReceiverId,
                        bookId = model.BookId
                    });
            }

            // If this is a book conversation, verify the book exists.
            if (model.BookId.HasValue)
            {
                var bookExists = await _context.Books
                    .AnyAsync(b => b.Id == model.BookId.Value);

                if (!bookExists)
                {
                    return NotFound("Book not found.");
                }
            }

            var message = new Message
            {
                SenderId = senderId!,
                ReceiverId = model.ReceiverId,
                BookId = model.BookId,
                Content = model.Content.Trim(),
                SentAt = DateTime.Now,
                IsRead = false
            };

            _context.Messages.Add(message);

            await _context.SaveChangesAsync();

            return RedirectToAction(
                nameof(Conversation),
                new
                {
                    receiverId = model.ReceiverId,
                    bookId = model.BookId
                });
        }
    }
}