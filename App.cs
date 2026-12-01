using Raven;
using System.Globalization;
using System.Runtime.InteropServices;

namespace MoonPhaseApp
{
    internal class Context
    {
        public Settings settings = new();

        public uint window;
        public uint theme;

        public uint image;
        public uint genButton;

        public uint format;

        public uint moonStyle;
        public uint backgroundStyle;
        public uint backgroundColour;
        public uint headingColour;
        public uint textColour;

        public uint latitude;
        public uint longitude;
        public uint date;

        public uint type;
        public uint orientation;
    }

    internal sealed class TextureRequest
    {
        public string Path { get; init; } = string.Empty;
        public uint TextureID { get; set; }
        public Action<uint>? OnTextureCreated { get; init; }
    }

    public class App
    {
        readonly Context _context;
        readonly Requester _requester;

        static uint GetWidgetAndHandleError(uint window, string widgetName)
        {
            var widget = R.Rwidget_find(window, widgetName);
            if (widget == R.R_INVALID_ID)
            {
                R.Rshutdown();
                throw new Exception($"Failed to find widget '{widgetName}' in the XML file.");
            }
            return widget;
        }

        private static readonly RTaskCallback TextureTask = userData =>
        {
            GCHandle handle = GCHandle.FromIntPtr(userData);

            try
            {
                var request = (TextureRequest)handle.Target!;

                request.TextureID = R.Rtexture_create_from_file_async(request.Path);

                bool isValid =
                    R.Rtexture_is_valid(request.TextureID) == R.R_TRUE;

                if (isValid)
                {
                    request.OnTextureCreated?.Invoke(request.TextureID);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Texture task failed: {ex}");
            }
            finally
            {
                handle.Free();
            }
        };

        private void UpdateImage(string imagePath)
        {
            string newPath = Path.GetFullPath(imagePath);

            if (!File.Exists(newPath))
                return;

            bool uiThread = R.Ris_ui_thread() == R.R_TRUE;

            if (uiThread)
            {
                uint textureId = R.Rtexture_create_from_file_async(newPath);

                if (textureId != R.R_INVALID_ID)
                    R.Rimage_set_texture(_context.image, textureId);

                return;
            }

            var request = new TextureRequest
            {
                Path = newPath,

                OnTextureCreated = textureId =>
                {
                    R.Rimage_set_texture(_context.image, textureId);
                }
            };

            GCHandle handle = GCHandle.Alloc(request);

            R.Rtask_post(TextureTask, GCHandle.ToIntPtr(handle));
        }

        private async Task GenerateImageAsync()
        {
            try
            {
                _requester.RefreshPayload(_context.settings);

                if (_context.settings?.Format == "svg")
                {
                    R.Rmessage_box(_context.window, "NOT IMPLEMENTED", "SVG is not implemented yet, please use PNG for now", RMessageButtons.R_MESSAGE_OK);
                    return;
                }

                string imageUrl = await _requester.Request();

                if (string.IsNullOrWhiteSpace(imageUrl))
                    throw new Exception("AstronomyAPI returned an empty image URL.");

                byte[] imageBytes = await _requester.client.GetByteArrayAsync(imageUrl);

                if (imageBytes.Length == 0)
                    throw new Exception("Downloaded image is empty.");

                string cacheDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "MoonPhaseApp",
                    "Cache"
                );

                Directory.CreateDirectory(cacheDirectory);

                string imagePath = Path.Combine(cacheDirectory, "current_image.png");

                await File.WriteAllBytesAsync(imagePath, imageBytes);

                UpdateImage(imagePath);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Moon image generation failed: {ex}");
            }
        }

