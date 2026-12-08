using Dapper;
using Laundrypress.App.Models;
using Npgsql;

namespace Laundrypress.App.Data;

/// <summary>
/// Accès aux données de la table utilisateur via Dapper et PostgreSQL.
/// Tout le SQL est paramétré et les enums sont stockés sous forme de texte.
/// </summary>
public class UtilisateurRepository : IUtilisateurRepository // Implémente le contrat d’accès aux comptes dans PostgreSQL.
{
    private sealed class EtatCompte
    {
        public string Role { get; set; } = string.Empty;
        public bool Actif { get; set; }
    }
    private readonly DbConnectionFactory _fabriqueConnexionsBaseDeDonnees; // ENCAPSULATION : le dépôt garde sa fabrique de connexions privée.

    public UtilisateurRepository(DbConnectionFactory fabriqueConnexionsBaseDeDonnees)
    {
        _fabriqueConnexionsBaseDeDonnees = fabriqueConnexionsBaseDeDonnees ?? throw new ArgumentNullException(nameof(fabriqueConnexionsBaseDeDonnees));
    }

    public Utilisateur? ObtenirParLogin(string identifiantConnexion)
    {
        var identifiantConnexionNettoye = identifiantConnexion?.Trim(); // Retire les espaces aux extrémités.
        if (string.IsNullOrEmpty(identifiantConnexionNettoye))
            return null;

        const string requeteRechercheUtilisateur = @"
            SELECT id,
                   nom,
                   login,
                   mot_de_passe_hash,
                   role,
                   actif,
                   doit_changer_mot_de_passe,
                   cree_le
            FROM utilisateur
            WHERE LOWER(login) = LOWER(@login)
            LIMIT 1;";

        using var connexionBaseDeDonnees = _fabriqueConnexionsBaseDeDonnees.CreerOuverte();
        return connexionBaseDeDonnees.QuerySingleOrDefault<Utilisateur>(requeteRechercheUtilisateur, new { login = identifiantConnexionNettoye });
    }

    public void MettreAJourMotDePasse(int identifiantUtilisateur, string nouvelleEmpreinteMotDePasse, bool changementMotDePasseObligatoire)
    {
        const string requeteMiseAJourMotDePasse = @"
            UPDATE utilisateur
            SET mot_de_passe_hash = @nouveauHash,
                doit_changer_mot_de_passe = @doitChanger
            WHERE id = @utilisateurId;";

        using var connexionBaseDeDonnees = _fabriqueConnexionsBaseDeDonnees.CreerOuverte();
        connexionBaseDeDonnees.Execute(requeteMiseAJourMotDePasse, new { utilisateurId = identifiantUtilisateur, nouveauHash = nouvelleEmpreinteMotDePasse, doitChanger = changementMotDePasseObligatoire });
    }

    public int Ajouter(Utilisateur utilisateurAAjouter)
    {
        ArgumentNullException.ThrowIfNull(utilisateurAAjouter);

        const string requeteAjoutUtilisateur = @"
            INSERT INTO utilisateur (nom, login, mot_de_passe_hash, role, actif, doit_changer_mot_de_passe)
            VALUES (@Nom, @Login, @MotDePasseHash, @RoleTexte, @Actif, @DoitChangerMotDePasse)
            RETURNING id;";

        using var connexionBaseDeDonnees = _fabriqueConnexionsBaseDeDonnees.CreerOuverte();
        using var transactionBaseDeDonnees = connexionBaseDeDonnees.BeginTransaction();
        try
        {
            var identifiantUtilisateurCree = connexionBaseDeDonnees.ExecuteScalar<int>(requeteAjoutUtilisateur, new
            {
                utilisateurAAjouter.Nom,
                Login = utilisateurAAjouter.Login.Trim(),
                utilisateurAAjouter.MotDePasseHash,
                RoleTexte = utilisateurAAjouter.Role.ToString(),
                utilisateurAAjouter.Actif,
                utilisateurAAjouter.DoitChangerMotDePasse
            }, transactionBaseDeDonnees);
            transactionBaseDeDonnees.Commit();
            return identifiantUtilisateurCree;
        }
        catch (PostgresException exceptionPostgreSql) when (exceptionPostgreSql.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            transactionBaseDeDonnees.Rollback();
            throw new LoginDejaPrisException(utilisateurAAjouter.Login, exceptionPostgreSql);
        }
    }

    public IReadOnlyList<UtilisateurListeItem> ObtenirTous()
    {
        const string requeteListeUtilisateurs = "SELECT id, nom, login, role, actif, doit_changer_mot_de_passe AS \"DoitChangerMotDePasse\", cree_le AS \"CreeLe\" FROM utilisateur ORDER BY actif DESC, nom, id;";
        using var connexionBaseDeDonnees = _fabriqueConnexionsBaseDeDonnees.CreerOuverte();
        return connexionBaseDeDonnees.Query<UtilisateurListeItem>(requeteListeUtilisateurs).ToList();
    }

    public Utilisateur? ObtenirParId(int identifiantUtilisateur)
    {
        const string requeteUtilisateurParIdentifiant = "SELECT id, nom, login, '' AS mot_de_passe_hash, role, actif, doit_changer_mot_de_passe, cree_le FROM utilisateur WHERE id=@id;";
        using var connexionBaseDeDonnees = _fabriqueConnexionsBaseDeDonnees.CreerOuverte();
        return connexionBaseDeDonnees.QuerySingleOrDefault<Utilisateur>(requeteUtilisateurParIdentifiant, new { id = identifiantUtilisateur });
    }

