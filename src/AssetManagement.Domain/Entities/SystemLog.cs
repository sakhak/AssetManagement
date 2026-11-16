using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssetManagement.Domain.Entities
{
    [Table("SYSTEM_LOG")]
    public class SystemLog
    {
        [Key]
        [Column("ID")]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Column("MODULE")]
        [MaxLength(100)]
        public string? Module { get; set; }

        [Column("ACTION")]
        [MaxLength(100)]
        public string? Action { get; set; }

        [Column("URL")]
        [MaxLength(500)]
        public string? Url { get; set; }

        [Column("METHOD")]
        [MaxLength(10)]
        public string? Method { get; set; }

        [Column("IP_ADDRESS")]
        [MaxLength(50)]
        public string? IpAddress { get; set; }

        [Column("USER_AGENT")]
        [MaxLength(500)]
        public string? UserAgent { get; set; }

        /// <summary>HTTP response status code</summary>
        [Column("RESPONSE_STATUS")]
        public int ResponseStatus { get; set; }

        /// <summary>Request duration in milliseconds</summary>
        [Column("DURATION")]
        public long Duration { get; set; }

        [Column("QUERY_PARAMS")]
        [MaxLength(1000)]
        public string? QueryParams { get; set; }

        [Column("REQUEST_BODY")]
        [MaxLength(4000)]
        public string? RequestBody { get; set; }

        /// <summary>HTTP reason phrase, e.g. "OK", "Internal Server Error"</summary>
        [Column("RESPONSE_MESSAGE")]
        [MaxLength(100)]
        public string? ResponseMessage { get; set; }

        [Column("DESCRIPTION")]
        [MaxLength(500)]
        public string? Description { get; set; }

        [Column("CREATED_BY")]
        [MaxLength(200)]
        public string? CreatedBy { get; set; }

        [Column("CREATED_ON")]
        public DateTime CreatedOn { get; set; } = DateTime.Now;
    }
}
