using System.Windows.Input;

namespace Laundrypress.App.Helpers;

/// <summary>
/// Commande réutilisable pour le pattern MVVM.
/// Encapsule une action et une condition d'exécution optionnelle.
/// </summary>
public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _peutExecuter;

    /// <summary>
    /// Constructeur avec paramètre objet.
    /// </summary>
    public RelayCommand(Action<object?> execute, Func<object?, bool>? peutExecuter = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _peutExecuter = peutExecuter;
    }

    /// <summary>
    /// Surcharge sans paramètre, plus pratique pour les commandes simples.
    /// </summary>
    public RelayCommand(Action execute, Func<bool>? peutExecuter = null)
        : this(
            _ => execute(),
            peutExecuter is not null ? _ => peutExecuter() : null)
    {
    }

    /// <summary>
    /// Se déclenche quand WPF réévalue les conditions d'exécution des commandes.
    /// </summary>
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) =>
        _peutExecuter is null || _peutExecuter(parameter);

    public void Execute(object? parameter) =>
        _execute(parameter);

    /// <summary>
    /// Force WPF à réévaluer CanExecute pour toutes les commandes.
    /// </summary>
    public void RaiseCanExecuteChanged() =>
        CommandManager.InvalidateRequerySuggested();
}
