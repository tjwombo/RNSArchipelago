using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Models;
using Archipelago.MultiClient.Net.Packets;
using Reloaded.Mod.Interfaces;
using RnSArchipelago.Connection;
using RnSArchipelago.Utils;
using RNSReloaded.Interfaces;
using RNSReloaded.Interfaces.Structs;
using static RnSArchipelago.Types.Enums;

namespace RnSArchipelago.Game
{
    internal unsafe class TreasuresphereHandler
    {
        private readonly WeakReference<IRNSReloaded> rnsReloadedRef;
        private readonly ILogger logger;
        private readonly Random rand;
        private readonly HookHandler hookHandler;
        private readonly InventoryHandler inventoryHandler;
        private readonly NotchHandler notchHandler;
        private readonly ScoutHandler scoutHandler;
        private readonly Config.Config modConfig;
        private readonly ArchipelagoConnection conn;

        private int treasurespheresToSpawn = 0;
        internal static readonly string[] CHEST_POSITIONS = ["Top Left", "Bottom Left", "Middle", "Bottom Right", "Top Right"];

        internal TreasuresphereHandler(WeakReference<IRNSReloaded> rnsReloadedRef, ILogger logger, Random rand, HookHandler hookHandler,
            InventoryHandler inventoryHandler, NotchHandler notchHandler, ScoutHandler scoutHandler, Config.Config config, ArchipelagoConnection conn)
        {
            this.rnsReloadedRef = rnsReloadedRef;
            this.logger = logger;
            this.rand = rand;
            this.hookHandler = hookHandler;
            this.inventoryHandler = inventoryHandler;
            this.notchHandler = notchHandler;
            this.scoutHandler = scoutHandler;
            this.modConfig = config;
            this.conn = conn;

            this.inventoryHandler.AddChest += AddChestToNotch;
        }

        // Send the location for opening a chest
        internal RValue* SendChestOpen(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (hookHandler.chestOpenHook != null)
            {
                returnValue = hookHandler.chestOpenHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call chest open hook", System.Drawing.Color.Red);
            }

            if (this.inventoryHandler.isActive)
            {
                notchHandler.CompleteNotch();
            }

            return returnValue;
        }

        // Set the amount of items in the chest to be 5
        internal RValue* SetAmountOfItems(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (hookHandler.itemAmtHook != null)
            {
                returnValue = hookHandler.itemAmtHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call item amount hook", System.Drawing.Color.Red);
            }
            if (this.inventoryHandler.isActive)
            {
                returnValue->Real = 5;
            }

            return returnValue;
        }

