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

        using var game = new AisGame(args.Contains("--smoke-test"), args.Contains("--ending"), args.Contains("--finale"), args.Contains("--bosses"));
        game.Run();
    }
}
