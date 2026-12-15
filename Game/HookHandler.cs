using Reloaded.Hooks.Definitions;
using RnSArchipelago.Connection;
using RNSReloaded.Interfaces;
using RNSReloaded.Interfaces.Structs;

namespace RnSArchipelago.Game
{
    internal unsafe class HookHandler
    {
        private readonly WeakReference<IRNSReloaded> rnsReloadedRef;

        // Archipelago Connection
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
        internal IHook<ScriptDelegate>? itemSetHook;
        internal IHook<ScriptDelegate>? itemSetDescriptionHook;
        //internal IHook<ScriptDelegate>? itemSetUpgradeDescriptionHook;
        internal IHook<ScriptDelegate>? takeItemHook;
        internal IHook<ScriptDelegate>? RemoveAPItemTieHook;
        internal IHook<ScriptDelegate>? spawnTreasuresphereOnStartHook;
        internal IHook<ScriptDelegate>? readyCheckHook;
        internal IHook<ScriptDelegate>? restockShopHook;

        // Scout Handler
        internal IHook<ScriptDelegate>? itemScoutShopHook;

        // Online Protocol Callback Delages
        internal INetworkUtil.CallbackDelegate? clientApConnectCallback;
        internal INetworkUtil.CallbackDelegate? clientHallwayCallback;
        internal INetworkUtil.CallbackDelegate? clientSubimgCallback;
        internal INetworkUtil.CallbackDelegate? clientSyncCallback;
        internal INetworkUtil.CallbackDelegate? clientHallwayLengthCallback;
        internal INetworkUtil.CallbackDelegate? clientNotchCallback;

        public HookHandler(WeakReference<IRNSReloaded> rnsReloadedRef) {
            this.rnsReloadedRef = rnsReloadedRef;
        }

        // Set up the hooks relating to archipelago options
        internal void AddArchipelagoOptionsToMenu(LobbySettingsHandler lobby, ArchipelagoConnection conn)
        {
            if (!rnsReloadedRef.TryGetTarget(out var rnsReloaded) || lobby == null) return;

            // Create the archipelago lobby type button
            rnsReloaded.addScriptHook("scr_runmenu_make_lobby_select", lobby.CreateArchipelagoLobbyType, out this.archipelagoButtonHook);

            // Create the archipelago banner
            rnsReloaded.addScriptHook("scr_runmenu_lobbysettings_setup", lobby.CreateArchipelagoOptions, out this.archipelagoOptionsHook);

            // Make all kingdoms available while under the AP lobby type
            rnsReloaded.addScriptHook("scr_stagefirst_available", lobby.ActivateAllKingdoms, out this.kingdomAvailablityHook);

            // Update the info banner through a step function
            if (rnsReloaded.addScriptHook("gameframe_draw", lobby.UpdateLobbySettingsDisplayStep, out this.lobbySettingsDisplayStepHook))
            {
                this.lobbySettingsDisplayStepHook!.Disable();
            }

            // Update the name if entered before returning
            rnsReloaded.addScriptHook("scr_runmenu_lobbysettings_set_name", lobby.UpdateLobbySettingsName, out this.setNameHook);

            // Update the description if entered before returning
            rnsReloaded.addScriptHook("scr_runmenu_lobbysettings_set_desc", lobby.UpdateLobbySettingsDesc, out this.setDescHook);

            // Update the password if entered before returning
            rnsReloaded.addScriptHook("textboxcomp_set_password", lobby.UpdateLobbySettingsPass, out this.setPassHook);

            // Update all the settings after returning
            rnsReloaded.addScriptHook("scr_runmenu_lobbysettings_return", lobby.UpdateLobbySettings, out this.archipelagoOptionsReturnHook);

            // TODO: PROBABLY DOESN'T FIRE IF GAME CRASHES AND THAT CAUSES ARCHIPELAGO SETTINGS TO PERSIST IN REGULAR
            // Restore settings to original when returned to the main menu
            rnsReloaded.addScriptHook("scr_runmenu_char_return", lobby.LobbyToTitle, out this.lobbyTitleHook);

            // Disables the lobby settings info while mid run
            rnsReloaded.addScriptHook("scr_runmenu_make_lobbysettings", lobby.SupressLobbySettingsVisually, out this.supressLobbySettingsVisuallyHook);

            // Hook into an unused function to insert our own reconnect function
            rnsReloaded.addScriptHook("scr_runmenu_classic_lobbysettings", conn.Reconnect, out this.reconnectHook);
        }

