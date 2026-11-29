using dotenv.net;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace MoonPhaseApp
{
    public class Requester
    {
        public class MoonPayload
        {
            public string Format { get; set; } = "png";

            public Style Style { get; set; } = new();

            public Observer Observer { get; set; } = new();

            public View View { get; set; } = new();
        }

        public class Style
        {
            public string MoonStyle { get; set; } = "default";
            public string BackgroundStyle { get; set; } = "stars";
            public string BackgroundColor { get; set; } = "black";
            public string HeadingColor { get; set; } = "white";
            public string TextColor { get; set; } = "white";
        }

        public class Observer
        {
            public double Latitude { get; set; } = 0.0;
            public double Longitude { get; set; } = 0.0;
            public string Date { get; set; } = "";
        }

        public class View
        {
            public string Type { get; set; } = "portrait-simple";
            public string Orientation { get; set; } = "south-up";
        }

        public readonly HttpClient client = new();

        readonly string appID = string.Empty;
        readonly string appSecret = string.Empty;

        readonly string _authString = string.Empty;

        private Settings _settings;
        private MoonPayload _payload;

        public Requester(Settings settings, IDictionary<string, string> envVar)
        {
            _settings = settings;

            appID = envVar["APP_ID"];
            appSecret = envVar["APP_SECRET"];

            _authString = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{appID}:{appSecret}"));

            _payload = new MoonPayload
            {
                Format = _settings.Format,
                Style = new Style
                {
                    MoonStyle = _settings.MoonStyle,
                    BackgroundStyle = _settings.BackgroundStyle,
                    BackgroundColor = _settings.BackgroundColour,
                    HeadingColor = _settings.HeadingColour,
                    TextColor = _settings.TextColour
                },
                Observer = new Observer
                {
                    Latitude = _settings.Latitude,
                    Longitude = _settings.Longitude,
                    Date = _settings.Date
                },
                View = new View
                {
                    Type = _settings.Type,
                    Orientation = _settings.Orientation
                }
            };
        }

        public void RefreshPayload(Settings settings)
        {
            _payload = new MoonPayload
            {
                Format = settings.Format,
                Style = new Style
                {
                    MoonStyle = settings.MoonStyle,
                    BackgroundStyle = settings.BackgroundStyle,
                    BackgroundColor = settings.BackgroundColour,
                    HeadingColor = settings.HeadingColour,
                    TextColor = settings.TextColour
                },
                Observer = new Observer
                {
                    Latitude = settings.Latitude,
                    Longitude = settings.Longitude,
                    Date = settings.Date
                },
                View = new View
                {
                    Type = settings.Type,
                    Orientation = settings.Orientation
                }
            };
        }

        public async Task<string> Request()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.astronomyapi.com/api/v2/studio/moon-phase");
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", _authString);
            request.Content = JsonContent.Create(_payload);

            using HttpResponseMessage response = await client.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                string errorBody = await response.Content.ReadAsStringAsync();
                // Log or inspect errorBody to see the exact validation failure
                throw new HttpRequestException($"Status {(int)response.StatusCode}: {errorBody}");
            }

            string jsonResponse = await response.Content.ReadAsStringAsync();
            using JsonDocument doc = JsonDocument.Parse(jsonResponse);
            string? imageUrl = doc.RootElement
                .GetProperty("data")
                .GetProperty("imageUrl")
                .GetString();

            return imageUrl ?? string.Empty;
        }
    }
}