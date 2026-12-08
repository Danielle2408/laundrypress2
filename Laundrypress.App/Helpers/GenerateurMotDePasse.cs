using System.Security.Cryptography;

namespace Laundrypress.App.Helpers;

/// <summary>Génère des mots de passe temporaires aléatoires sans caractères ambigus.</summary>
public static class GenerateurMotDePasse
{
    private const string Lettres = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz";
    private const string Chiffres = "23456789";
    private const string Caracteres = Lettres + Chiffres;

    public static string Generer(int longueur = 10, Func<int, int>? alea = null)
    {
        if (longueur < 8)
            throw new ArgumentOutOfRangeException(nameof(longueur), "Un mot de passe temporaire doit comporter au moins 8 caractères.");

        int Tirer(int maximum)
        {
            var valeur = alea is null ? RandomNumberGenerator.GetInt32(maximum) : alea(maximum);
            if (valeur < 0 || valeur >= maximum)
                throw new ArgumentOutOfRangeException(nameof(alea), "Le générateur doit renvoyer une valeur dans l'intervalle demandé.");
            return valeur;
        }

        var resultat = new char[longueur];
        resultat[0] = Lettres[Tirer(Lettres.Length)];
        resultat[1] = Chiffres[Tirer(Chiffres.Length)];
        for (var i = 2; i < resultat.Length; i++)
            resultat[i] = Caracteres[Tirer(Caracteres.Length)];

        // Le mélange évite que les deux caractères requis révèlent leur position.
        for (var i = resultat.Length - 1; i > 0; i--)
        {
            var j = Tirer(i + 1);
            (resultat[i], resultat[j]) = (resultat[j], resultat[i]);
        }

        return new string(resultat);
    }
}
