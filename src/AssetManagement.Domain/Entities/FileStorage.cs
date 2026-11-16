using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace AssetManagement.Domain.Entities
{
    [Table("FILES")]
    public class FileStorage
    {
        [Key]
        public int Id { get; set; }
        public string? FileName { get; set; }
        public string? FileType { get; set; }
        public byte[]? FileData { get; set; }
        public DateTime? UploadDate { get; set; }
        [JsonIgnore]
        public Asset Asset { get; set; }
    }
}
