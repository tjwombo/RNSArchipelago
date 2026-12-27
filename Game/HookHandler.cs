using Reloaded.Hooks.Definitions;
using RnSArchipelago.Connection;
using RnSArchipelago.Utils;
using RNSReloaded.Interfaces;
using RNSReloaded.Interfaces.Structs;

namespace RnSArchipelago.Game
{
    internal unsafe class HookHandler
    {
        private readonly WeakReference<IRNSReloaded> rnsReloadedRef;

        // Archipelago Connection
        internal IHook<ScriptDelegate>? archipelagoWebsocketHook;
        internal IHook<ScriptDelegate>? joinLobbyHook;
        internal IHook<ScriptDelegate>? resetConnHook;
        internal IHook<ScriptDelegate>? reconnectHook;
        internal IHook<ScriptDelegate>? sendClientConnectionHook;
        internal IHook<ScriptDelegate>? sendClientHallwayHook;
        internal IHook<ScriptDelegate>? handleClientDisconnectHook;

        // Message Handler
        internal IHook<ScriptDelegate>? addMessageHook;

        // Class Handler
        internal IHook<ScriptDelegate>? lockClassHook;
        internal IHook<ScriptDelegate>? mouseClassHook;
        internal IHook<ScriptDelegate>? stopColorHook;

        // Route Handler
        internal IHook<ScriptDelegate>? updateBackgroundHook;
        internal IHook<ScriptDelegate>? chooseHallsHook;
        internal IHook<ScriptDelegate>? receiveHallsHook;
        internal IHook<ScriptDelegate>? endHallsHook;
        internal IHook<ScriptDelegate>? stopXSubimgHook;

        // Kingdom Handler
        internal IHook<ScriptDelegate>? fixEndIconsHook;
        internal IHook<ScriptDelegate>? changeStartingKingdomBackgroundScriptHook;
        internal IHook<ScriptDelegate>? updateDeathRouteLength;
        internal IHook<ScriptDelegate>? receiveApRouteItem;

        // Map Handler
        internal IHook<ScriptDelegate>? fixChooseIconsHook;

        // Lobby Settings Handler
        internal IHook<ScriptDelegate>? archipelagoButtonHook;
        internal IHook<ScriptDelegate>? lobbySettingsDisplayStepHook;
        internal IHook<ScriptDelegate>? archipelagoOptionsHook;
        internal IHook<ScriptDelegate>? kingdomAvailablityHook;
        internal IHook<ScriptDelegate>? setNameHook;
        internal IHook<ScriptDelegate>? setDescHook;
        internal IHook<ScriptDelegate>? setPassHook;
        //internal IHook<ScriptDelegate>? setNumHook;
        internal IHook<ScriptDelegate>? archipelagoOptionsReturnHook;
        internal IHook<ScriptDelegate>? lobbyTitleHook;
        internal IHook<ScriptDelegate>? supressLobbySettingsVisuallyHook;

        // Save Handler
        internal IHook<ScriptDelegate>? originalUnlockHook;

        // Location Handler
        internal IHook<ScriptDelegate>? notchCompleteHook;
        internal IHook<ScriptDelegate>? chestOpenHook;
        internal IHook<ScriptDelegate>? chestEndHook;
        internal IHook<ScriptDelegate>? setupItemsHook;
        internal IHook<ScriptDelegate>? enableModHook;
        internal IHook<ScriptDelegate>? itemAmtHook;
        internal IHook<ScriptDelegate>? itemGetHook;
        internal IHook<ScriptDelegate>? itemSetTreasuresphereHook;
        internal IHook<ScriptDelegate>? itemSetShopHook;
        internal IHook<ScriptDelegate>? itemSetTreasuresphereDescriptionHook;
        internal IHook<ScriptDelegate>? itemSetShopDescriptionHook;
        //internal IHook<ScriptDelegate>? itemSetUpgradeDescriptionHook;
        internal IHook<ScriptDelegate>? takeTreasuresphereItemHook;
        internal IHook<ScriptDelegate>? takeShopItemHook;
        internal IHook<ScriptDelegate>? clientTakeShopItemHook;
        internal IHook<ScriptDelegate>? RemoveAPItemTieHook;
        internal IHook<ScriptDelegate>? spawnTreasuresphereOnStartHook;
        internal IHook<ScriptDelegate>? readyCheckHook;
        internal IHook<ScriptDelegate>? restockShopHook;

