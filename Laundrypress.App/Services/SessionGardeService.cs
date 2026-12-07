using System.Windows.Threading;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.App.Services;

/// <summary>Surveille le compte courant sans bloquer le thread de l'interface.</summary>
public sealed class SessionGardeService : IDisposable
{
    private readonly IUtilisateurRepository _repository;
    private readonly IContexteUtilisateur _contexte;
    private readonly Action<string> _deconnecter;
    private readonly DispatcherTimer _timer;
    private bool _verificationEnCours;
    public SessionGardeService(IUtilisateurRepository repository, IContexteUtilisateur contexte, Action<string> deconnecter, Dispatcher dispatcher)
    {
        _repository=repository; _contexte=contexte; _deconnecter=deconnecter;
        _timer=new DispatcherTimer(TimeSpan.FromSeconds(60),DispatcherPriority.Background,OnTick,dispatcher);
    }
    public void Demarrer()=>_timer.Start();
    private async void OnTick(object? sender,EventArgs e)
    {
        if(_verificationEnCours) return;
        var session=_contexte.UtilisateurCourant;
        if(session is null) return;
        _verificationEnCours=true;
        try
        {
            Utilisateur? baseUser=null; var ok=true;
            try { baseUser=await Task.Run(()=>_repository.ObtenirParId(session.Id)); }
            catch(Exception ex) { ok=false; Journal.Erreur("Vérification périodique du compte impossible",ex); }
            var decision=GardeSession.Evaluer(session,baseUser,ok);
            if(decision.Type==TypeDecisionGarde.Deconnecter) { MessageService.Info("Votre compte a été désactivé. Vous allez être déconnecté."); _deconnecter(decision.Message!); }
            else if(decision.Type==TypeDecisionGarde.MettreAJour && baseUser is not null)
            {
                baseUser.MotDePasseHash=session.MotDePasseHash;
                baseUser.DoitChangerMotDePasse=session.DoitChangerMotDePasse;
                Session.Ouvrir(baseUser);
                NotificationService.Info(decision.Message!);
                if(!AuthService.PeutAcceder(baseUser.Role,NavigationService.EcranCourant)) NavigationService.Naviguer(Ecrans.Dashboard);
            }
        }
        finally { _verificationEnCours=false; }
    }
    public void Dispose()=>_timer.Stop();
}
