using CampusBookExchange.Models;
using System.ComponentModel.DataAnnotations;

namespace CampusBookExchange.ViewModels
{
    public class BookCreateViewModel
    {
        [Required(ErrorMessage = "Book title is required.")]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Author name is required.")]
        [StringLength(100)]
        public string Author { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Description { get; set; }

        [StringLength(20)]
        public string? ISBN { get; set; }

        [Required(ErrorMessage = "Price is required.")]
        [Range(0, 100000)]
        public decimal Price { get; set; }

        [Required]
        public BookCondition Condition { get; set; }

        [Required(ErrorMessage = "Department is required.")]
        public string Department { get; set; } = string.Empty;

        [Required]
        [Range(1, 12)]
        public int Semester { get; set; }

        [Required(ErrorMessage = "Subject is required.")]
        public string Subject { get; set; } = string.Empty;

        public IFormFile? Image { get; set; }

        [Required]
        public ListingType ListingType { get; set; }
    }
}