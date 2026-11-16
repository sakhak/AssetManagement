using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities
{
    [Table("SUPPLIERS")]
    public sealed class Supplier : BaseEntity
    {
        
        [Display(Name = "Full Name")]
        [Column("FULLNAME", TypeName = "NVARCHAR2(250)")]
        public string FullName { get; set; }
        
        [Display(Name = "Contact Person")]
        [Column("CONTACTPERSON", TypeName = "NVARCHAR2(250)")]
        public string? ContactPerson { get; set; }

        [Column("ADDRESSLINE1", TypeName = "NVARCHAR2(500)")]
        public string AddressLine1 { get; set; }

        [Column("ADDRESSLINE2", TypeName = "NVARCHAR2(500)")] 
        public string? AddressLine2 { get; set; }
        
        [Column("PHONENUMBER", TypeName = "NVARCHAR2(30)")]
        [Display(Name = "Phone Number")]
        public string? PhoneNumber { get; set; }

        [Column("EMAIL", TypeName = "NVARCHAR2(250)")]
        public string? Email { get; set; }
    }
}