public static class GameInputBlocker
{
    private static bool CardsInput = true;

    public static void StopCardInputs()
    {
        CardsInput = false;
    }

    public static void StartCardInputs()
    {
        CardsInput = true;
    }

    public static bool CanControlCards()
    {
        return CardsInput;
    }
}