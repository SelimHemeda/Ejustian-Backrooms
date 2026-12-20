// Holds values that must survive a scene change (stamina and total time between levels).
public static class GameSession
{
    public static float CarriedStamina = -1f;   // -1 means "start with full stamina"
    public static float TotalTime = 0f;         // seconds played across all finished levels

    public static void Reset()
    {
        CarriedStamina = -1f;
        TotalTime = 0f;
    }
}