namespace Laundrypress.App.Helpers;

public sealed class ImageInvalideException : Exception
{
    public const string MessageParDefaut = "Ce fichier n'est pas une image valide";
    public ImageInvalideException(Exception? innerException = null) : base(MessageParDefaut, innerException) { }
}
