using System.Globalization;
using Newtonsoft.Json;
using RPGCreator.SDK.Common.Logging;
using Serilog;

namespace RPGCreator.EngineLib;

/// <summary>
/// This class is responsible for initializing the Serilog logger for the RPG Creator engine.
/// </summary>
public class EngineLogger : ILoggerImplementation
{
    public EngineLogger()
    {
        // After 2 years : Finally added a TRUE log file!
        var tempLogPath = Path.Combine(Path.GetTempPath(), "RPGCreatorLog");
        var logFile = DateTime.Now.ToString("yyyy-MM-dd-HH-mm-ss", CultureInfo.InvariantCulture) + ".txt";

        Directory.CreateDirectory(tempLogPath);
        
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Console()
            .WriteTo.File(Path.Combine(tempLogPath, logFile))
            .CreateLogger();
        
        // Here we need to add manually the assembly name because this class CANNOT use ScopedLogger as it would create a circular dependency.
        Log.Information("[RPGCreator.EngineLib.EngineLogger.Constructor] EngineLogger initialized.");
    }
    
    public void Write(LogLevel level, string message, params object[] args)
    {
        var serilogLevel = level switch
        {
            LogLevel.Trace => Serilog.Events.LogEventLevel.Verbose,
            LogLevel.Debug => Serilog.Events.LogEventLevel.Debug,
            LogLevel.Info => Serilog.Events.LogEventLevel.Information,
            LogLevel.Warning => Serilog.Events.LogEventLevel.Warning,
            LogLevel.Error => Serilog.Events.LogEventLevel.Error,
            LogLevel.Critical => Serilog.Events.LogEventLevel.Fatal,
            _ => Serilog.Events.LogEventLevel.Information
        };

        // ReSharper disable once TemplateIsNotCompileTimeConstant
#pragma warning disable CA2254
        Log.Write(serilogLevel, message, args);
#pragma warning restore CA2254
    }

    public void Dump(object? objToDump)
    {
        string finalMessage = "[OBJECT DUMP]";
        try 
        {
            var settings = new JsonSerializerSettings 
            { 
                Formatting = Formatting.Indented,
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
                Error = (sender, args) => { args.ErrorContext.Handled = true; } 
            };
    
            var jsonDump = JsonConvert.SerializeObject(objToDump, settings);
            finalMessage += $"\n--- OBJECT DUMP ---\n{jsonDump}\n-------------------";
        }
        catch (Exception ex)
        {
            finalMessage += $"\n(Failed to dump object of type {objToDump.GetType().Name}. Reason: {ex.Message})";
        }
        
        Log.Fatal(finalMessage);
    }
}