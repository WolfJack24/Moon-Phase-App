namespace MoonPhaseApp
{
    public class Settings
    {
        // Format
        public string Format { get; set; } = string.Empty;

        // Style
        public string MoonStyle { get; set; } = string.Empty;
        public string BackgroundStyle { get; set; } = string.Empty;
        public string BackgroundColour { get; set; } = string.Empty;
        public string HeadingColour { get; set; } = string.Empty;
        public string TextColour { get; set; } = string.Empty;

        // Observer
        public double Latitude { get; set; } = 0.0;
        public double Longitude { get; set; } = 0.0;
        public string Date { get; set; } = string.Empty;

        // View
        public string Type { get; set; } = string.Empty;
        public string Orientation { get; set; } = string.Empty;

        public Settings GetDefaultSettings()
        {
            return new Settings()
            {
                Format = "png",
                MoonStyle = "default",
                BackgroundStyle = "stars",
                BackgroundColour = "black",
                HeadingColour = "white",
                TextColour = "white",
                Latitude = 6.56774,
                Longitude = 79.88956,
                Date = DateTime.Today.ToString("yyyy-MM-dd"),
                Type = "portrait-simple",
                Orientation = "south-up"
            };
        }
    }
}