        // Set up the hooks to set up the websocket
        internal void SetupArchipelagoWebsocket(SaveHandler saveHandler, ArchipelagoConnection conn)
        {
            if (!rnsReloadedRef.TryGetTarget(out var rnsReloaded)) return;

            // Store the initial unlock keys configuration
            rnsReloaded.addScriptHook("scr_unlock_read_save", saveHandler.RecordSaveInfo, out this.originalUnlockHook);

            // Close the AP connection
            rnsReloaded.addScriptHook("scr_socketmap_clear_and_disconnect", conn.ResetConn, out this.resetConnHook);

            // Set up in game message queue checking
            rnsReloaded.addScriptHook("scr_gamecontrol_update_adventure", conn.messageHandler.AddMessage, out this.addMessageHook);
        }

        // Set up the hooks related to multiplayer clients
        internal void SetupArchipelagoOnlineMultiplayer(ArchipelagoConnection conn, RouteHandler routeHandler, LocationHandler locationHandler)
        {
            if (!rnsReloadedRef.TryGetTarget(out var rnsReloaded)) return;

            // Start the connection to archipelago
            rnsReloaded.addScriptHook("scr_lobbyhost_buff_client", conn.SendClientConnection, out this.sendClientConnectionHook);

            // Handle client disconnect
            rnsReloaded.addScriptHook("scr_clientmap_delete", conn.HandleClientDisconnect, out this.handleClientDisconnectHook);

            // Stop client from using the data the game normally sends
            rnsReloaded.addScriptHook("scr_lobbyhost_buff_hallwaydata", routeHandler.SendClientRoute, out this.receiveHallsHook);

            // Stop client from erasing the loot table on open of 2+ chest in a row
            rnsReloaded.addScriptHook("scr_itemsys_erase_loot_table", locationHandler.StopChestEarlyEnd, out this.chestEndHook);
        }

        // Set up the hooks to send locations through the websocket
        internal void SetupSendBattleAndChestLocations(LocationHandler locationHandler)
        {
            if (!rnsReloadedRef.TryGetTarget(out var rnsReloaded)) return;

            // Send out locations on encounter win
            rnsReloaded.addScriptHook("scr_notchexbattle_victory_transfer", locationHandler.SendNotchComplete, out this.notchCompleteHook);

            // Send out locations on chest open
            rnsReloaded.addScriptHook("scr_npc_treasure_explode", locationHandler.SendChestOpen, out this.chestOpenHook);

            // Remove AP items on ties
            rnsReloaded.addScriptHook("scr_itemlootroll_update_roll", locationHandler.RemoveAPItemTie, out this.RemoveAPItemTieHook);
        }

