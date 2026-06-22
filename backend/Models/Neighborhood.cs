using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace backend.Models
{
    public class Neighborhood
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public string Id { get; set; } = string.Empty; // unique slug e.g. "waterfront-communities-island"

        [Required]
        public string Name { get; set; } = string.Empty;

        public int Number { get; set; } // Toronto official planning area ID

        [Required]
        public string GeometryJson { get; set; } = string.Empty; // Store raw GeoJSON geometry for leaflet rendering

        public int Population { get; set; }
        public decimal AverageIncome { get; set; }
        public decimal AverageRent { get; set; }

        // Core Scores (0 to 100)
        public double SafetyScore { get; set; }
        public double TransitScore { get; set; }
        public double EducationScore { get; set; }
        public double LifeSkillsScore { get; set; }
        public double OverallScore { get; set; }

        public string? AiSummary { get; set; }

        // Navigation properties
        public ICollection<CrimeStatistic> CrimeStatistics { get; set; } = new List<CrimeStatistic>();
        public ICollection<Amenity> Amenities { get; set; } = new List<Amenity>();
    }
}
