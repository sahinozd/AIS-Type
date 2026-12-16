using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AisType;

// Opens the game's PNG files through TitleContainer, so the same code reads them from the
// folder next to the executable on Windows and from the APK's assets on Android.
internal static class ContentFiles
{
    public static Texture2D LoadTexture(GraphicsDevice device, string folder, string file)
    {
        using Stream stream = Open(folder, file);
        return Texture2D.FromStream(device, stream);
    }

    public static Texture2D? TryLoadTexture(GraphicsDevice device, string folder, string file)
    {
        try { return LoadTexture(device, folder, file); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    // Android asset streams cannot seek, so the bytes are copied into memory first
    private static Stream Open(string folder, string file)
    {
        using Stream source = TitleContainer.OpenStream($"Content/{folder}/{file}");
        var copy = new MemoryStream();
        source.CopyTo(copy);
        copy.Position = 0;
        return copy;
    }
}