        // Set up the hooks to manipulate chest and shop items
        internal void SetupArchipelagoItems(LocationHandler locationHandler, ScoutHandler scoutHandler)
        {
            if (!rnsReloadedRef.TryGetTarget(out var rnsReloaded)) return;

            // Setup the mod items that corresponds to the items in CopyItemModToRnSMod()
            rnsReloaded.addScriptHook("scr_init_mods", locationHandler.SetupArchipelagoItems, out this.setupItemsHook);

            // Make it so that the archipelago items mod cannot be disabled
            rnsReloaded.addScriptHook("scr_runmenu_mods_apply", locationHandler.EnableArchipelagoItems, out this.enableModHook);

            // Set amount of items in chest, 5 for archipelago, normal for chest # for normal
            rnsReloaded.addScriptHook("scr_itemsys_loot_amount", locationHandler.SetAmountOfItems, out this.itemAmtHook);

            // Get the id of the archipelago item 
            rnsReloaded.addScriptHook("scr_readsheet_items", locationHandler.GetItems, out this.itemGetHook);

            // Scout the archipelago item to display values in a shop
            rnsReloaded.addScriptHook("scr_itemsys_populate_store", scoutHandler.ScoutShopItems, out this.itemScoutShopHook);

            // Set the item to be an archipelago item
            rnsReloaded.addScriptHook("scr_itemsys_create_item", locationHandler.SetItems, out this.itemSetHook);

            // Set the description of an item to match its archipelago item
            rnsReloaded.addScriptHook("scr_infodraw_get_item_desc", locationHandler.SetItemsDescription, out this.itemSetDescriptionHook);

            // Prevents you from actually taking an item, and sends out the corresponding location
            rnsReloaded.addScriptHook("scr_itemsys_pickup_loot", locationHandler.TakeItem, out this.takeItemHook);

            // Give treasurespheres that have accumulated 
            rnsReloaded.addScriptHook("scr_hallwayprogress_generate", locationHandler.SpawnTreasuresphereOnStart, out this.spawnTreasuresphereOnStartHook);

            // Replacese the newly bought AP item in the shop
            if (rnsReloaded.addScriptHook("scr_itemsys_draw_itemrow", locationHandler.RestockShop, out this.restockShopHook))
            {
                this.restockShopHook!.Disable();
            }

        }

        // Set up the hooks for class sanity handling
        internal void SetupClassSanity(ClassHandler classHandler)
        {
            if (!rnsReloadedRef.TryGetTarget(out var rnsReloaded)) return;

            // Visually lock characters not yet obtained
            rnsReloaded.addScriptHook("scr_charselect2_draw_menu", classHandler.SetClassAvailability, out this.lockClassHook);

            // Lock characters not yet obtained on mouse click
            rnsReloaded.addScriptHook("scr_charselect2_update_choosecolor", classHandler.LockClass, out this.mouseClassHook);

            // Prevent the drawing of colors if trying to select a locked class when doing a mouse click on a locked class
            rnsReloaded.addScriptHook("scr_charselect2_setup_colors", classHandler.StopColorDraw, out this.stopColorHook);
        }

        // Set up the hooks for kingdom sanity handling
        internal void SetupKingdomManagement(RouteHandler routeHandler, MapHandler mapHandler, KingdomHandler kingdomHandler, LocationHandler locationHandler)
        {
            if (!rnsReloadedRef.TryGetTarget(out var rnsReloaded)) return;

            // Update the background to match kingdom after receiving index 0
            if (rnsReloaded.addScriptHook("scr_input_check", routeHandler.UpdateBackground, out this.updateBackgroundHook))
            {
                this.updateBackgroundHook!.Disable();
            }

            // Create the planned route
            rnsReloaded.addScriptHook("scr_hallwayprogress_choose_halls", routeHandler.CreateRoute, out this.chooseHallsHook);

            // Modify the icons on the route selection screen
            rnsReloaded.addScriptHook("scr_stagefirst_get_subimg", mapHandler.ModifyRouteIcons, out this.fixChooseIconsHook);

            // Make sure you can go to the next hallway and perform additional functions that need to run every room
            rnsReloaded.addScriptHook("scr_hallwayprogress_move_next", routeHandler.MoveNext, out this.endHallsHook);

            // Modify the kingdoms on the end screen
            rnsReloaded.addScriptHook("scr_victorydefeat_draw_char", kingdomHandler.ModifyEndScreenIcons, out this.fixEndIconsHook);

            // Modifies the notch xsubimg
            rnsReloaded.addScriptHook("scr_hallwayprogress_subimgs", routeHandler.StopXSubimg, out this.stopXSubimgHook);

            // Changes the background of the starting kingdom on run start
            rnsReloaded.addScriptHook("scr_charselect2_start_run", kingdomHandler.ChangeStartingKingdom, out this.changeStartingKingdomBackgroundScriptHook);

            // Removes option to go to next stage if disconnected
            rnsReloaded.addScriptHook("scr_should_update", locationHandler.StopReadyCheck, out this.readyCheckHook);
        }
    }
}
