using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace backend.Models
{
    public class Amenity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string NeighborhoodId { get; set; } = string.Empty;

        [JsonIgnore]
        [ForeignKey("NeighborhoodId")]
        public Neighborhood? Neighborhood { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Type { get; set; } = string.Empty; // e.g. Library, CommunityCenter, School, Park

        public double Latitude { get; set; }
        public double Longitude { get; set; }
    }
}
