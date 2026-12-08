using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Laundrypress.App.Helpers;

/// <summary>
/// Représente une adresse IPv4 active détectée sur le poste courant.
/// </summary>
public record AdresseIp(string Adresse, string NomInterface, bool EstTailscale);

/// <summary>
/// Utilitaires réseau pour l'installation multi-postes sur réseau local ou Tailscale.
/// </summary>
public static class ReseauHelper
{
    /// <summary>
    /// Liste les adresses IPv4 actives de la machine (hors boucle locale 127.x et APIPA 169.254.x).
    /// Ne lève jamais d'exception afin de ne pas perturber l'écran de configuration serveur.
    /// </summary>
    public static IReadOnlyList<AdresseIp> ObtenirAdressesIp()
    {
        try
        {
            var resultats = new List<AdresseIp>();

            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up ||
                    ni.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                {
                    continue;
                }

                var props = ni.GetIPProperties();
                foreach (var unicast in props.UnicastAddresses)
                {
                    var ip = unicast.Address;
                    if (ip.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(ip))
                        continue;

                    var octets = ip.GetAddressBytes();
                    if (octets.Length != 4)
                        continue;

                    // Ignore la boucle locale (127.x) et l'auto-configuration sans DHCP (169.254.x)
                    if (octets[0] == 127 || (octets[0] == 169 && octets[1] == 254))
                        continue;

                    var texte = ip.ToString();
                    resultats.Add(new AdresseIp(texte, ni.Name, EstAdresseTailscale(texte)));
                }
            }

            // Met les adresses Tailscale en tête de liste pour faciliter le choix par l'utilisateur
            return resultats
                .OrderByDescending(a => a.EstTailscale)
                .ThenBy(a => a.Adresse, StringComparer.Ordinal)
                .ToList();
        }
        catch
        {
            return [];
        }
    }

    /// <summary>
    /// Indique si l'adresse IPv4 appartient à la plage CGNAT 100.64.0.0/10 (100.64.0.0 à 100.127.255.255)
    /// utilisée par Tailscale.
    /// </summary>
    public static bool EstAdresseTailscale(string adresse)
    {
        if (string.IsNullOrWhiteSpace(adresse))
            return false;

        var propre = adresse.Trim();
        // Exige exactement 4 octets décimaux pour éviter la notation abrégée acceptée par IPAddress.TryParse
        if (propre.Split('.').Length != 4)
            return false;

        if (!IPAddress.TryParse(propre, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
            return false;

        var octets = ip.GetAddressBytes();
        return octets[0] == 100 && octets[1] >= 64 && octets[1] <= 127;
    }
}