        // Shop Handler
        internal IHook<ScriptDelegate>? setupShopHook;
        internal IHook<ScriptDelegate>? setupClientShopHook;
        internal IHook<ScriptDelegate>? populateStoreFromHostHook;

        // Online Protocol Callback Delages
        internal INetworkUtil.CallbackDelegate? clientApConnectCallback;
        internal INetworkUtil.CallbackDelegate? clientHallwayCallback;
        internal INetworkUtil.CallbackDelegate? clientSubimgCallback;
        internal INetworkUtil.CallbackDelegate? clientSyncCallback;
        internal INetworkUtil.CallbackDelegate? clientHallwayLengthCallback;
        internal INetworkUtil.CallbackDelegate? clientNotchCallback;
        internal INetworkUtil.CallbackDelegate? clientSetShopCallback;
        internal INetworkUtil.CallbackDelegate? clientSendPurchaseCallback;

        public HookHandler(WeakReference<IRNSReloaded> rnsReloadedRef)
        {
            this.rnsReloadedRef = rnsReloadedRef;
        }

        // Set up the hooks relating to archipelago options
        internal void AddArchipelagoOptionsToMenu(LobbySettingsHandler lobby, ArchipelagoConnection conn)
        {
            if (!rnsReloadedRef.TryGetTarget(out var rnsReloaded) || lobby == null) return;

            // Create the archipelago lobby type button
            rnsReloaded.addScriptHook("scr_runmenu_make_lobby_select", lobby.CreateArchipelagoLobbyType, out archipelagoButtonHook);

            // Create the archipelago banner
            rnsReloaded.addScriptHook("scr_runmenu_lobbysettings_setup", lobby.CreateArchipelagoOptions, out archipelagoOptionsHook);

            // Make all kingdoms available while under the AP lobby type
            rnsReloaded.addScriptHook("scr_stagefirst_available", lobby.ActivateAllKingdoms, out kingdomAvailablityHook);

            // Update the info banner through a step function
            if (rnsReloaded.addScriptHook("gameframe_draw", lobby.UpdateLobbySettingsDisplayStep, out lobbySettingsDisplayStepHook))
            {
                lobbySettingsDisplayStepHook!.Disable();
            }

            // Update the name if entered before returning
            rnsReloaded.addScriptHook("scr_runmenu_lobbysettings_set_name", lobby.UpdateLobbySettingsName, out setNameHook);

            // Update the description if entered before returning
            rnsReloaded.addScriptHook("scr_runmenu_lobbysettings_set_desc", lobby.UpdateLobbySettingsDesc, out setDescHook);

            // Update the password if entered before returning
            rnsReloaded.addScriptHook("textboxcomp_set_password", lobby.UpdateLobbySettingsPass, out setPassHook);

            // Update all the settings after returning
            rnsReloaded.addScriptHook("scr_runmenu_lobbysettings_return", lobby.UpdateLobbySettings, out archipelagoOptionsReturnHook);

            // TODO: PROBABLY DOESN'T FIRE IF GAME CRASHES AND THAT CAUSES ARCHIPELAGO SETTINGS TO PERSIST IN REGULAR
            // Restore settings to original when returned to the main menu
            rnsReloaded.addScriptHook("scr_runmenu_char_return", lobby.LobbyToTitle, out lobbyTitleHook);

            // Disables the lobby settings info while mid run
            rnsReloaded.addScriptHook("scr_runmenu_make_lobbysettings", lobby.SupressLobbySettingsVisually, out supressLobbySettingsVisuallyHook);

            // Hook into an unused function to insert our own reconnect function
            rnsReloaded.addScriptHook("scr_runmenu_classic_lobbysettings", conn.Reconnect, out reconnectHook);
        }

        // Set up the hooks to set up the websocket
        internal void SetupArchipelagoWebsocket(SaveHandler saveHandler, ArchipelagoConnection conn)
        {
            if (!rnsReloadedRef.TryGetTarget(out var rnsReloaded)) return;

            // Start the connection to archipelago
            rnsReloaded.addScriptHook("scr_runmenu_main_startrun_multi", conn.CreateArchipelagoWebsocket, out archipelagoWebsocketHook);

            // Store the initial unlock keys configuration
            rnsReloaded.addScriptHook("scr_unlock_read_save", saveHandler.RecordSaveInfo, out originalUnlockHook);

            // Close the AP connection
            rnsReloaded.addScriptHook("scr_socketmap_clear_and_disconnect", conn.ResetConn, out resetConnHook);

            // Set up in game message queue checking
            rnsReloaded.addScriptHook("scr_gamecontrol_update_adventure", conn.messageHandler.AddMessage, out addMessageHook);
        }

