namespace DrawTideApp.Core.Exceptions;

/// <summary>
/// Exception thrown when image processing operations fail
/// </summary>
public class ImageProcessingException : Exception
{
    public ImageProcessingException(string message) : base(message) { }
    public ImageProcessingException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>
/// Exception thrown when image validation fails
/// </summary>
public class ImageValidationException : ImageProcessingException
{
    public ImageValidationException(string message) : base(message) { }
    public ImageValidationException(string message, Exception innerException) : base(message, innerException) { }
}
