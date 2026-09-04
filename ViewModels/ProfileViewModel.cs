using System.ComponentModel.DataAnnotations;

namespace CampusBookExchange.ViewModels
{
    public class ProfileViewModel
    {
        [Display(Name = "Email Address")]
        public string? Email { get; set; }

        [Display(Name = "Phone Number")]
        [Phone(ErrorMessage = "Please enter a valid phone number.")]
        public string? PhoneNumber { get; set; }
    }
}