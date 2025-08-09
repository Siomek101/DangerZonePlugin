using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Translations;
using CounterStrikeSharp.API.Modules.Entities.Constants;
using CS2MenuManager.API.Class;
using CS2MenuManager.API.Enum;
using CS2MenuManager.API.Menu;

namespace DangerZonePlugin
{
    public partial class DangerZone : BasePlugin
    {

        /// <summary>
        /// Menus
        /// </summary>
        WasdMenu startPerkMenu, tabletMenu, droneMenu, buyMenu;
        /// <summary>
        /// Creates the menus, this should be called in the OnLoad method.
        /// </summary>
        public void CreateMenus()
        {
            // Start perk menu
            startPerkMenu = new("Startowy bonus", this);
            startPerkMenu.AddItem("Exojump", StartPerkSelect);
            startPerkMenu.AddItem("Spadochron", StartPerkSelect);
            startPerkMenu.AddItem("Kamizelka + Hełm", StartPerkSelect);
            startPerkMenu.AddItem("Zastrzyk", StartPerkSelect);
            startPerkMenu.AddItem("Zeus", StartPerkSelect);
            startPerkMenu.AddItem("Premia za eksploracje", StartPerkSelect);

            // Tablet menu
            tabletMenu = new("Tablet", this);
            tabletMenu.AddItem("Dron", MainMenuSelect);
            tabletMenu.AddItem("Sklep", MainMenuSelect);

            // Tablet menu > Drone
            droneMenu = new("Dron", this);
            droneMenu.PrevMenu = tabletMenu;
            droneMenu.AddItem("HP: 0", DisableOption.None);

            // Tablet menu > Buy menu   
            buyMenu = new("Sklep", this);
            buyMenu.PrevMenu = tabletMenu;
            buyMenu.AddItem("[$2100] Pakiet mobilności", BuyMenuSelect);
            buyMenu.AddItem("[$1900] Dron", BuyMenuSelect);
            buyMenu.AddItem("[$1000] Kamizelka + Hełm", BuyMenuSelect);
            buyMenu.AddItem("[$500 ] Zastrzyk", BuyMenuSelect);
            buyMenu.AddItem("[$300 ] Zeus", BuyMenuSelect);

        }


