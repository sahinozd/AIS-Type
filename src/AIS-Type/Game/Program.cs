namespace AisType;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Contains("--self-test"))
        {
            SelfTest.Run();
            return;
        }
        if (args.Contains("--make-icon"))
        {
            IconGenerator.Run(Directory.GetCurrentDirectory());
            return;
        }
        if (args.Contains("--make-android-assets"))
        {
            // Optional folder after the flag, otherwise the Android project's Resources folder seen from the repository root
            string? target = args.SkipWhile(a => a != "--make-android-assets").Skip(1).FirstOrDefault();
            IconGenerator.RunAndroid(Path.GetFullPath(target ?? Path.Combine("src", "AIS-Type.Android", "Resources")));
            return;
        }

        if (args.Contains("--make-play-logo"))
        {
            // Optional file after the flag, otherwise the Play artwork folder seen from the repository root
            string? target = args.SkipWhile(a => a != "--make-play-logo").Skip(1).FirstOrDefault();
            IconGenerator.RunPlayLogo(Path.GetFullPath(target ?? Path.Combine("Artwork", "Store", "GooglePlay", "pc-logo-600x400.png")));
            return;
        }

        using var game = new AisGame(args.Contains("--smoke-test"), args.Contains("--ending"), args.Contains("--finale"), args.Contains("--bosses"));
        game.Run();
    }
}
