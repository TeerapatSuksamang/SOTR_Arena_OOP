namespace SOTR
{
    public sealed class BotCombatState : IBotState
    {
        public void Plan(SmartBotTribute bot) => bot.Fight(false);
    }
}
