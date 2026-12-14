using Microsoft.Xna.Framework;

namespace AisType;

internal sealed record Level(
    string Name, string Resource, string Boss, string Brief, string Role,
    Color Sky, Color Haze, Color Accent, int Pattern);

internal static class Levels
{
    public static readonly Level[] All =
    [
        new("THE LAST SERVER ROOM", "LOGIC APPS", "THE ORCHESTRATOR",
            "ESCAPE THE BIZTALK SERVER ROOM", "WORKFLOWS CONNECT SYSTEMS",
            new(13, 23, 50), new(37, 68, 96), new(92, 224, 225), 0),
        new("THE BROKEN GATEWAY", "API MANAGEMENT", "POLICY CRUSHER",
            "BREAK THROUGH THE LOCKED GATEWAY", "APIS SECURED AND PUBLISHED",
            new(25, 22, 59), new(74, 44, 107), new(180, 143, 255), 1),
        new("THE MESSAGE GRAVEYARD", "SERVICE BUS", "THE DEAD LETTER",
            "CLEAR THE POISONED MESSAGE QUEUES", "RELIABLE MESSAGE DELIVERY",
            new(15, 36, 55), new(29, 83, 91), new(101, 238, 181), 2),
        new("THE CODE STORM", "AZURE FUNCTIONS", "NULL REFERENCE",
            "SURVIVE THE SERVERLESS STORM", "EVENT DRIVEN CODE ONLINE",
            new(35, 29, 48), new(103, 58, 68), new(255, 190, 96), 3),
        new("THE EVENT HORIZON", "EVENT GRID", "THE DISPATCHER",
            "RESTORE THE SHATTERED SIGNAL", "EVENTS ROUTED TO SUBSCRIBERS",
            new(20, 27, 62), new(55, 62, 126), new(134, 174, 255), 4),
        new("THE TELEMETRY RIFT", "EVENT HUBS", "THE STREAM EATER",
            "FLY AGAINST THE DATA STREAM", "EVENT STREAMS INGESTED",
            new(13, 35, 62), new(23, 87, 118), new(80, 207, 255), 5),
        new("THE ARCHIVE DEPTHS", "BLOB STORAGE", "THE HOARDER",
            "RECOVER THE STOLEN PAYLOADS", "PAYLOADS STORED IN BLOBS",
            new(35, 28, 54), new(91, 52, 97), new(246, 147, 209), 6),
        new("THE PIPELINE FOUNDRY", "DATA FACTORY", "THE PIPELINE HYDRA",
            "REFORGE THE BROKEN DATA PIPELINES", "DATA PIPELINES FLOWING",
            new(14, 38, 36), new(31, 92, 74), new(126, 255, 168), 7),
        new("THE FINAL AGREEMENT", "INTEGRATION ACCOUNT", "THE LEGACY KING",
            "FREE THE LAST B2B ARTIFACTS", "B2B ARTIFACTS READY",
            new(36, 21, 43), new(113, 42, 63), new(255, 128, 132), 8),
        new("THE OBSERVABILITY NEXUS", "OPEN TERRORMETRY", "OPEN TERRORMETRY",
            "DESTROY THE ENTITY THAT TRACED IT ALL", "ALL TRACES PURGED",
            new(30, 22, 36), new(96, 62, 46), new(255, 198, 96), 9)
    ];

    // The last mission is the Observability Nexus. Open Terrormetry is not a resource to
    // rescue but the end boss itself: it is destroyed, never added to the platform.
    public static int FinaleIndex => All.Length - 1;

    public static bool IsFinale(int level) => level == FinaleIndex;

    // Every mission but the finale rescues one resource into the integration platform
    public static int RescueCount => All.Length - 1;
}
