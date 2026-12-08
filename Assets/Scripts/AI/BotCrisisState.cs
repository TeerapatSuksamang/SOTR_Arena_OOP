namespace SOTR
{
    public sealed class BotCrisisState : IBotState
    {
        private readonly bool berserk;
        public BotCrisisState(bool berserk) { this.berserk=berserk; }
        public void Plan(SmartBotTribute bot)
        {
            if(berserk) bot.Fight(true);
            else bot.Retreat();
        }
    }
}
