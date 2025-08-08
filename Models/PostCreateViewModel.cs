using System.ComponentModel.DataAnnotations;

namespace LinkP.Models
{
    public class PostCreateViewModel
    {
        [Required(ErrorMessage = "Lütfen bir içerik girin.")]
        public string? Content { get; set; }

        // Bu alanlar formdaki gizli input'lar tarafından doldurulacak
        public string? PreviewUrl { get; set; }
        public string? PreviewTitle { get; set; }
        public string? PreviewDescription { get; set; }
        public string? PreviewImageUrl { get; set; }
    }
}