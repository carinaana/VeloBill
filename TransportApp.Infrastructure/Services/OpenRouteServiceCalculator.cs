using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using TransportApp.Core.Interfaces;

namespace TransportApp.Infrastructure.Services
{
    public class OpenRouteServiceCalculator : IRouteCalculatorService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;

        public OpenRouteServiceCalculator(HttpClient httpClient, IConfiguration config)
        {
            _httpClient = httpClient;
            _apiKey = config["OpenRouteService:ApiKey"] ?? throw new Exception("API Key lipsă!");
            _httpClient.BaseAddress = new Uri(config["OpenRouteService:BaseUrl"] ?? "https://api.openrouteservice.org");
        }

        public async Task<decimal> CalculateDistanceKmAsync(string startPoint, string endPoint)
        {

            var startCoords = await GetCoordinatesAsync(startPoint);
            var endCoords = await GetCoordinatesAsync(endPoint);

            if (startCoords == null || endCoords == null)
                throw new Exception("Nu am putut găsi coordonatele pentru unul dintre orașe. Verificați denumirea.");

            var routeUrl = $"/v2/directions/driving-hgv?api_key={_apiKey}&start={startCoords.Value.lon},{startCoords.Value.lat}&end={endCoords.Value.lon},{endCoords.Value.lat}";

            var response = await _httpClient.GetAsync(routeUrl);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var doc = JsonDocument.Parse(json);

            var distanceMeters = doc.RootElement
                .GetProperty("features")[0]
                .GetProperty("properties")
                .GetProperty("summary")
                .GetProperty("distance").GetDecimal();

            return Math.Round(distanceMeters / 1000m, 2);
        }

        private async Task<(string lon, string lat)?> GetCoordinatesAsync(string cityName)
        {
            var response = await _httpClient.GetAsync($"/geocode/search?api_key={_apiKey}&text={cityName}");
            if (!response.IsSuccessStatusCode) return null;

            var json = await response.Content.ReadAsStringAsync();
            var doc = JsonDocument.Parse(json);

            var features = doc.RootElement.GetProperty("features");
            if (features.GetArrayLength() == 0) return null;

            var coords = features[0].GetProperty("geometry").GetProperty("coordinates");
            return (coords[0].ToString(), coords[1].ToString());
        }
    }
}
