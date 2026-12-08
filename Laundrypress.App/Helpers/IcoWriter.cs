using System.Buffers.Binary;

namespace Laundrypress.App.Helpers;

/// <summary>Assemble un fichier ICO à partir d'images PNG déjà rendues.</summary>
public static class IcoWriter
{
    public static byte[] Ecrire(IReadOnlyList<(int Taille, byte[] Png)> images)
    {
        ArgumentNullException.ThrowIfNull(images);
        if (images.Count is < 1 or > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(images));
        if (images.Any(i => i.Taille is < 1 or > 256 || i.Png is null || i.Png.Length < 8 || !AUnEntetePng(i.Png)))
            throw new ArgumentException("Chaque image doit être un PNG valide et mesurer entre 1 et 256 pixels.", nameof(images));

        var enteteTaille = 6 + 16 * images.Count;
        var tailleTotale = checked(enteteTaille + images.Sum(i => i.Png.Length));
        var resultat = new byte[tailleTotale];
        BinaryPrimitives.WriteUInt16LittleEndian(resultat.AsSpan(0, 2), 0);
        BinaryPrimitives.WriteUInt16LittleEndian(resultat.AsSpan(2, 2), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(resultat.AsSpan(4, 2), (ushort)images.Count);

        var offset = enteteTaille;
        for (var index = 0; index < images.Count; index++)
        {
            var (taille, png) = images[index];
            var position = 6 + index * 16;
            resultat[position] = taille == 256 ? (byte)0 : (byte)taille;
            resultat[position + 1] = taille == 256 ? (byte)0 : (byte)taille;
            resultat[position + 2] = 0;
            resultat[position + 3] = 0;
            BinaryPrimitives.WriteUInt16LittleEndian(resultat.AsSpan(position + 4, 2), 1);
            BinaryPrimitives.WriteUInt16LittleEndian(resultat.AsSpan(position + 6, 2), 32);
            BinaryPrimitives.WriteUInt32LittleEndian(resultat.AsSpan(position + 8, 4), (uint)png.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(resultat.AsSpan(position + 12, 4), (uint)offset);
            png.CopyTo(resultat, offset);
            offset += png.Length;
        }
        return resultat;
    }

    private static bool AUnEntetePng(byte[] png) => png.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
}
