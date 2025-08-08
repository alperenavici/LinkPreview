namespace LinkP.Models
{
    public class Post
    {
        public int Id { get; set; }
        public string? Content { get; set; }

        // Link önizleme bilgileri
        public string? PreviewUrl { get; set; }
        public string? PreviewTitle { get; set; }
        public string? PreviewDescription { get; set; }
        public string? PreviewImageUrl { get; set; }
    }
}