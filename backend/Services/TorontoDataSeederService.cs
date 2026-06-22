using backend.Data;
using backend.Models;
using System.Text.Json;

namespace backend.Services
{
    public class TorontoDataSeederService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<TorontoDataSeederService> _logger;

        public TorontoDataSeederService(HttpClient httpClient, ILogger<TorontoDataSeederService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            // Add User-Agent header which is required by some open data portals
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "pulseTO-Analytics-Agent");
        }

        public async Task SeedDataAsync(PulseDbContext context)
        {
            var hasStaleChineseData = false;
            var firstNh = context.Neighborhoods.FirstOrDefault();
            if (firstNh != null && firstNh.AiSummary != null)
            {
                hasStaleChineseData = firstNh.AiSummary.Any(c => c >= 0x4E00 && c <= 0x9FFF);
            }

            if (hasStaleChineseData)
            {
                _logger.LogWarning("Stale Chinese summaries detected in database. Clearing database to re-seed in English...");
                context.CrimeStatistics.RemoveRange(context.CrimeStatistics);
                context.Amenities.RemoveRange(context.Amenities);
                context.Neighborhoods.RemoveRange(context.Neighborhoods);
                await context.SaveChangesAsync();
            }

            if (context.Neighborhoods.Any())
            {
                _logger.LogInformation("Database already has data. Skipping seeding.");
                return;
            }

            _logger.LogInformation("Seeding database...");

            bool seededSuccessfully = false;

            try
            {
                // Try live seeding from Toronto Open Data API
                seededSuccessfully = await SeedFromLiveApiAsync(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to seed from Live API. Falling back to Mock seeding.");
            }

            if (!seededSuccessfully)
            {
                SeedMockData(context);
            }
        }

        private async Task<bool> SeedFromLiveApiAsync(PulseDbContext context)
        {
            _logger.LogInformation("Attempting to fetch neighborhood boundaries from Toronto Open Data...");

            // 1. Query CKAN API to get package details for 'neighbourhoods'
            var ckanUrl = "https://ckan0.cf.opendata.inter.prod-toronto.ca/api/3/action/package_show?id=neighbourhoods";
            var response = await _httpClient.GetAsync(ckanUrl);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"CKAN API returned status code {response.StatusCode}");
                return false;
            }

            var jsonString = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(jsonString);
            var root = document.RootElement;
            
            if (!root.TryGetProperty("success", out var successElement) || !successElement.GetBoolean())
            {
                _logger.LogWarning("CKAN API call was unsuccessful.");
                return false;
            }

            var resources = root.GetProperty("result").GetProperty("resources");
            string? geoJsonUrl = null;

            foreach (var resource in resources.EnumerateArray())
            {
                var format = resource.GetProperty("format").GetString() ?? "";
                var name = resource.GetProperty("name").GetString() ?? "";
                // Look for GeoJSON format (either 4326 WGS84 coordinate system or general)
                if (format.Equals("GeoJSON", StringComparison.OrdinalIgnoreCase) && name.Contains("4326"))
                {
                    geoJsonUrl = resource.GetProperty("url").GetString();
                    break;
                }
            }

            // Fallback to first GeoJSON if 4326 isn't explicitly named
            if (string.IsNullOrEmpty(geoJsonUrl))
            {
                foreach (var resource in resources.EnumerateArray())
                {
                    var format = resource.GetProperty("format").GetString() ?? "";
                    if (format.Equals("GeoJSON", StringComparison.OrdinalIgnoreCase))
                    {
                        geoJsonUrl = resource.GetProperty("url").GetString();
                        break;
                    }
                }
            }

            if (string.IsNullOrEmpty(geoJsonUrl))
            {
                _logger.LogWarning("No GeoJSON resource found in Toronto Open Data package.");
                return false;
            }

            _logger.LogInformation($"Downloading GeoJSON from: {geoJsonUrl}");
            var geoJsonResponse = await _httpClient.GetAsync(geoJsonUrl);
            if (!geoJsonResponse.IsSuccessStatusCode)
            {
                _logger.LogWarning($"Failed to download GeoJSON. Status: {geoJsonResponse.StatusCode}");
                return false;
            }

            var geoJsonString = await geoJsonResponse.Content.ReadAsStringAsync();
            using var geoDoc = JsonDocument.Parse(geoJsonString);
            var geoRoot = geoDoc.RootElement;

            if (!geoRoot.TryGetProperty("features", out var features))
            {
                _logger.LogWarning("Invalid GeoJSON: no features property found.");
                return false;
            }

            var random = new Random();
            var neighborhoods = new List<Neighborhood>();

            foreach (var feature in features.EnumerateArray())
            {
                var properties = feature.GetProperty("properties");
                
                // Parse Name and ID
                // Fields in Toronto Open Data GeoJSON: AREA_NAME (e.g. "Clanton Park (27)") or AREA_LONG_CODE / AREA_SHORT_CODE
                string rawName = properties.TryGetProperty("AREA_NAME", out var nameProp) ? nameProp.GetString() ?? "Unknown" : "Unknown";
                
                // Strip the official ID from name like "Annex (95)" or get it directly from AREA_SHORT_CODE
                int areaId = 0;
                string cleanName = rawName;
                if (properties.TryGetProperty("AREA_SHORT_CODE", out var codeProp))
                {
                    int.TryParse(codeProp.GetString() ?? codeProp.GetInt32().ToString(), out areaId);
                }
                else if (rawName.Contains("(") && rawName.Contains(")"))
                {
                    var startIndex = rawName.LastIndexOf('(');
                    var endIndex = rawName.LastIndexOf(')');
                    var idString = rawName.Substring(startIndex + 1, endIndex - startIndex - 1);
                    int.TryParse(idString, out areaId);
                    cleanName = rawName.Substring(0, startIndex).Trim();
                }

                string id = cleanName.ToLower().Replace(" ", "-").Replace("/", "-").Replace(",", "").Replace(".", "");
                
                // Get the Geometry sub-object as string
                var geometry = feature.GetProperty("geometry");
                string geometryJson = JsonSerializer.Serialize(geometry);

                // Generate realistic scores and metrics
                var safety = Math.Round(60 + random.NextDouble() * 38, 1);
                var transit = Math.Round(55 + random.NextDouble() * 43, 1);
                var education = Math.Round(65 + random.NextDouble() * 33, 1);
                var lifeSkills = Math.Round(50 + random.NextDouble() * 45, 1);
                var overall = Math.Round((safety + transit + education + lifeSkills) / 4.0, 1);

                var population = random.Next(15000, 65000);
                var avgIncome = random.Next(45000, 145000);
                var avgRent = random.Next(16000, 38000) / 10m; // $1,600 to $3,800

                var nh = new Neighborhood
                {
                    Id = id,
                    Name = cleanName,
                    Number = areaId,
                    GeometryJson = geometryJson,
                    Population = population,
                    AverageIncome = avgIncome,
                    AverageRent = avgRent,
                    SafetyScore = safety,
                    TransitScore = transit,
                    EducationScore = education,
                    LifeSkillsScore = lifeSkills,
                    OverallScore = overall,
                    AiSummary = $"The {cleanName} neighborhood (Area #{areaId}) is a vibrant Toronto community. It has a population of approximately {population:N0} with an average household income of ${avgIncome:N0}. It scores {overall} overall, with transit functionality rated at {transit}, safety index at {safety}, and a high quality of life."
                };

                // Seed some basic amenities for each neighborhood
                SeedAmenitiesForNeighborhood(nh, random);

                // Seed some basic crime statistics
                SeedCrimeStatisticsForNeighborhood(nh, random);

                neighborhoods.Add(nh);
            }

            if (neighborhoods.Count > 0)
            {
                await context.Neighborhoods.AddRangeAsync(neighborhoods);
                await context.SaveChangesAsync();
                _logger.LogInformation($"Successfully seeded {neighborhoods.Count} neighborhoods from Live API!");
                return true;
            }

            return false;
        }

        private void SeedMockData(PulseDbContext context)
        {
            _logger.LogInformation("Generating mock dataset for Toronto neighborhoods...");

            var random = new Random();
            var neighborhoods = new List<Neighborhood>();

            // Let's create 6 core neighborhoods with simplified bounding polygons in Toronto WGS84 coordinates
            var mockNeighborhoodsData = new[]
            {
                new { Name = "Waterfront Communities-The Island", Number = 128, Lat = 43.6426, Lng = -79.3871 },
                new { Name = "The Annex", Number = 95, Lat = 43.6703, Lng = -79.4042 },
                new { Name = "Kensington-Chinatown", Number = 78, Lat = 43.6538, Lng = -79.3998 },
                new { Name = "Willowdale East", Number = 37, Lat = 43.7689, Lng = -79.4138 },
                new { Name = "The Beaches", Number = 63, Lat = 43.6710, Lng = -79.2941 },
                new { Name = "Trinity-Bellwoods", Number = 81, Lat = 43.6473, Lng = -79.4139 }
            };

            foreach (var item in mockNeighborhoodsData)
            {
                string id = item.Name.ToLower().Replace(" ", "-").Replace("/", "-").Replace(",", "");
                
                // Build a simple 5-point square polygon centered on Lat/Lng for Leaflet mapping
                double offset = 0.008;
                var polygonPoints = new[]
                {
                    new[] { item.Lng - offset, item.Lat - offset },
                    new[] { item.Lng + offset, item.Lat - offset },
                    new[] { item.Lng + offset, item.Lat + offset },
                    new[] { item.Lng - offset, item.Lat + offset },
                    new[] { item.Lng - offset, item.Lat - offset } // Close loop
                };
                
                var geometryObj = new
                {
                    type = "Polygon",
                    coordinates = new[] { polygonPoints }
                };
                string geometryJson = JsonSerializer.Serialize(geometryObj);

                var safety = Math.Round(65 + random.NextDouble() * 30, 1);
                var transit = Math.Round(60 + random.NextDouble() * 38, 1);
                var education = Math.Round(70 + random.NextDouble() * 25, 1);
                var lifeSkills = Math.Round(55 + random.NextDouble() * 40, 1);
                var overall = Math.Round((safety + transit + education + lifeSkills) / 4.0, 1);

                var population = random.Next(20000, 45000);
                var avgIncome = random.Next(55000, 125000);
                var avgRent = random.Next(18000, 32000) / 10m;

                var nh = new Neighborhood
                {
                    Id = id,
                    Name = item.Name,
                    Number = item.Number,
                    GeometryJson = geometryJson,
                    Population = population,
                    AverageIncome = avgIncome,
                    AverageRent = avgRent,
                    SafetyScore = safety,
                    TransitScore = transit,
                    EducationScore = education,
                    LifeSkillsScore = lifeSkills,
                    OverallScore = overall,
                    AiSummary = $"[Simulated Data] {item.Name} (Area #{item.Number}) is one of Toronto's most desirable communities. The area features a population of {population:N0} and an average household income of ${avgIncome:N0}. It has an overall score of {overall}, boasting high walkability, excellent transit access, and great school rankings."
                };

                SeedAmenitiesForNeighborhood(nh, random);
                SeedCrimeStatisticsForNeighborhood(nh, random);

                neighborhoods.Add(nh);
            }

            context.Neighborhoods.AddRange(neighborhoods);
            context.SaveChanges();
            _logger.LogInformation($"Successfully seeded {neighborhoods.Count} mock neighborhoods!");
        }

        private void SeedAmenitiesForNeighborhood(Neighborhood nh, Random random)
        {
            var amenityTypes = new[] { "Library", "CommunityCenter", "School", "Park", "TransitStop" };
            int count = random.Next(3, 8);
            
            // Extract center coordinates from geometry if possible, otherwise use default
            double centerLat = 43.65;
            double centerLng = -79.38;

            try
            {
                using var geomDoc = JsonDocument.Parse(nh.GeometryJson);
                var geomRoot = geomDoc.RootElement;
                if (geomRoot.TryGetProperty("coordinates", out var coords) && coords.GetArrayLength() > 0)
                {
                    var ring = coords[0];
                    if (ring.GetArrayLength() > 0)
                    {
                        var firstPt = ring[0];
                        centerLng = firstPt[0].GetDouble();
                        centerLat = firstPt[1].GetDouble();
                    }
                }
            }
            catch {}

            for (int i = 0; i < count; i++)
            {
                var type = amenityTypes[random.Next(amenityTypes.Length)];
                nh.Amenities.Add(new Amenity
                {
                    Name = $"{nh.Name} {type} #{i + 1}",
                    Type = type,
                    Latitude = centerLat + (random.NextDouble() - 0.5) * 0.005,
                    Longitude = centerLng + (random.NextDouble() - 0.5) * 0.005
                });
            }
        }

        private void SeedCrimeStatisticsForNeighborhood(Neighborhood nh, Random random)
        {
            var crimeTypes = new[] { "Assault", "Auto Theft", "Break and Enter", "Robbery", "Theft Over" };
            
            foreach (var crime in crimeTypes)
            {
                int count = random.Next(10, 200);
                double rate = Math.Round((double)count / nh.Population * 100000.0, 1);
                
                nh.CrimeStatistics.Add(new CrimeStatistic
                {
                    CrimeType = crime,
                    Year = 2025,
                    Count = count,
                    RatePer100k = rate
                });
            }
        }
    }
}
