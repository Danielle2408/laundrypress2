namespace Laundrypress.App.Models;

public sealed record ResultatUtilisateurs<T>(bool Succes, string Message, T? Valeur = default,
    IReadOnlyDictionary<string, string>? ErreursChamps = null);
