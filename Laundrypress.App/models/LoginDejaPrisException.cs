namespace Laundrypress.App.Models;

/// <summary>Signale un conflit d'identifiant de connexion, y compris après normalisation de casse.</summary>
public sealed class LoginDejaPrisException : Exception
{
    public LoginDejaPrisException(string login, Exception? innerException = null)
        : base($"L'identifiant « {login} » est déjà utilisé.", innerException) { }
}
