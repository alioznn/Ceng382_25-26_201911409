
using System.Security.Cryptography.Pkcs;

namespace MyRazorAuthApp.Models
{
    public class Shipper
    {
        public int Id { get; set; }

        public string CompanyName { get; set; } = "";

        public List<ContactInfo> ContactInfos { get; set; } = new List<ContactInfo>();
    }
}