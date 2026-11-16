using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Domain.Entities
{
    [Table("SETTING_TYPE")]
    [Index(nameof(Code), IsUnique = true)]
    public class SettingType : BaseEntity
    {
        [Column("CODE")]
        [MaxLength(100)]
        public string Code { get; set; }

        [Column("SHORT_NAME")]
        [MaxLength(200)]
        public string? ShortName { get; set; }

        [Column("NAME_EN")]
        [MaxLength(200)]
        public string NameEn { get; set; }

        [Column("NAME_KH")]
        [MaxLength(200)]
        public string NameKh { get; set; }

        public ICollection<Setting> Settings { get; set; } = new List<Setting>();
    }
}