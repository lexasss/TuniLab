using Spectre.Console;
using Spectre.Console.Cli;
using System.ComponentModel;
using System.Globalization;

namespace Server;

[Flags]
internal enum ServiceTypes
{
    None = 0,
    LeapMotion = 1 << 0,
    MyGaze = 1 << 1,
    TobiiEyeX = 1 << 2,
    SmartEye = 1 << 3,
    Sound = 1 << 4,
    Screen = 1 << 5,
    Gamepad = 1 << 6,
    Belt = 1 << 7,
    StreamDeck = 1 << 8,
    Driving = 1 << 9,
    Camera = 1 << 10,
    CarlaTel = 1 << 11,
    CarlaLib = 1 << 12,
    All = 0x7FFFFFFF
}

/// <summary>
/// Command-line settings for the application. 
/// Always run <see cref="Resolve"/> method before using its values.
/// </summary>
internal class CliSettings : CommandSettings
{
    [CommandOption("-s|--services <SERVICES>")]
    [Description("Enabled services")]
    [DefaultValue(ServiceTypes.None)]
    public ServiceTypes Services { get; set; } = ServiceTypes.None;

    [CommandOption("-v|--verbose")]
    [Description("Debug info is printed in the verbose mode.")]
    [DefaultValue(false)]
    public bool IsVerbose { get; set; }

    [CommandOption("-d|--debug")]
    [Description("Sets to the debug mode.")]
    [DefaultValue(false)]
    public bool IsDebugMode { get; set; }

    public bool Resolve()
    {
        bool canContinue = true;

        canContinue = canContinue && SelectServices();

        return canContinue;
    }

    #region Internal

    private bool SelectServices()
    {
        var availableServices = Enum.GetValues<ServiceTypes>()
            .Where(x => x is not ServiceTypes.None and not ServiceTypes.All);

        if (Services == ServiceTypes.None)
        {
            var selectedServices = AnsiConsole.Prompt(
                new MultiSelectionPrompt<ServiceTypes>()
                    .Title("Choose services to enable:")
                    .InstructionsText("[grey](Press [blue]<space>[/] to toggle, [green]<enter>[/] to confirm)[/]")
                    .NotRequired()
                    .AddChoices(availableServices));

            Services = selectedServices.Aggregate(
                ServiceTypes.None,
                (result, service) => result | service);
        }

        if (Services == ServiceTypes.None)
        {
            AnsiConsole.MarkupLine("[red]No services enabled[/]");
            return false;
        }

        AnsiConsole.WriteLine("Enabled services:");
        foreach (ServiceTypes st in availableServices)
        {
            if (st != ServiceTypes.None && st != ServiceTypes.All && Services.HasFlag(st))
            {
                AnsiConsole.MarkupLine($" - [green]{st}[/]");
            }
        }

        return true;
    }

    #endregion
}

internal sealed class ServiceTypesConverter : TypeConverter
{
    public override bool CanConvertFrom(
        ITypeDescriptorContext? context,
        Type sourceType)
    {
        return sourceType == typeof(string)
            || base.CanConvertFrom(context, sourceType);
    }

    public override object? ConvertFrom(
        ITypeDescriptorContext? context,
        CultureInfo? culture,
        object value)
    {
        if (value is not string text)
            return base.ConvertFrom(context, culture, value);

        ServiceTypes result = ServiceTypes.None;

        foreach (var item in text.Split(',', StringSplitOptions.TrimEntries))
        {
            if (!Enum.TryParse<ServiceTypes>(item, true, out var service))
                throw new FormatException($"Unknown service type: {item}");

            result |= service;
        }

        return result;
    }
}