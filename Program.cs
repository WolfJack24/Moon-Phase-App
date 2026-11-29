using dotenv.net;

namespace MoonPhaseApp
{
    class Program
    {
        static int Main()
        {
            DotEnv.Load();

            var envVars = DotEnv.Read();

            var settings = new Settings().GetDefaultSettings();
            var requester = new Requester(settings, envVars);
            var app = new App(settings, requester);
            return app.Run();
        }
    }
}