using AssetManagement.Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace AssetManagement.Domain.Entities
{
    public class BaseEntity
    {
        [Key] [Column("ID", TypeName = "RAW(16)")]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Column("DESCRIPTION", TypeName = "VARCHAR(500)")]
        public string? Description { get; set; }

        [Column("CREATEDBY", TypeName = "NVARCHAR2(250)")]
        public string? CreatedBy { get; set; }

        [Column("CREATEDON", TypeName = "TIMESTAMP")]
        public DateTime? CreatedOn { get; set; }

        [Column("MODIFIEDBY", TypeName = "NVARCHAR2(250)")]
        public string? ModifiedBy { get; set; }

        [Column("MODIFIEDON", TypeName = "TIMESTAMP")]
        public DateTime? ModifiedOn { get; set; }

        [Column("STATUS", TypeName = "NVARCHAR(30)")]
        public BaseStatus Status { get; set; } = BaseStatus.Active;
    }
}