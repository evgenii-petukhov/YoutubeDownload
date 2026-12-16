using YoutubeDownload.Results;

try
{
    return await RunAsync(args);
}
catch (DownloadException ex)
{
    Console.Error.WriteLine($"Error ({ex.Kind}): {ex.Message}");
    return (int)ex.Kind;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error ({FailureKind.General}): {ex.Message}");
    return (int)FailureKind.General;
}

// Pipeline entry point. The user story phases fill in the stages.
static Task<int> RunAsync(string[] args)
{
    throw new DownloadException(FailureKind.General, "Not implemented yet.");
}
