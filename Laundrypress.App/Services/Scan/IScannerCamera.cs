using System.Windows.Media.Imaging;

namespace Laundrypress.App.Services.Scan;

public interface IScannerCamera
{
    event Action<BitmapSource>? ImageDisponible;
    event Action<string>? ChargeDetectee;
    event Action<string>? ErreurDetectee;
    Task<IReadOnlyList<int>> EnumererAsync(CancellationToken annulation = default);
    Task DemarrerAsync(int index, CancellationToken annulation = default);
    Task ArreterAsync();
}
