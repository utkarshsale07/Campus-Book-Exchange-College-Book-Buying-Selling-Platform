using System.ComponentModel.DataAnnotations;

namespace CampusBookExchange.ViewModels
{
    public class SendMessageViewModel
    {
        [Required]
        public string ReceiverId { get; set; } = string.Empty;

        public int? BookId { get; set; }

        public string? ReceiverName { get; set; }

        public string? BookTitle { get; set; }

        [Required(ErrorMessage = "Please enter a message.")]
        [StringLength(1000, ErrorMessage = "Message cannot exceed 1000 characters.")]
        public string Content { get; set; } = string.Empty;
    }
}