using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.Web;

namespace GooglePlaceAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SearchController : ControllerBase
    {
        private readonly HttpClient httpClient;
        private readonly IConfiguration configuration;

        public SearchController(HttpClient httpClient, IConfiguration configuration)
        {
            this.httpClient = httpClient;
            this.configuration = configuration;
        }

        [HttpGet("get-placeId")]
        public async Task<IActionResult> GetGooglePlaceId(string BusinessName, string Address,string PostalCode)
        {
            try
            {

                if (BusinessName == null)
                {
                    throw new ArgumentNullException("BUSINESS NAME CAN'T BE NULL");
                }

                var input = $"{BusinessName} {Address} {PostalCode}".Trim();

                var apiKey = configuration["GooglePlacesApiKey"];
                if (apiKey == null) return StatusCode(500, "GOOGLE API KEY NOT CONFIGURED ");

                var url = configuration["GoogleMapAPI"];

                var searchQuery = HttpUtility.ParseQueryString(string.Empty);
                searchQuery["input"] = input;
                searchQuery["inputtype"] = "textquery";
                searchQuery["fields"] = "place_id,geometry,formatted_address";
                searchQuery["key"] = apiKey;

                var requestUrl = $"{url}?{searchQuery}";

                try
                {
                    var response = await httpClient.GetAsync(requestUrl);

                    if (!response.IsSuccessStatusCode)
                    {
                        return BadRequest ( "GOOGLE API ERROR");
                    }

                    var res = await response.Content.ReadAsStringAsync();
                    var googleResponse = JsonDocument.Parse(res);
                    var rootElement = googleResponse.RootElement;

                    if(!rootElement.TryGetProperty("candidates", out JsonElement candidates ))
                    {
                        return NotFound(new { error = "No candidates property in response" });
                    }

                    if (candidates.ValueKind != JsonValueKind.Array || candidates.GetArrayLength() == 0)
                    {
                        return NotFound(new { error = "No matching place found" });
                    }
                    var firstCandidate = candidates[0];

                    var placeId = firstCandidate.GetProperty("place_id").GetString();
                    var location = firstCandidate.GetProperty("geometry").GetProperty("location");
                    var lat = location.GetProperty("lat").GetDouble();
                    var lng = location.GetProperty("lng").GetDouble();
                    //var formattedAddress = firstCandidate.GetProperty("formatted_address").GetString() ;

                    return Ok(new
                    {
                        PlaceId = placeId,
                        Latitude = lat,
                        Longitude = lng
                    });

                    //return Ok(firstCandidate);



                }
                catch (Exception ex)
                {
                    return StatusCode(500, new { error = ex.Message });

                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });

            }

        }
    }
}

