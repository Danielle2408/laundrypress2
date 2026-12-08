using System; 
using System.Collections.Generic; 
using Laundrypress.App.Models; // Donne accès aux types de comptes et aux résultats.

namespace Laundrypress.App.Data;

public interface IUtilisateurRepository // ABSTRACTION : expose les opérations du dépôt utilisateur.
{
    IReadOnlyList<UtilisateurListeItem> ObtenirTous() => throw new NotSupportedException(); // Récupère la liste des comptes sous forme de liste en lecture seule.

    Utilisateur? ObtenirParId(int identifiantUtilisateur) => throw new NotSupportedException(); // Recherche un compte par son identifiant numérique et renvoie null s'il est introuvable.

    int CompterAdminsActifs() => throw new NotSupportedException(); // Compte les comptes administrateurs actifs.

    bool LoginExiste(string identifiantConnexion, int? identifiantUtilisateurAExclure = null) => throw new NotSupportedException(); // Vérifie si l'identifiant de connexion est déjà utilisé, avec la possibilité d'ignorer un compte.

    ResultatChangementAdmin Modifier(UtilisateurListeItem utilisateurAModifier, int identifiantUtilisateurCourant) => throw new NotSupportedException(); // Modifie un compte et indique si la protection du dernier administrateur bloque l'opération.

    ResultatChangementAdmin ChangerEtat(int identifiantUtilisateur, bool compteActif, int identifiantUtilisateurCourant) => throw new NotSupportedException(); // Active ou désactive un compte en tenant compte de la protection du dernier administrateur.

    void ReinitialiserMotDePasse(int identifiantUtilisateur, string empreinteMotDePasse) =>
        MettreAJourMotDePasse(identifiantUtilisateur, empreinteMotDePasse, true); // Enregistre l'empreinte et oblige l'employé à changer son mot de passe.

    Utilisateur? ObtenirParLogin(string identifiantConnexion); // Recherche le compte par son identifiant de connexion, en ignorant la casse et les espaces aux extrémités.

    void MettreAJourMotDePasse(int identifiantUtilisateur, string nouvelleEmpreinteMotDePasse, bool changementMotDePasseObligatoire); // Enregistre l'empreinte et indique si un changement est obligatoire.

    int Ajouter(Utilisateur utilisateurAAjouter); // Crée un compte et renvoie l'identifiant généré en base.
}