        /// <summary>
        /// Buy menu select action, this is called when the player selects an item in the buy menu.
        /// </summary>
        /// <param name="controller">Set by MenuManager</param>
        /// <param name="option">Set by MenuManager</param>
        private void BuyMenuSelect(CCSPlayerController controller, ItemOption option)
        {
            // Dont close the menu after selecting an item
            option.PostSelectAction = PostSelectAction.Nothing;

            // Find the player and check if they are valid
            var dzPlayer = DZPlayer.FindByPlayerController(controller, [.. players]);
            if (!dzPlayer.IsValid) return;
            // Get their item services
            CCSPlayer_ItemServices services = new CCSPlayer_ItemServices(controller.PlayerPawn.Value!.ItemServices!.Handle);
            if (services == null) return;

            // Find the item in the buy menu, check if they have enough money and add the item to their inventory
            switch (option.Text["[$xxxx] ".Length..])
            {
                case "Pakiet mobilności":

                    if (controller.InGameMoneyServices == null || controller.InGameMoneyServices?.Account < 2100) break;
                    
                    controller.InGameMoneyServices!.Account -= 2100;
                    Utilities.SetStateChanged(controller, "CCSPlayerController", "m_pInGameMoneyServices");
                    UpdPlayerMoney(dzPlayer, controller.InGameMoneyServices.Account);
                    controller.GiveNamedItem(CsItem.Flashbang);
                    controller.GiveNamedItem(CsItem.Flashbang);
                    dzPlayer.Items |= DZPlayer.DZItems.ExoJump | DZPlayer.DZItems.Parachute;
                    controller.PrintToChat("Zakupiono pakiet mobilności!");
                    return;
                case "Dron":
                    if (controller.InGameMoneyServices == null || controller.InGameMoneyServices?.Account < 1900) break;
                    controller.InGameMoneyServices!.Account -= 1900;
                    Utilities.SetStateChanged(controller, "CCSPlayerController", "m_pInGameMoneyServices");
                    UpdPlayerMoney(dzPlayer, controller.InGameMoneyServices.Account);

                    dzPlayer.droneHealth = 100;
                    dzPlayer.Items |= DZPlayer.DZItems.Drone;

                    controller.PrintToChat("Zakupiono drona!");
                    return;
                case "Kamizelka + Hełm":
                    if (controller.InGameMoneyServices == null || controller.InGameMoneyServices?.Account < 1000) break;
                    controller.InGameMoneyServices!.Account -= 1000;
                    Utilities.SetStateChanged(controller, "CCSPlayerController", "m_pInGameMoneyServices");
                    UpdPlayerMoney(dzPlayer, controller.InGameMoneyServices.Account);


                    controller.PlayerPawn.Value.ArmorValue = 100;
                    services.HasHelmet = true;
                    Utilities.SetStateChanged(controller.PlayerPawn.Value, "CCSPlayerPawn", "m_ArmorValue");
                    Utilities.SetStateChanged(controller.PlayerPawn.Value, "CBasePlayerPawn", "m_pItemServices");

                    controller.PrintToChat("Zakupiono kamizelkę i hełm!");
                    return;
                case "Zastrzyk":
                    if (controller.InGameMoneyServices == null || controller.InGameMoneyServices?.Account < 500) break;
                    controller.InGameMoneyServices!.Account -= 500;
                    Utilities.SetStateChanged(controller, "CCSPlayerController", "m_pInGameMoneyServices");
                    UpdPlayerMoney(dzPlayer, controller.InGameMoneyServices.Account);

                    controller.GiveNamedItem(CsItem.Healthshot);

                    controller.PrintToChat("Zakupiono zastrzyk!");
                    return;
                case "Zeus":
                    if (controller.InGameMoneyServices == null || controller.InGameMoneyServices?.Account < 300) break;
                    controller.InGameMoneyServices!.Account -= 300;
                    Utilities.SetStateChanged(controller, "CCSPlayerController", "m_pInGameMoneyServices");
                    UpdPlayerMoney(dzPlayer, controller.InGameMoneyServices.Account);

                    controller.GiveNamedItem(CsItem.Healthshot);

                    controller.PrintToChat("Zakupiono Zeusa!");
                    return;

            }
            controller.PrintToChat("Nie masz wystarczająco pieniędzy!");
        }

        /// <summary>
        /// Used when the player selects an item in the main menu of the tablet.
        /// </summary>
        /// <param name="controller">Set by MenuManager</param>
        /// <param name="option">Set by MenuManager</param>
        private void MainMenuSelect(CCSPlayerController controller, ItemOption option)
        {
            var dzPlayer = DZPlayer.FindByPlayerController(controller, [.. players]);
            switch (option.Text)
            {
                case "Dron":
                    if(dzPlayer.Items.HasFlag(DZPlayer.DZItems.Drone)) droneMenu.Display(controller, 600);
                    else controller.PrintToChat("Nie masz kupionego drona!");

                    break;
                case "Sklep":
                    buyMenu.Display(controller, 300);
                    break;

            }
        }
        /// <summary>
        /// Sets the perk for the player when they select it in the start perk menu.
        /// </summary>
        /// <param name="plCtrl">Set by MenuManager</param>
        /// <param name="option">Set by MenuManager</param>
        void StartPerkSelect(CCSPlayerController plCtrl, ItemOption option)
        {
            option.PostSelectAction = PostSelectAction.Close;

            // set the perk for the player
            DZPlayer.FindByPlayerController(plCtrl, [.. players]).StartPerk = option.Text switch {
                 "Exojump" => DZPlayer.DZPerks.ExoJump,
                 "Spadochron" => DZPlayer.DZPerks.Parachute,
                 "Kamizelka + Hełm" => DZPlayer.DZPerks.KevlarHelmet,
                 "Zastrzyk" => DZPlayer.DZPerks.MediShot,
                 "Zeus" => DZPlayer.DZPerks.Zeus,
                 "Premia za eksploracje" => DZPlayer.DZPerks.BonusExploreMoney,
                 _ => DZPlayer.DZPerks.None
            };
        }
    }
}