        void BindActions(Context context)
        {
            R.Raction_bind("image.generate", (_, _, _) =>
            {
                _ = GenerateImageAsync();
            }, 0);

            R.Raction_bind("theme.changed", (_, _, _) =>
            {
                string[] options = ["Lunar", "Lunar Light"];

                int index = R.Rcombo_box_get_selected(context.theme);

                if (index >= 0 && index < options.Length)
                {
                    _ = R.Rtheme_use(options[index]);
                }
            }, 0);

            R.Raction_bind("sidebar.help", (_, _, _) =>
            {
                string message = "For the Background Colour, Heading Colour, and Text Colour fields," +
                                 " you can use any valid CSS colour name (e.g., 'red', 'blue', 'green')" +
                                 " or a hexadecimal colour code (e.g., '#FF0000' for red).\n" +
                                 "To finalize the input you need to press Enter after completeing the colour!";
                R.Rmessage_box(context.window, "Help", message, RMessageButtons.R_MESSAGE_OK);
            }, 0);

            R.Raction_bind("format.changed", (_, _, _) =>
            {
                string[] options = ["png", "svg"];

                int index = R.Rcombo_box_get_selected(context.format);

                if (index >= 0 && index < options.Length)
                {
                    context.settings?.Format = options[index];
                }
            }, 0);

            R.Raction_bind("style.moonStyle", (_, _, _) =>
            {
                string[] options = ["default", "sketch", "shaded"];

                int index = R.Rcombo_box_get_selected(context.moonStyle);

                if (index >= 0 && index < options.Length)
                {
                    context.settings?.MoonStyle = options[index];
                }
            }, 0);

            R.Raction_bind("style.backgroundStyle", (_, _, _) =>
            {
                string[] options = ["stars", "solid"];

                int index = R.Rcombo_box_get_selected(context.backgroundStyle);

                if (index >= 0 && index < options.Length)
                {
                    context.settings?.BackgroundStyle = options[index];
                }
            }, 0);

            R.Raction_bind("style.backgroundColour", (_, _, _) =>
            {
                string colour = R.Rtext_input_get_text(context.backgroundColour);
                context.settings?.BackgroundColour =
                    colour != string.Empty ?
                    colour.ToLower() :
                    new Settings().GetDefaultSettings().BackgroundColour;
            }, 0);

            R.Raction_bind("style.headingColour", (_, _, _) =>
            {
                string colour = R.Rtext_input_get_text(context.headingColour);
                context.settings?.HeadingColour =
                    colour != string.Empty ?
                    colour.ToLower() :
                    new Settings().GetDefaultSettings().HeadingColour;
            }, 0);

            R.Raction_bind("style.textColour", (_, _, _) =>
            {
                string colour = R.Rtext_input_get_text(context.textColour);
                context.settings?.TextColour =
                    colour != string.Empty ?
                    colour.ToLower() :
                    new Settings().GetDefaultSettings().TextColour;
            }, 0);

            R.Raction_bind("observer.latitude", (_, _, _) =>
            {
                string latitude = R.Rtext_input_get_text(context.latitude);
                context.settings?.Latitude =
                    latitude != string.Empty && double.TryParse(latitude, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out _) ?
                    Convert.ToDouble(latitude) :
                    new Settings().GetDefaultSettings().Latitude;
            }, 0);

            R.Raction_bind("observer.longitude", (_, _, _) =>
            {
                string longitude = R.Rtext_input_get_text(context.longitude);
                context.settings?.Longitude =
                    longitude != string.Empty && double.TryParse(longitude, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out _) ?
                    Convert.ToDouble(longitude) :
                    new Settings().GetDefaultSettings().Longitude;
            }, 0);

            R.Raction_bind("observer.date", (_, _, _) =>
            {
                R.Rdate_picker_get_date(context.date, out int year, out int month, out int day);
                context.settings?.Date = $"{year}-{month:D2}-{day:D2}";
            }, 0);

            R.Raction_bind("observer.type", (_, _, _) =>
            {
                string[] options = ["portrait-simple", "landscape-simple"];

                int index = R.Rcombo_box_get_selected(context.type);

                if (index >= 0 && index < options.Length)
                {
                    context.settings?.Type = options[index];
                }
            }, 0);

            R.Raction_bind("observer.orientation", (_, _, _) =>
            {
                string[] options = ["north-up", "south-up"];

                int index = R.Rcombo_box_get_selected(context.orientation);

                if (index >= 0 && index < options.Length)
                {
                    context.settings?.Orientation = options[index];
                }
            }, 0);
        }

        public App(Settings settings, Requester requester)
        {
            _context = new()
            {
                settings = settings
            };
            _requester = requester;

            if (R.Rinit(RBackend.R_BACKEND_VULKAN) != R.R_TRUE)
            {
                throw new Exception("Failed to initialize Raven.");
            }

            string themesFolder = Path.GetFullPath(@"Assets/Themes");
            R.Rtheme_load(Path.Combine(themesFolder, "Lunar.xml"));
            R.Rtheme_load(Path.Combine(themesFolder, "Lunar Light.xml"));
            _ = R.Rtheme_use("Lunar");

            _context.window = R.Rwindow_create_from_xml_file("UI/Main.xml");
            if (_context.window == R.R_INVALID_ID)
            {
                R.Rshutdown();
                Environment.Exit(1);
            }

            string iconPath = Path.GetFullPath(@"Assets/Icons/icon.ico");
            WindowIcon.Set(_context.window, iconPath);

            _context.theme = GetWidgetAndHandleError(_context.window, "theme");

            _context.image = GetWidgetAndHandleError(_context.window, "genImage");
            _context.genButton = GetWidgetAndHandleError(_context.window, "genButton");

            // Format
            _context.format = GetWidgetAndHandleError(_context.window, "format");
            // Style
            _context.moonStyle = GetWidgetAndHandleError(_context.window, "moonStyle");
            _context.backgroundStyle = GetWidgetAndHandleError(_context.window, "backgroundStyle");
            _context.backgroundColour = GetWidgetAndHandleError(_context.window, "backgroundColour");
            _context.headingColour = GetWidgetAndHandleError(_context.window, "headingColour");
            _context.textColour = GetWidgetAndHandleError(_context.window, "textColour");
            // Observer
            _context.latitude = GetWidgetAndHandleError(_context.window, "latitude");
            _context.longitude = GetWidgetAndHandleError(_context.window, "longitude");
            _context.date = GetWidgetAndHandleError(_context.window, "date");
            // View
            _context.type = GetWidgetAndHandleError(_context.window, "type");
            _context.orientation = GetWidgetAndHandleError(_context.window, "orientation");

            BindActions(_context);
        }

        public int Run()
        {
            while (R.Rwait_frame(-1.0) != 0) { }
            R.Rshutdown();
            return R.Rget_exit_code();
        }
    }
}
