using System.ComponentModel.DataAnnotations;

namespace MyRazorAuthApp.Models.Media
{
    public class ImageModel
    {
        public int Id { get; set; }

        [Required]
        public string FileName { get; set; } = "";

        [Required]
        public string ContentType { get; set; } = "";

        public long Size { get; set; }

        [Required]
        public byte[] Data { get; set; } = Array.Empty<byte>();
    }
}