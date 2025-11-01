namespace Nukebox.Games.Analytics.Core
{
    public static class AnalyticsEventNames
    {
        //Firebase Events
        public const string LevelUp = "LevelUp";
        public const string Unlock = "Unlock";
        public const string TaskComplete = "TaskComplete";
        public const string Upgrade = "Upgrade";
        public const string AdWatch = "ad_watch";
        public const string Mandir = "Mandir"; 
        public const string IdleCollection = "Idle_collection";
        public const string UIPopup = "UIPopup";
        public const string Aarti = "aarti";
        public const string Div_levelup = "Div_levelup";
        public const string Language = "Language";
        public const string UnitsUnlocked = "UnitsUnlocked";
        public const string TasksCompleted = "TasksCompleted";
        public const string N_item_purchase = "n_item_purchase";
        public const string n_iap = "n_iap";
        public const string RathUpgrade = "rath_upgrade";
        public const string RathCycles = "rath_cycles";
        public const string RathEndFTUEPopup = "rath_ftue_15_event_end_popup";
        public const string UiButtonClick = "ui_button_click";
        public const string PandalClick = "pandal_tap";
        public const string AstrologerVisit = "astro_visit";
        public const string PoojaStart = "pooja_start";
        public const string PoojaSkip = "pooja_skip";
        public const string PoojaEnd = "pooja_end";
        public const string LoginSuccess = "login_success";

        //SINGULAR Events
        public const string SngFTUEComplete = "ftue_complete";
        public const string SngDivinityIncreased = "div_level_{x}";
        public const string SngGameComplete = "game_complete";
        public const string SngAdWatch = "ad_watch";
        public const string Dakshina = "Dakshina";
        public const string FacilityUnlocked= "FacilityUnlocked";

        public static string GetFacilityName(FacilityTypes facilityTypes, int variantNumber)
        {
            switch (facilityTypes)
            {
                case FacilityTypes.SHOELOCKER:
                    if (variantNumber == 1)
                    {
                        return "ShoeA";
                    }
                    else if (variantNumber == 2)
                    {
                        return "ShoeB";
                    }
                    else
                    {
                        return "ShoeC";
                    }
                case FacilityTypes.WASHAREA:
                    return FacilityTypes.WASHAREA.ToString();
                case FacilityTypes.PRASADCOUNTER:
                    if (variantNumber == 1)
                    {
                        return "PrasadA";
                    }
                    else if (variantNumber == 2)
                    {
                        return "PrasadB";
                    }
                    else
                    {
                        return "PrasadC";
                    }
                case FacilityTypes.FLOWERSHOP:
                    if (variantNumber == 1)
                    {
                        return "FlowerA";
                    }
                    else if (variantNumber == 2)
                    {
                        return "FlowerB";
                    }
                    else
                    {
                        return "FlowerC";
                    }
                case FacilityTypes.BHOJANALAYA:
                    return FacilityTypes.BHOJANALAYA.ToString();
            }

            return "";
        }
    }
}