    public int CompterAdminsActifs()
    {
        using var connexionBaseDeDonnees = _fabriqueConnexionsBaseDeDonnees.CreerOuverte();
        return connexionBaseDeDonnees.ExecuteScalar<int>("SELECT COUNT(*) FROM utilisateur WHERE actif AND role='Admin';");
    }

    public bool LoginExiste(string identifiantConnexion, int? identifiantUtilisateurAExclure = null)
    {
        using var connexionBaseDeDonnees = _fabriqueConnexionsBaseDeDonnees.CreerOuverte();
        return connexionBaseDeDonnees.ExecuteScalar<bool>("SELECT EXISTS(SELECT 1 FROM utilisateur WHERE LOWER(login)=LOWER(CAST(@login AS text)) AND (CAST(@saufId AS integer) IS NULL OR id<>CAST(@saufId AS integer)));", new { login = identifiantConnexion.Trim(), saufId = identifiantUtilisateurAExclure });
    }

    public ResultatChangementAdmin Modifier(UtilisateurListeItem utilisateurAModifier, int identifiantUtilisateurCourant)
    {
        using var connexionBaseDeDonnees = _fabriqueConnexionsBaseDeDonnees.CreerOuverte();
        using var transactionBaseDeDonnees = connexionBaseDeDonnees.BeginTransaction();
        connexionBaseDeDonnees.Execute("SELECT pg_advisory_xact_lock(771204, 1);", transaction: transactionBaseDeDonnees); // Sérialise les changements qui pourraient retirer le dernier administrateur.
        var etatActuelCompte = connexionBaseDeDonnees.QuerySingleOrDefault<EtatCompte>("SELECT role AS \"Role\", actif AS \"Actif\" FROM utilisateur WHERE id=@id FOR UPDATE;", new { utilisateurAModifier.Id }, transactionBaseDeDonnees);
        if (etatActuelCompte is null) { transactionBaseDeDonnees.Commit(); return ResultatChangementAdmin.NonTrouve; }
        if ((utilisateurAModifier.Role != RoleUtilisateur.Admin || !utilisateurAModifier.Actif) && etatActuelCompte.Role == nameof(RoleUtilisateur.Admin) && etatActuelCompte.Actif && connexionBaseDeDonnees.ExecuteScalar<int>("SELECT COUNT(*) FROM utilisateur WHERE role='Admin' AND actif;", transaction: transactionBaseDeDonnees) <= 1)
        { transactionBaseDeDonnees.Commit(); return ResultatChangementAdmin.DernierAdmin; }
        try
        {
            connexionBaseDeDonnees.Execute("UPDATE utilisateur SET nom=@Nom, login=@Login, role=@Role, actif=@Actif WHERE id=@Id;", new { utilisateurAModifier.Nom, Login=utilisateurAModifier.Login.Trim(), Role=utilisateurAModifier.Role.ToString(), utilisateurAModifier.Actif, utilisateurAModifier.Id }, transactionBaseDeDonnees);
            transactionBaseDeDonnees.Commit(); return ResultatChangementAdmin.Ok;
        }
        catch (PostgresException exceptionPostgreSql) when (exceptionPostgreSql.SqlState == PostgresErrorCodes.UniqueViolation) { transactionBaseDeDonnees.Rollback(); throw new LoginDejaPrisException(utilisateurAModifier.Login, exceptionPostgreSql); }
    }

    public ResultatChangementAdmin ChangerEtat(int identifiantUtilisateur, bool compteActif, int identifiantUtilisateurCourant)
    {
        using var connexionBaseDeDonnees = _fabriqueConnexionsBaseDeDonnees.CreerOuverte();
        using var transactionBaseDeDonnees = connexionBaseDeDonnees.BeginTransaction();
        connexionBaseDeDonnees.Execute("SELECT pg_advisory_xact_lock(771204, 1);", transaction: transactionBaseDeDonnees); // Sérialise les changements qui pourraient retirer le dernier administrateur.
        var etatActuelCompte = connexionBaseDeDonnees.QuerySingleOrDefault<EtatCompte>("SELECT role AS \"Role\", actif AS \"Actif\" FROM utilisateur WHERE id=@id FOR UPDATE;", new { id = identifiantUtilisateur }, transactionBaseDeDonnees);
        if (etatActuelCompte is null) { transactionBaseDeDonnees.Commit(); return ResultatChangementAdmin.NonTrouve; }
        if (!compteActif && etatActuelCompte.Role == nameof(RoleUtilisateur.Admin) && etatActuelCompte.Actif && connexionBaseDeDonnees.ExecuteScalar<int>("SELECT COUNT(*) FROM utilisateur WHERE role='Admin' AND actif;", transaction: transactionBaseDeDonnees) <= 1)
        { transactionBaseDeDonnees.Commit(); return ResultatChangementAdmin.DernierAdmin; }
        connexionBaseDeDonnees.Execute("UPDATE utilisateur SET actif=@actif WHERE id=@id;", new { id = identifiantUtilisateur, actif = compteActif }, transactionBaseDeDonnees);
        transactionBaseDeDonnees.Commit(); return ResultatChangementAdmin.Ok;
    }

    public void ReinitialiserMotDePasse(int identifiantUtilisateur, string empreinteMotDePasse) => MettreAJourMotDePasse(identifiantUtilisateur, empreinteMotDePasse, true);
}
