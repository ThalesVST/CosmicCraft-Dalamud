namespace SamplePlugin;

// TerritoryType row IDs from the game's TerritoryType / PlaceName sheets.
internal static class CosmicTerritories
{
    internal static bool Contains(uint territoryId) => territoryId is
        1237 or // Sinus Ardorum
        1291 or // Phaenna
        1310 or // Oizys
        1319;   // Auxesia
}
