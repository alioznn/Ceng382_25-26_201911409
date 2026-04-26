namespace MyRazorAuthApp.Models
{
    public class ContactInfo
    {
        public int Id { get; set; }

        public int ShipperId { get; set; }

        public string Email { get; set; } = "";
        public string Website { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Address { get; set; } = "";
        public string City { get; set; } = "";
        public string Country { get; set; } = "";
        public string PostalCode { get; set; } = "";
        public bool IsActive { get; set; } = true;
        public Shipper Shipper { get; set; }
    }
}