        // Set up the hooks related to multiplayer clients
        internal void SetupArchipelagoOnlineMultiplayer(ArchipelagoConnection conn, HallwayHandler hallwayHandler, TreasuresphereHandler treasuresphereHandler)
        {
            if (!rnsReloadedRef.TryGetTarget(out var rnsReloaded)) return;

            // Make sure a client joining isn't an AP lobby type until recieving the client connection protocol
            rnsReloaded.addScriptHook("scr_lobbyclient_init", conn.JoinAsNormalLobby, out this.joinLobbyHook);

            // Start the connection to archipelago
            rnsReloaded.addScriptHook("scr_lobbyhost_buff_client", conn.SendClientConnection, out sendClientConnectionHook);

            // Handle client disconnect
            rnsReloaded.addScriptHook("scr_clientmap_delete", conn.HandleClientDisconnect, out handleClientDisconnectHook);

            // Stop client from using the data the game normally sends
            rnsReloaded.addScriptHook("scr_lobbyhost_buff_hallwaydata", hallwayHandler.SendClientRoute, out receiveHallsHook);

            // Stop client from erasing the loot table on open of 2+ chest in a row
            rnsReloaded.addScriptHook("scr_itemsys_erase_loot_table", treasuresphereHandler.StopChestEarlyEnd, out chestEndHook);
        }

        // Set up the hooks to send locations through the websocket
        internal void SetupSendBattleAndChestLocations(NotchHandler notchHandler, TreasuresphereHandler treasuresphereHandler)
        {
            if (!rnsReloadedRef.TryGetTarget(out var rnsReloaded)) return;

            // Send out locations on encounter win
            rnsReloaded.addScriptHook("scr_notchexbattle_victory_transfer", notchHandler.SendNotchComplete, out notchCompleteHook);

            // Send out locations on chest open
            rnsReloaded.addScriptHook("scr_npc_treasure_explode", treasuresphereHandler.SendChestOpen, out chestOpenHook);

            // Remove AP items on ties
            rnsReloaded.addScriptHook("scr_itemlootroll_update_roll", treasuresphereHandler.RemoveAPItemTie, out RemoveAPItemTieHook);
        }

        // Set up the hooks to manipulate chest and shop items
        internal void SetupArchipelagoItems(TreasuresphereHandler treasuresphereHandler, ShopHandler shopHandler)
        {
            if (!rnsReloadedRef.TryGetTarget(out var rnsReloaded)) return;

            // Setup the mod items that corresponds to the items in CopyItemModToRnSMod()
            rnsReloaded.addScriptHook("scr_init_mods", ItemUtil.SetupArchipelagoItems, out setupItemsHook);

            // Make it so that the archipelago items mod cannot be disabled
            rnsReloaded.addScriptHook("scr_runmenu_mods_apply", ItemUtil.EnableArchipelagoItems, out enableModHook);

            // Set amount of items in chest, 5 for archipelago, normal for chest # for normal
            rnsReloaded.addScriptHook("scr_itemsys_loot_amount", treasuresphereHandler.SetAmountOfItems, out itemAmtHook);

            // Get the id of the archipelago item 
            rnsReloaded.addScriptHook("scr_readsheet_items", ItemUtil.GetItems, out itemGetHook);

            // Set up the shop to handle purchasing AP items
            rnsReloaded.addScriptHook("scr_itemsys_populate_store", shopHandler.SetupShop, out setupShopHook);
            rnsReloaded.addScriptHook("scr_lobbyhost_buff_storepopulate", shopHandler.SendClientShop, out setupClientShopHook);
            rnsReloaded.addScriptHook("scrc_h_store_populate", shopHandler.TurnOffBuyRestrictions, out populateStoreFromHostHook);

            // Set the item to be an archipelago item
            rnsReloaded.addScriptHook("scr_itemsys_create_item", treasuresphereHandler.SetItems, out itemSetTreasuresphereHook);
            rnsReloaded.addScriptHook("scr_itemsys_create_item", shopHandler.SetItems, out itemSetShopHook);

            // Set the description of an item to match its archipelago item
            rnsReloaded.addScriptHook("scr_infodraw_get_item_desc", treasuresphereHandler.SetItemsDescription, out itemSetTreasuresphereDescriptionHook);
            rnsReloaded.addScriptHook("scr_infodraw_get_item_desc", shopHandler.SetItemsDescription, out itemSetShopDescriptionHook);

            // Prevents you from actually taking an item, and sends out the corresponding location
            rnsReloaded.addScriptHook("scr_itemsys_pickup_loot", treasuresphereHandler.TakeItem, out takeTreasuresphereItemHook);
            rnsReloaded.addScriptHook("scr_itemsys_pickup_loot", shopHandler.TakeItem, out takeShopItemHook);

            rnsReloaded.addScriptHook("scrc_h_store_purchase", shopHandler.ClientTakeItem, out clientTakeShopItemHook);

            // Give treasurespheres that have accumulated 
            rnsReloaded.addScriptHook("scr_hallwayprogress_generate", treasuresphereHandler.SpawnTreasuresphereOnStart, out spawnTreasuresphereOnStartHook);

            // Replacese the newly bought AP item in the shop
            if (rnsReloaded.addScriptHook("scr_itemsys_draw_itemrow", shopHandler.RestockShop, out restockShopHook))
            {
                restockShopHook!.Disable();
            }

        }

