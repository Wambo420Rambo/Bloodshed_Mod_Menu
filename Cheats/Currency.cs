using com8com1.SCFPS;

namespace mod_menu
{
    internal enum Offering { Revives, Rerolls, Aways, Holds, Tickets, SuperTickets, Coins }

    /// <summary>The Economy chapter's offerings: the save's own currencies, one row or all at once.</summary>
    public partial class ModMenuBehaviour
    {
        private static string OfferingDe(Offering o) => o switch
        {
            Offering.Revives => "Wiederbelebungen",
            Offering.Rerolls => "Neuwürfe",
            Offering.Aways => "Verbannungen",
            Offering.Holds => "Halten",
            Offering.Tickets => "Tickets",
            Offering.SuperTickets => "Super-Tickets",
            _ => "Münzen",
        };

        private PersistentData GetPersistentData()
        {
            var pd = FindObjectOfType<PersistentData>();
            if (pd == null) Plugin.Log.LogWarning("PersistentData not found.");
            return pd;
        }

        private void AddGifts()
        {
            var pd = GetPersistentData();
            if (pd == null) return;
            foreach (Offering offering in System.Enum.GetValues(typeof(Offering))) Add(pd, offering);
            Plugin.Log.LogInfo("All offerings added.");
            if (Cfg.SaveAfterGift) ForceSave();
            Done("All offerings given", "Alle Opfergaben gegeben");
        }

        private void Give(Offering offering)
        {
            var pd = GetPersistentData();
            if (pd == null) return;
            var amount = Add(pd, offering);
            if (Cfg.SaveAfterGift) ForceSave();
            Done($"+{amount:N0} {offering}", $"+{amount:N0} {OfferingDe(offering)}");
        }

        private static int Add(PersistentData pd, Offering offering)
        {
            switch (offering)
            {
                case Offering.Revives: pd.currentRevives += Cfg.GiftRevives; return Cfg.GiftRevives;
                case Offering.Rerolls: pd.currentReRolls += Cfg.GiftRerolls; return Cfg.GiftRerolls;
                case Offering.Aways: pd.currentAways += Cfg.GiftAways; return Cfg.GiftAways;
                case Offering.Holds: pd.currentHolds += Cfg.GiftHolds; return Cfg.GiftHolds;
                case Offering.Tickets: pd.currentTickets += Cfg.GiftTickets; return Cfg.GiftTickets;
                case Offering.SuperTickets: pd.currentSuperTickets += Cfg.GiftSuperTickets; return Cfg.GiftSuperTickets;
                default: pd.currentMoney += Cfg.GiftCoins; return Cfg.GiftCoins;
            }
        }
    }
}
