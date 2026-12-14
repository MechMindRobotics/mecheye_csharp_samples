/*
With this sample, you can set a writable root directory for Mech-Eye API logs, obtain the
effective log directory, export the generated logs, and query the log persistence status.
*/

using System;
using System.IO;
using MMind.Eye;

internal class ConfigureApiLogging
{
    private static void PrintStage(string stage)
    {
        Console.WriteLine("[stage] {0}", stage);
        Console.Out.Flush();
    }

    private static void PrintError(string operation, ErrorStatus status)
    {
        Console.Error.WriteLine(
            "{0} failed. Error code: {1}, description: {2}",
            operation,
            status.ErrorCode,
            status.ErrorDescription);
        Console.Error.Flush();
    }

    private static string ExceptionTypeName(Exception exception)
    {
        try
        {
            Type exceptionType = exception.GetType();
            return exceptionType.FullName ?? exceptionType.Name;
        }
        catch
        {
            return "<failed to read exception type>";
        }
    }

    private static string ExceptionMessage(Exception exception)
    {
        try
        {
            return exception.Message ?? "<null>";
        }
        catch
        {
            return "<failed to read exception message>";
        }
    }

    private static string ExceptionHResult(Exception exception)
    {
        try
        {
            return String.Format("0x{0:X8}", exception.HResult);
        }
        catch
        {
            return "<failed to read exception HResult>";
        }
    }

    private static void PrintExceptionChain(Exception exception)
    {
        Exception current = exception;
        int depth = 0;
        while (current != null && depth < 16)
        {
            Console.Error.WriteLine(
                "Unhandled exception[{0}] type: {1}",
                depth,
                ExceptionTypeName(current));
            Console.Error.WriteLine(
                "Unhandled exception[{0}] Message: {1}",
                depth,
                ExceptionMessage(current));
            Console.Error.WriteLine(
                "Unhandled exception[{0}] HResult: {1}",
                depth,
                ExceptionHResult(current));

            Exception innerException;
            try
            {
                innerException = current.InnerException;
            }
            catch
            {
                Console.Error.WriteLine(
                    "Unhandled exception[{0}] InnerException: <failed to read>",
                    depth);
                Console.Error.Flush();
                return;
            }

            Console.Error.WriteLine(
                "Unhandled exception[{0}] InnerException: {1}",
                depth,
                innerException == null ? "<null>" : ExceptionTypeName(innerException));
            Console.Error.Flush();
            current = innerException;
            ++depth;
        }

        if (current != null)
        {
            Console.Error.WriteLine("InnerException chain was truncated after 16 levels.");
            Console.Error.Flush();
        }
    }

    private static int Run(string[] args)
    {
        PrintStage("validating arguments: start");
        if (args.Length != 1 || String.IsNullOrWhiteSpace(args[0]))
        {
            Console.Error.WriteLine(
                "Usage: ConfigureApiLogging <runtime-data-root>");
            return 1;
        }
        PrintStage("validating arguments: completed");

        // Set the runtime data root before any other API call that may initialize the Logger.
        PrintStage("Log.SetRuntimeDataRoot: start");
        ErrorStatus setStatus = Log.SetRuntimeDataRoot(args[0]);
        PrintStage("Log.SetRuntimeDataRoot: completed");
        if (!setStatus.IsOK())
        {
            PrintError("Setting the runtime data root", setStatus);
            return 1;
        }

        PrintStage("Log.RuntimeDataRoot: start");
        string runtimeDataRoot;
        ErrorStatus rootStatus = Log.RuntimeDataRoot(out runtimeDataRoot);
        PrintStage("Log.RuntimeDataRoot: completed");
        if (!rootStatus.IsOK())
        {
            PrintError("Querying the injected runtime data root", rootStatus);
            return 1;
        }

        PrintStage("Log.CurrentApiLogDir: start");
        string logDirectory;
        ErrorStatus directoryStatus = Log.CurrentApiLogDir(out logDirectory);
        PrintStage("Log.CurrentApiLogDir: completed");
        if (!directoryStatus.IsOK())
        {
            PrintError("Resolving the API log directory", directoryStatus);
            return 1;
        }

        // ExportLogs initializes the Logger and creates a real API log file without requiring a
        // camera. The exported copy makes this sample suitable for a standalone smoke test.
        string exportDirectory = Path.Combine(runtimeDataRoot, "exported_api_logs");
        PrintStage("Log.ExportLogs: start");
        ErrorStatus exportStatus = Log.ExportLogs(exportDirectory, true);
        PrintStage("Log.ExportLogs: completed");
        if (!exportStatus.IsOK())
        {
            PrintError("Exporting the API logs", exportStatus);
            return 1;
        }

        PrintStage("Log.GetLogStatus: start");
        LogStatus logStatus;
        ErrorStatus queryStatus = Log.GetLogStatus(out logStatus);
        PrintStage("Log.GetLogStatus: completed");
        if (!queryStatus.IsOK())
        {
            PrintError("Querying the API log persistence status", queryStatus);
            return 1;
        }

        Console.WriteLine("Injected runtime data root: {0}", runtimeDataRoot);
        Console.WriteLine("API log directory: {0}", logDirectory);
        Console.WriteLine("Exported logs: {0}", exportDirectory);
        Console.WriteLine("Log persistence state: {0}", logStatus.State);
        Console.WriteLine("Log persistence code: {0}", logStatus.Code);
        Console.WriteLine("Dropped log events: {0}", logStatus.DropEventCount);

        if (logStatus.State != LogPersistState.Healthy)
        {
            Console.Error.WriteLine("Log persistence is not healthy: {0}", logStatus.Message);
            return 2;
        }

        return 0;
    }

    private static int Main(string[] args)
    {
        try
        {
            return Run(args);
        }
        catch (Exception exception)
        {
            PrintExceptionChain(exception);
            return 3;
        }
    }
}