        // Set up the hooks for class sanity handling
        internal void SetupClassSanity(ClassHandler classHandler)
        {
            if (!rnsReloadedRef.TryGetTarget(out var rnsReloaded)) return;

            // Visually lock characters not yet obtained
            rnsReloaded.addScriptHook("scr_charselect2_draw_menu", classHandler.SetClassAvailability, out lockClassHook);

            // Lock characters not yet obtained on mouse click
            rnsReloaded.addScriptHook("scr_charselect2_update_choosecolor", classHandler.LockClass, out mouseClassHook);

            // Prevent the drawing of colors if trying to select a locked class when doing a mouse click on a locked class
            rnsReloaded.addScriptHook("scr_charselect2_setup_colors", classHandler.StopColorDraw, out stopColorHook);
        }

        // Set up the hooks for kingdom sanity handling
        internal void SetupKingdomManagement(HallwayHandler hallwayHandler, MapHandler mapHandler, NotchHandler notchHandler)
        {
            if (!rnsReloadedRef.TryGetTarget(out var rnsReloaded)) return;

            // Update the background to match kingdom after receiving index 0
            if (rnsReloaded.addScriptHook("scr_input_check", hallwayHandler.UpdateBackground, out updateBackgroundHook))
            {
                updateBackgroundHook!.Disable();
            }

            // Create the planned route
            rnsReloaded.addScriptHook("scr_hallwayprogress_choose_halls", hallwayHandler.CreateRoute, out chooseHallsHook);

            // Modify the icons on the route selection screen
            rnsReloaded.addScriptHook("scr_stagefirst_get_subimg", mapHandler.ModifyMapIcons, out fixChooseIconsHook);

            // Make sure you can go to the next hallway and perform additional functions that need to run every room
            rnsReloaded.addScriptHook("scr_hallwayprogress_move_next", notchHandler.MoveNext, out endHallsHook);

            // Modify the kingdoms on the end screen
            rnsReloaded.addScriptHook("scr_victorydefeat_draw_char", hallwayHandler.ModifyEndScreenIcons, out fixEndIconsHook);

            // Modifies the notch xsubimg
            rnsReloaded.addScriptHook("scr_hallwayprogress_subimgs", notchHandler.StopXSubimg, out stopXSubimgHook);

            // Changes the background of the starting kingdom on run start
            rnsReloaded.addScriptHook("scr_charselect2_start_run", hallwayHandler.ChangeStartingKingdom, out changeStartingKingdomBackgroundScriptHook);

            // Removes option to go to next stage if disconnected
            rnsReloaded.addScriptHook("scr_should_update", notchHandler.StopReadyCheck, out readyCheckHook);

            // Updates the route on a game thread
            rnsReloaded.addScriptHook("scr_should_update", hallwayHandler.UpdateRouteOnKingdomReceive, out receiveApRouteItem);

            // If route length is creater than hallways length for shira bug, fix length before displaying death
            rnsReloaded.addScriptHook("scr_runmenu_defeat_setup", hallwayHandler.UpdateDeathLengthOnDeath, out updateDeathRouteLength);
        }
    }
}
