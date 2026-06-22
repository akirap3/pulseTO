using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace backend.Models
{
    public class CrimeStatistic
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string NeighborhoodId { get; set; } = string.Empty;

        [JsonIgnore]
        [ForeignKey("NeighborhoodId")]
        public Neighborhood? Neighborhood { get; set; }

        [Required]
        public string CrimeType { get; set; } = string.Empty; // e.g. Assault, Auto Theft, Robbery

        public int Year { get; set; }
        public int Count { get; set; }
        public double RatePer100k { get; set; }
    }
}
