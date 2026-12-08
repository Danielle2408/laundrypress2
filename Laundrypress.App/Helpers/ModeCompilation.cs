namespace Laundrypress.App.Helpers;

/// <summary>Expose l'environnement de compilation aux écrans sans dupliquer les directives XAML.</summary>
public static class ModeCompilation
{
    public static bool EstDebug
    {
        get
        {
#if DEBUG
            return true;
#else
            return false;
#endif
        }
    }
}