        // Set the item inside the chest to the proper item
        internal RValue* SetItems(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                if (this.inventoryHandler.isActive)
                {
                    if (conn.isHost)
                    {
                        var location = LocationUtil.GetLocationType();

                        // If the item that is being created is a chest loot item
                        if (location == LocationType.Chest)
                        {
                            // Set the item to the archipelago item
                            if (this.inventoryHandler.checksPerItemInChest)
                            {
                                for (var i = 0; i < 5; i++)
                                {
                                    // Determine which slot item we are at, which should be the first -1
                                    if (rnsReloaded.FindValue(self, "slots")->Get(1)->Get(i)->Get(1)->ToInt() == -1)
                                    {
                                        var locationId = GetChestPositionLocationId(SlotIdToChestPos(i));
                                        var info = scoutHandler.chestContents[LocationUtil.GetBaseLocation()][locationId];

                                        if (conn.session != null && MessageHandler.HintConfigIsOn(modConfig, info.Flags))
                                        {
                                            conn.session.Locations.ScoutLocationsAsync(HintCreationPolicy.CreateAndAnnounceOnce, locationId);
                                        }

                                        // If the location is checked
                                        if (conn.session != null && conn.session.Locations.AllLocationsChecked.Contains(locationId))
                                        {
                                            *argv[0] = ItemUtil.baseItemId + 2;
                                        }
                                        // If the item is progression
                                        else if (info.Flags.HasFlag(ItemFlags.Advancement))
                                        {
                                            *argv[0] = ItemUtil.baseItemId + 1;
                                        }
                                        else
                                        {
                                            *argv[0] = ItemUtil.baseItemId;
                                        }

                                        if (hookHandler.itemSetTreasuresphereHook != null)
                                        {
                                            returnValue = hookHandler.itemSetTreasuresphereHook.OriginalFunction(self, other, returnValue, argc, argv);
                                        }
                                        else
                                        {
                                            this.logger.PrintMessage("Unable to call item set hook", System.Drawing.Color.Red);
                                        }

                                        ItemUtil.cacheToItemId[i] = argv[0]->ToLong();

                                        return returnValue;
                                    }
                                }
                            }
                            else if (this.inventoryHandler.ItemSanity != ItemSetting.None)
                            {
                                if (this.inventoryHandler.AvailableItems.Count == 0)
                                {
                                    *argv[0] = 0;
                                }
                                else
                                {
                                    var index = this.rand.Next(this.inventoryHandler.AvailableItems.Count);
                                    *argv[0] = this.inventoryHandler.AvailableItems[index];
                                }
                            }
                        }
                        else if (location == LocationType.SpecialChest)
                        {
                            if (this.inventoryHandler.ItemSanity != ItemSetting.None)
                            {
                                if (this.inventoryHandler.AvailableItems.Count == 0)
                                {
                                    *argv[0] = 0;
                                }
                                else
                                {
                                    var index = rand.Next(this.inventoryHandler.AvailableItems.Count);
                                    *argv[0] = this.inventoryHandler.AvailableItems[index];
                                }

                                this.logger.PrintMessage(HookUtil.PrintHook("mod", self, returnValue, argc, argv), System.Drawing.Color.DarkOrange);
                            }
                        }
                    }

                    if (argv[2]->ToInt() == 1)
                    {
                        for (var i = 0; i < 5; i++)
                        {
                            // Determine which slot item we are at, which should be the first -1
                            if (rnsReloaded.FindValue(self, "slots")->Get(1)->Get(i)->Get(1)->ToInt() == -1)
                            {
                                ItemUtil.cacheToItemId[i] = argv[0]->ToLong();

                                break;
                            }
                        }
                    }
                }
            }

            if (hookHandler.itemSetTreasuresphereHook != null)
            {
                returnValue = hookHandler.itemSetTreasuresphereHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call item set hook", System.Drawing.Color.Red);
            }
            
            return returnValue;
        }

