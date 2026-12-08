using Laundrypress.App.Data;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.Tests;

public class UtilisateurServiceTests
{
    private sealed class Contexte(Utilisateur? u) : IContexteUtilisateur { public Utilisateur? UtilisateurCourant { get; }=u; }
    private sealed class Depot : IUtilisateurRepository
    {
        public List<Utilisateur> Items {get;}=[];
        public Utilisateur? ObtenirParLogin(string login)=>Items.FirstOrDefault(x=>x.Login.Equals(login,StringComparison.OrdinalIgnoreCase));
        public void MettreAJourMotDePasse(int id,string hash,bool doitChanger) { var u=Items.Single(x=>x.Id==id);u.MotDePasseHash=hash;u.DoitChangerMotDePasse=doitChanger; }
        public int Ajouter(Utilisateur u) { if(LoginExiste(u.Login))throw new LoginDejaPrisException(u.Login);u.Id=Items.Count+1;Items.Add(u);return u.Id; }
        public IReadOnlyList<UtilisateurListeItem> ObtenirTous()=>Items.Select(x=>new UtilisateurListeItem{Id=x.Id,Nom=x.Nom,Login=x.Login,Role=x.Role,Actif=x.Actif,DoitChangerMotDePasse=x.DoitChangerMotDePasse,CreeLe=x.CreeLe}).ToList();
        public Utilisateur? ObtenirParId(int id)=>Items.FirstOrDefault(x=>x.Id==id);
        public int CompterAdminsActifs()=>Items.Count(x=>x.Actif&&x.Role==RoleUtilisateur.Admin);
        public bool LoginExiste(string login,int? saufId=null)=>Items.Any(x=>x.Id!=saufId&&x.Login.Equals(login,StringComparison.OrdinalIgnoreCase));
        public ResultatChangementAdmin Modifier(UtilisateurListeItem item,int courantId) { var u=ObtenirParId(item.Id)!;u.Nom=item.Nom;u.Login=item.Login;u.Role=item.Role;u.Actif=item.Actif;return ResultatChangementAdmin.Ok; }
        public ResultatChangementAdmin ChangerEtat(int id,bool actif,int courantId) { var u=ObtenirParId(id);if(u is null)return ResultatChangementAdmin.NonTrouve;u.Actif=actif;return ResultatChangementAdmin.Ok; }
        public void ReinitialiserMotDePasse(int id,string hash)=>MettreAJourMotDePasse(id,hash,true);
    }

    [Fact]
    public async Task CreerAsync_NormaliseIdentifiantEtNeExposePasLeHashDansLaListe()
    {
        var courant=new Utilisateur{Id=9,Login="root",Role=RoleUtilisateur.Admin,Actif=true};var depot=new Depot();var service=new UtilisateurService(depot,new Contexte(courant),()=>true);
        var r=await service.CreerAsync("Jean Fotso"," JFotso ",RoleUtilisateur.Caissier,"Abcd1234");
        Assert.True(r.Succes);Assert.Equal("jfotso",depot.Items[0].Login);Assert.True(depot.Items[0].Actif);Assert.True(depot.Items[0].DoitChangerMotDePasse);
        Assert.NotEqual("Abcd1234",depot.Items[0].MotDePasseHash);Assert.True(Laundrypress.App.Helpers.MotDePasseHelper.Verifier("Abcd1234",depot.Items[0].MotDePasseHash));
        Assert.DoesNotContain("MotDePasseHash",string.Join(',',typeof(UtilisateurListeItem).GetProperties().Select(x=>x.Name)));
    }

    [Fact]
    public async Task CreerAsync_RefuseAccesIdentifiantDupliqueEtMotDePasseFaible()
    {
        var admin=new Utilisateur{Id=1,Login="root",Role=RoleUtilisateur.Admin,Actif=true};var depot=new Depot();depot.Items.Add(new Utilisateur{Id=2,Nom="Autre",Login="jfotso",Actif=true});var service=new UtilisateurService(depot,new Contexte(admin),()=>true);
        Assert.Contains("Login",(await service.CreerAsync("Jean Fotso","JFotso",RoleUtilisateur.Operateur,"Abcd1234")).ErreursChamps!.Keys);
        Assert.Contains("MotDePasse",(await service.CreerAsync("Jean Fotso","nouveau",RoleUtilisateur.Operateur,"faible")).ErreursChamps!.Keys);
        var refuse=new UtilisateurService(depot,new Contexte(admin),()=>false);Assert.Equal("Accès refusé",(await refuse.CreerAsync("Jean Fotso","nouveau",RoleUtilisateur.Operateur,"Abcd1234")).Message);
    }
}
