using System.ComponentModel.DataAnnotations;

namespace Randevum.Models
{
    public class Service
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı gereklidir")]
        [Display(Name = "Hizmet Adı")]
        [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Fiyat gereklidir")]
        [Display(Name = "Fiyat")]
        [Range(0, 999999.99, ErrorMessage = "Fiyat 0 ile 999999.99 arasında olmalıdır")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Süre gereklidir")]
        [Display(Name = "Süre (Dakika)")]
        [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır")]
        public int DurationMinutes { get; set; } = 30;

        [Display(Name = "Açıklama")]
        [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir")]
        public string? Description { get; set; }

        [Display(Name = "Aktif")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Oluşturulma Tarihi")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}








