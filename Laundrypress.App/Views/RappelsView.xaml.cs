using System.Windows.Controls;
using Laundrypress.App.ViewModels;

namespace Laundrypress.App.Views;

public partial class RappelsView : UserControl
{
    private readonly RappelsViewModel _vm;
    public RappelsView() { InitializeComponent(); DataContext = _vm=new RappelsViewModel(); Loaded+=(_,_)=>_vm.Activer(); Unloaded+=(_,_)=>_vm.Desactiver(); }
}