        // Set the description for archipelago items to reflect their actual item
        internal RValue* SetItemsDescription(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (hookHandler.itemSetTreasuresphereDescriptionHook != null)
            {
                returnValue = hookHandler.itemSetTreasuresphereDescriptionHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call item set description hook", System.Drawing.Color.Red);
            }

            if (this.inventoryHandler.isActive)
            {

                //if an archipelago item, set the description to the real item
                if (argv[0]->ToLong() == ItemUtil.baseItemId || argv[0]->ToLong() == ItemUtil.baseItemId + 1 || argv[0]->ToLong() == ItemUtil.baseItemId + 2)
                {
                    if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded) && this.inventoryHandler.checksPerItemInChest && LocationUtil.GetLocationType() == LocationType.Chest)
                    {
                        ScoutedItemInfo? info = null;
                        //TODO: Look into making the better
                        RValue safeSelf = new(self);

                        info = scoutHandler.chestContents[LocationUtil.GetBaseLocation()][GetChestPositionLocationId(SlotIdToChestPos(safeSelf["slotId"]->ToInt()))];

                        if (info != null)
                        {
                            var player = info.Player.Slot == this.conn.messageHandler.slot ? "your" : info.Player.Name + "'s";

                            rnsReloaded.CreateString(returnValue, info.ItemDisplayName + " for " + player + " world");
                        }
                        else
                        {
                            rnsReloaded.CreateString(returnValue, "Unable to fetch archipelago item data");
                        }
                    }
                }
            }

            return returnValue;
        }

        // Convert the ingame slotId to the archipelago chest location name suffix
        private string SlotIdToChestPos(int slotId)
        {
            switch (slotId)
            {
                case 0: return " Top Left";
                case 1: return " Bottom Left";
                case 2: return " Middle";
                case 3: return " Bottom Right";
                case 4: return " Top Right";
                default: return "";
            }
        }

        // Get the archipelago location id for the current chest's item at chestPos
        private long GetChestPositionLocationId(string chestPos)
        {
            if (conn.session != null)
            {
                return conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, LocationUtil.GetBaseLocation() + chestPos);
            }
            return -1;
        }

        // Remove AP items from the selection after the tie reroll
        internal RValue* RemoveAPItemTie(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                var step = rnsReloaded.FindValue(self, "step");
                var time = rnsReloaded.FindValue(self, "timect_current");
                if (step->ToInt() == 1 && time->ToInt() >= 1000) // TODO: Maybe find a better way to get the item to be redrawn at the end which is step 0, rather than remove it midway
                {
                    HookUtil.FindElementInLayer("InventoryItems", "slots", out var instance);

                    var playerCount = rnsReloaded.FindValue(self, "playerCount")->ToArray();
                    for (var i = 0; i < playerCount.Length; i++)
                    {
                        if (playerCount[i].ToInt() > 0)
                        {
                            *rnsReloaded.FindValue(((CLayerInstanceElement*)instance)->Instance, "slots")->Get(1)->Get(i)->Get(1) = -1;
                        }
                    }
                }
            }

            if (hookHandler.RemoveAPItemTieHook != null)
            {
                returnValue = hookHandler.RemoveAPItemTieHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call item tie hook", System.Drawing.Color.Red);
            }

            return returnValue;
        }

        // Prevent 'fake' items from actually being taken
        internal RValue* TakeItem(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {

                var itemPos = argv[2]->ToInt();
                var itemId = ItemUtil.cacheToItemId[itemPos];

                // Take the item if its not an ap item
                if (!(itemId >= ItemUtil.baseItemId && itemId <= ItemUtil.baseItemId + 2))
                {
                    if (hookHandler.takeTreasuresphereItemHook != null)
                    {
                        returnValue = hookHandler.takeTreasuresphereItemHook.OriginalFunction(self, other, returnValue, argc, argv);
                    }
                    else
                    {
                        this.logger.PrintMessage("Unable to call take item hook", System.Drawing.Color.Red);
                    }

                    return returnValue;
                }

                if (this.inventoryHandler.isActive)
                {
                    // Send the AP item
                    if (this.inventoryHandler.checksPerItemInChest && LocationUtil.GetLocationType() == LocationType.Chest)
                    {
                        var locationPacket = new LocationChecksPacket { Locations = [GetChestPositionLocationId(SlotIdToChestPos(itemPos))] };
                        if (conn.session != null)
                        {
                            if (conn.session.Locations.AllMissingLocations.Contains(locationPacket.Locations[0]))
                            {
                                MessageHandler.messageId.Enqueue(argv[0]->ToLong());
                            }
                        }
                        conn.session?.Socket.SendPacketAsync(locationPacket);

                        return returnValue;
                    }
                }
            }

            if (hookHandler.takeTreasuresphereItemHook != null)
            {
                returnValue = hookHandler.takeTreasuresphereItemHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call take item hook", System.Drawing.Color.Red);
            }

            return returnValue;
        }

        internal RValue* StopChestEarlyEnd(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (hookHandler.chestEndHook != null)
            {
                if (!this.rnsReloadedRef.TryGetTarget(out var rnsReloaded) || rnsReloaded.FindValue(self, "prevInvState")->ToInt() != 3)
                {
                    returnValue = hookHandler.chestEndHook.OriginalFunction(self, other, returnValue, argc, argv);
                }
            }
            else
            {
                this.logger.PrintMessage("Unable to call chest erase table hook", System.Drawing.Color.Red);
            }

            return returnValue;
        }

        // Make the next notch be an ingame only chest
        private void AddChestToNotch()
        {
            if (conn.isHost)
            {
                treasurespheresToSpawn++;
            }
        }

        // Spawn a treasuresphere on the next notch if there is any to spawn
        internal void SpawnTreasuresphere()
        {


            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded) && conn.isHost)
            {
                bool added = treasurespheresToSpawn > 0;

                HookUtil.FindElementInLayer("RunMenu_Blocker", "xSubimg", out var element);
                var instance = ((CLayerInstanceElement*)element)->Instance;

                var currentPos = rnsReloaded.FindValue(instance, "currentPos")->ToInt();
                var notches = rnsReloaded.FindValue(instance, "notches");
                var subimg = rnsReloaded.FindValue(instance, "xSubimg");

                while (treasurespheresToSpawn > 0)
                {
                    if (currentPos == -1)
                    {
                        currentPos = 0;
                    }

                    var notchesLength = rnsReloaded.FindValue(instance, "notchNumber")->ToInt();

                    if (notchesLength > currentPos + 1)
                    {
                        *rnsReloaded.FindValue(instance, "notchNumber") = rnsReloaded.FindValue(instance, "notchNumber")->ToInt() + 1;
                    }

                    for (int i = notchesLength; i > currentPos + 1; i--)
                    {
                        var currentNotch = notches->Get(i - 1);
                        HallwayUtil.SetNotchValue(i, currentNotch->Get(0)->ToInt(), currentNotch->Get(1)->ToString(), currentNotch->Get(2)->ToInt(), currentNotch->Get(3)->ToInt(), subimg->Get(i - 1)->ToInt());
                    }
                    HallwayUtil.SetNotchValue(currentPos + 1, 5, "", subimgValue: 5);

                    treasurespheresToSpawn--;
                }

                if (added)
                {
                    var notchesLength = rnsReloaded.FindValue(instance, "notchNumber")->ToInt();

                    var buffer = rnsReloaded.networkUtils.createProtocolBuffer("h_adventure_set_hallway", currentPos + 1, 5, "", 0, 0);
                    rnsReloaded.networkUtils.addProtocolToBuffer("ap_set_subimg", buffer!.Value, currentPos + 1, 5);

                    for (int i = currentPos + 2; i < notchesLength; i++)
                    {
                        var currentNotch = notches->Get(i);
                        rnsReloaded.networkUtils.addProtocolToBuffer("h_adventure_set_hallway", buffer!.Value, i, currentNotch->Get(0)->ToInt(), currentNotch->Get(1)->ToString(), currentNotch->Get(2)->ToInt(), currentNotch->Get(3)->ToInt());
                    }

                    // Do subimgs after notch setting, because setting the notch resets the keys based on the type
                    for (int i = 0; i < notchesLength; i++) // Starting from 0 because the notch settings refreshes all the subimgs, not really a problem because we are already past it, but :shrug:
                    {
                        rnsReloaded.networkUtils.addProtocolToBuffer("ap_set_subimg", buffer!.Value, i, *subimg->Get(i));
                    }

                    rnsReloaded.networkUtils.sendProtocolBuffer(buffer.Value);
                }
            }
            else if (!conn.isHost)
            {
                treasurespheresToSpawn = 0;
            }
        }

        // Upon loading the lobby, reset the number of treasurespheres that are needed to spawn
        internal RValue* SpawnTreasuresphereOnStart(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            this.rnsReloadedRef.TryGetTarget(out var rnsReloaded);

            if (hookHandler.spawnTreasuresphereOnStartHook != null)
            {
                returnValue = hookHandler.spawnTreasuresphereOnStartHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call spawn trasuresphere on start n hook", System.Drawing.Color.Red);
            }

            if (rnsReloaded != null)
            {
                if (conn.isHost)
                {
                    var kingdomName = rnsReloaded.FindValue(self, "stageName")->ToString();
                    kingdomName = kingdomName.Replace(Environment.NewLine, " ");

                    // If we are in the starting kingdom and generate the hallway, add the treasuresphere notches
                    if (kingdomName.Equals("Kingdom Outskirts") || kingdomName.Equals("Crack in the Geode"))
                    {
                        treasurespheresToSpawn = this.inventoryHandler.AvailableTreasurespheres;
                    }
                }
            }

            return returnValue;
        }
    }
}
