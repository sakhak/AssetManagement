using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Domain.Entities
{
    [Table("SETTING")]
    [Index(nameof(Code), nameof(SettingTypeId), IsUnique = true)]
    public class Setting : BaseEntity //Store all master data based on type.
    {
        [Column("CODE")] 
        [MaxLength(100)]
        public string? Code { get; set; }

        [Column("SHORT_NAME")] 
        [MaxLength(200)] 
        public string? ShortName { get; set; }

        [Column("NAME_EN")] 
        [MaxLength(200)] 
        public string? NameEn { get; set; }

        [Column("NAME_KH")]
        [MaxLength(200)]
        public string? NameKh { get; set; }

        [Column("SETTING_TYPE_ID")]
        [ForeignKey("SettingType")]
        public Guid SettingTypeId { get; set; }

        public virtual SettingType SettingType { get; set; }
    }
}