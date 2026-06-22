using backend.Data;
using backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class NeighborhoodsController : ControllerBase
    {
        private readonly PulseDbContext _context;

        public NeighborhoodsController(PulseDbContext context)
        {
            _context = context;
        }

        // GET: api/neighborhoods
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Neighborhood>>> GetNeighborhoods()
        {
            return await _context.Neighborhoods
                .OrderBy(n => n.Name)
                .ToListAsync();
        }

        // GET: api/neighborhoods/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<Neighborhood>> GetNeighborhood(string id)
        {
            var neighborhood = await _context.Neighborhoods
                .Include(n => n.CrimeStatistics)
                .Include(n => n.Amenities)
                .FirstOrDefaultAsync(n => n.Id == id);

            if (neighborhood == null)
            {
                return NotFound();
            }

            return neighborhood;
        }

        // GET: api/neighborhoods/ranking?safetyWeight=0.25&transitWeight=0.25&educationWeight=0.25&lifeSkillsWeight=0.25
        [HttpGet("ranking")]
        public async Task<ActionResult<IEnumerable<object>>> GetRanking(
            [FromQuery] double safetyWeight = 0.25,
            [FromQuery] double transitWeight = 0.25,
            [FromQuery] double educationWeight = 0.25,
            [FromQuery] double lifeSkillsWeight = 0.25)
        {
            // Normalize weights so they sum to 1.0
            double totalWeight = safetyWeight + transitWeight + educationWeight + lifeSkillsWeight;
            if (totalWeight <= 0)
            {
                safetyWeight = transitWeight = educationWeight = lifeSkillsWeight = 0.25;
                totalWeight = 1.0;
            }

            double wSafety = safetyWeight / totalWeight;
            double wTransit = transitWeight / totalWeight;
            double wEducation = educationWeight / totalWeight;
            double wLifeSkills = lifeSkillsWeight / totalWeight;

            var neighborhoods = await _context.Neighborhoods.ToListAsync();

            var ranked = neighborhoods.Select(n => new
            {
                n.Id,
                n.Name,
                n.Number,
                n.GeometryJson,
                n.Population,
                n.AverageIncome,
                n.AverageRent,
                Scores = new
                {
                    n.SafetyScore,
                    n.TransitScore,
                    n.EducationScore,
                    n.LifeSkillsScore,
                    OriginalOverall = n.OverallScore
                },
                CustomOverallScore = Math.Round(
                    (n.SafetyScore * wSafety) + 
                    (n.TransitScore * wTransit) + 
                    (n.EducationScore * wEducation) + 
                    (n.LifeSkillsScore * wLifeSkills), 1)
            })
            .OrderByDescending(r => r.CustomOverallScore)
            .ToList();

            return Ok(ranked);
        }
    }
}
