using System.Security.Cryptography;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;

namespace Laundrypress.App.Services;

/// <summary>Gère un secret QR persistant, partagé entre postes et gardé en cache par instance.</summary>
public sealed class QrSecretService
{
    private const string Cle = "secret_qr";
    private readonly IParametreRepository _depot;
    private readonly SemaphoreSlim _verrou = new(1, 1);
    private string? _secret;

    public QrSecretService(IParametreRepository depot) => _depot = depot ?? throw new ArgumentNullException(nameof(depot));

    public async Task<ResultatOperation<string>> ObtenirAsync()
    {
        if (_secret is not null) return new(true, string.Empty, _secret);
        await _verrou.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_secret is not null) return new(true, string.Empty, _secret);
            var existant = await Task.Run(() => _depot.Obtenir(Cle)).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(existant))
            {
                var candidat = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
                await Task.Run(() =>
                {
                    if (_depot is IDepotSecretQr depotQr) depotQr.InsererSiAbsent(Cle, candidat);
                    else _depot.Definir(Cle, candidat);
                }).ConfigureAwait(false);
                // Relire après l'upsert : deux postes concurrents doivent renvoyer la valeur finalement stockée.
                existant = await Task.Run(() => _depot.Obtenir(Cle)).ConfigureAwait(false);
            }
            _secret = existant ?? throw new InvalidOperationException("Le secret QR n'a pas pu être relu après création.");
            return new(true, string.Empty, _secret);
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de préparer la validation des factures QR", ex);
            return new(false, ErreurBaseHelper.Message(ex));
        }
        finally { _verrou.Release(); }
    }
}
