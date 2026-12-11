namespace TurboCrash
{
    /// <summary>Datos que sobreviven al cambio de escena (pantalla de resultados).</summary>
    public static class GameSession
    {
        public static int LastScore;
        public static int LastCoins;
        public static int LastCoinsTotal;
        public static int LastKills;
        public static float LastTime;
        public static int LastDamageTaken;
        public static int PerfectDodges;
        public static string LastLevelName = "";
        public static string LastLevelScene = "";
        public static bool LastWasVictory;
    }
}
