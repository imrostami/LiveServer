using LiveServer.Application;
using LiveServer.Cli;
using LiveServer.Config;
using LiveServer.Infrastructure;
using LiveServer.Services;

const string Version = "1.0.0";

if (args.Length > 0
    && args[0].Equals("init", StringComparison.OrdinalIgnoreCase))
{
    var target = Path.Combine(Environment.CurrentDirectory, "liveserver.json");

    if (File.Exists(target))
    {
        CliHelp.WriteError("liveserver.json already exists.");
        return 1;
    }

    ConfigLoader.WriteDefaultConfig(target, Version);
    Console.WriteLine("Created " + target);
    return 0;
}

var configPath = ConfigLoader.ResolveConfigPath(args);
var defaults = ConfigLoader.LoadDefaults(configPath, out var configError);

if (configError is not null)
{
    CliHelp.WriteError(configError);
    return 1;
}

var parsedOptions = CliParser.Parse(
    args,
    out var showHelp,
    out var showVersion,
    out var error,
    defaults);

if (showHelp)
{
    CliHelp.WriteHelp(Version);
    return 0;
}

if (showVersion)
{
    CliHelp.WriteVersion(Version);
    return 0;
}

if (error is not null)
{
    CliHelp.WriteError(error);
    return 1;
}

var root = PathResolver.ResolveRoot(parsedOptions.RootPath);
var options = parsedOptions with { RootPath = root };

var printer = new ConsolePrinter(options.NoColor, options.Quiet);
var reporter = new ConsoleReporter(printer);
var application = new LiveServerApplication(
    options,
    root,
    Version,
    printer,
    reporter,
    new BrowserLauncher());

return await application.RunAsync();
