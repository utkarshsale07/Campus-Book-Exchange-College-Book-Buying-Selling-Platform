using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusBookExchange.Models
{
    public class Book
    {
        public int Id { get; set; }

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

        [Required]
        [Range(0, 100000)]
        [Column(TypeName = "decimal(10,2)")]
        public decimal Price { get; set; }

        [Required]
        public BookCondition Condition { get; set; }

        [Required]
        [StringLength(100)]
        public string Department { get; set; } = string.Empty;

        [Required]
        [Range(1, 12)]
        public int Semester { get; set; }

        [Required]
        [StringLength(100)]
        public string Subject { get; set; } = string.Empty;

        public string? ImagePath { get; set; }

        [Required]
        public ListingType ListingType { get; set; }
        public AvailabilityStatus Status { get; set; }
            = AvailabilityStatus.Available;

        public DateTime DatePosted { get; set; } = DateTime.Now;

        [Required]
        public string SellerId { get; set; } = string.Empty;

        public ApplicationUser? Seller { get; set; }
    }

    public enum BookCondition
    {
        New,
        LikeNew,
        Good,
        Acceptable
    }

    public enum ListingType
    {
        Sell,
        Exchange
    }

    public enum AvailabilityStatus
    {
        Available,
        Sold,
        Exchanged
    }
}