namespace Consulting.Sample.AddIn;

/// <summary>
/// A condition the user can resolve (no project selected, project read-only, nothing selected …). Its message is shown
/// to the user as it is, as a warning without stack trace, so it must already be localised (<c>Text.T(…)</c>) and say
/// what to do.
/// </summary>
/// <remarks>
/// Every other exception counts as a bug: the add-in's action (<c>ConsultingAction</c>) logs it with its stack trace
/// and shows an error that points to the log.
/// </remarks>
public sealed class ConsultingException : Exception
{
    /// <summary>Creates the exception with a localised message.</summary>
    public ConsultingException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with a localised message and the underlying cause.</summary>
    public ConsultingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Creates the exception without message (required by the exception pattern).</summary>
    public ConsultingException()
    {
    }
}
