namespace ResumeOptim.API.Services;

/// <summary>
/// A permanent analysis failure that retrying will not fix (e.g. AI provider rejected the
/// request, unreadable resume). Hangfire does not retry it, and its message is shown to the user,
/// so keep messages user-friendly and free of internal details.
/// </summary>
public class AnalysisFailedException : Exception
{
    public AnalysisFailedException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
