using System.ComponentModel.DataAnnotations;

namespace Randevum.Models
{
    public class Appointment
    {
        public int Id { get; set; }
        
        [Required]
        [Display(Name = "Ad Soyad")]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Telefon")]
        public string Phone { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Randevu Tarihi")]
        [DataType(DataType.Date)]
        public DateTime AppointmentDate { get; set; }

        [Required]
        [Display(Name = "Randevu Saati")]
        [DataType(DataType.Time)]
        public TimeSpan AppointmentTime { get; set; }

        [Required]
        [Display(Name = "Hizmet Türü")]
        public string ServiceType { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Personel")]
        public string Personnel { get; set; } = string.Empty;

        [Display(Name = "Notlar")]
        public string? Notes { get; set; }

        [Display(Name = "Oluşturulma Tarihi")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Display(Name = "Durum")]
        public string Status { get; set; } = "Beklemede"; // Beklemede, Onaylandı, İptal Edildi
    }
}










