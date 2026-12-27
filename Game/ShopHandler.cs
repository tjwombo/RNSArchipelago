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
    internal unsafe class ShopHandler
    {
        private readonly WeakReference<IRNSReloaded> rnsReloadedRef;
        private readonly ILogger logger;
        private readonly HookHandler hookHandler;
        private readonly Random rand;
        private readonly InventoryHandler inventoryHandler;
        private readonly ScoutHandler scoutHandler;
        private readonly Config.Config modConfig;
        private readonly ArchipelagoConnection conn;

        internal static readonly string[] SHOP_POSITIONS = ["Full Heal Potion Slot", "Level Up Slot", "Potion 1 Slot", "Potion 2 Slot", "Potion 3 Slot",
                  "Primary Upgrade Slot", "Secondary Upgrade Slot", "Special Upgrade Slot", "Defensive Upgrade Slot"];
        private readonly long[] apItemPosition = [-1, -1, -1, -1, -1, -1, -1, -1, -1];

        public ShopHandler(WeakReference<IRNSReloaded> rnsReloadedRef, ILogger logger, Random rand, HookHandler hookHandler,
            InventoryHandler inventoryHandler, ScoutHandler scoutHandler, Config.Config config, ArchipelagoConnection conn)
        {
            this.rnsReloadedRef = rnsReloadedRef;
            this.logger = logger;
            this.rand = rand;
            this.hookHandler = hookHandler;
            this.inventoryHandler = inventoryHandler;
            this.scoutHandler = scoutHandler;
            this.modConfig = config;
            this.conn = conn;

            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                hookHandler.clientSetShopCallback = rnsReloaded.networkUtils.addProtocolDefinition("ap_shop", this.SetClientShop,
                    new("index", TypeToProtobuildType.U8, 0),
                    new("locationId", TypeToProtobuildType.S32, 0),
                    new("itemId", TypeToProtobuildType.S32, 0)
                );

                hookHandler.clientSendPurchaseCallback = rnsReloaded.networkUtils.addProtocolDefinition("ap_shop_client_buy", this.ReceiveClientBuy,
                    new NetworkArgs("index", TypeToProtobuildType.U8, 0)
                );
            }
        }

        private static long PotionNameToId(string potion)
        {
            return potion switch
            {
                "Full Heal Potion" => 679,
                "Level Up Potion" => 680,
                "Regen Potion" => 681,
                "Essence of Spell" => 682,
                "Darkness Potion" => 683,
                "Quickening Potion" => 684,
                "Winged Potion" => 685,
                "Essence of Wit" => 686,
                "Swifthand Potion" => 687,
                "Fire Potion" => 688,
                "Strength Potion" => 689,
                "Gold Potion" => 690,
                "Luck Potion" => 691,
                "Essence of Steel" => 692,
                "Evasion Potion" => 693,
                "Longarm Potion" => 694,
                "Vitality Potion" => 695,
                "Experimental Potion" => 696,
                _ => 0
            };
        }

        internal void SetHpPotion(RValue** argv, long archipelagoItemId)
        {
            if (archipelagoItemId != -1)
            {
                *argv[0] = archipelagoItemId;
            }
            else if (inventoryHandler.PotionSanity == PotionSetting.None)
            {
                return;
            }
            else if (inventoryHandler.PotionSanity == PotionSetting.Locked)
            {
                if (inventoryHandler.AvailablePotions.Contains("Full Heal Potion"))
                {
                    *argv[0] = PotionNameToId("Full Heal Potion");
                }
                else
                {
                    *argv[0] = 0;
                }
            }
            else
            {
                if (inventoryHandler.AvailablePotions.Count == 0)
                {
                    *argv[0] = 0;
                }
                else
                {
                    string randomPotion = inventoryHandler.AvailablePotions[rand.Next(inventoryHandler.AvailablePotions.Count)];
                    *argv[0] = PotionNameToId(randomPotion);
                }
            }
        }

        internal void SetLevelPotion(RValue** argv, long archipelagoItemId)
        {
            if (archipelagoItemId != -1)
            {
                *argv[0] = archipelagoItemId;
            }
            else if (inventoryHandler.PotionSanity == PotionSetting.None)
            {
                return;
            }
            else if (inventoryHandler.PotionSanity == PotionSetting.Locked)
            {
                if (inventoryHandler.AvailablePotions.Contains("Level Up Potion"))
                {
                    *argv[0] = PotionNameToId("Level Up Potion");
                }
                else
                {
                    *argv[0] = 0;
                }
            }
            else
            {
                if (inventoryHandler.AvailablePotions.Count == 0)
                {
                    *argv[0] = 0;
                }
                else
                {
                    string randomPotion = inventoryHandler.AvailablePotions[rand.Next(inventoryHandler.AvailablePotions.Count)];
                    *argv[0] = PotionNameToId(randomPotion);
                }
            }
        }

        internal void SetPotion(RValue** argv, long archipelagoItemId)
        {
            if (archipelagoItemId != -1)
            {
                *argv[0] = archipelagoItemId;
            }
            else if (inventoryHandler.PotionSanity == PotionSetting.None)
            {
                return;
            }
            else if (inventoryHandler.PotionSanity == PotionSetting.Locked)
            {
                List<string> actualPotions = inventoryHandler.AvailablePotions.Where(potion => potion != "Full Heal Potion" && potion != "Level Up Potion").ToList();
                logger.PrintMessage(string.Join(", ", actualPotions), System.Drawing.Color.DarkOrange);
                if (actualPotions.Count == 0)
                {
                    *argv[0] = 0;
                }
                else
                {
                    string randomPotion = actualPotions[rand.Next(actualPotions.Count)];
                    *argv[0] = PotionNameToId(randomPotion);
                }
            }
            else
            {
                if (inventoryHandler.AvailablePotions.Count == 0)
                {
                    *argv[0] = 0;
                }
                else
                {
                    string randomPotion = inventoryHandler.AvailablePotions[rand.Next(inventoryHandler.AvailablePotions.Count)];
                    *argv[0] = PotionNameToId(randomPotion);
                }
            }
        }

        internal void SetUpgrade(RValue** argv, long archipelagoItemId, int upgrade)
        {
            if (archipelagoItemId != -1)
            {
                *argv[0] = archipelagoItemId;
            }
            else if (inventoryHandler.UpgradeSanity == UpgradeSetting.None)
            {
                return;
            }
            else
            {
                UpgradeFlags availableUpgrades = UpgradeFlags.None;
                switch (upgrade)
                {
                    case 0:
                        availableUpgrades = inventoryHandler.AvailablePrimaryUpgrades;
                        break;
                    case 1:
                        availableUpgrades = inventoryHandler.AvailableSecondaryUpgrades;
                        break;
                    case 2:
                        availableUpgrades = inventoryHandler.AvailableSpecialUpgrades;
                        break;
                    case 3:
                        availableUpgrades = inventoryHandler.AvailableDefensiveUpgrades;
                        break;
                }

                if (availableUpgrades == UpgradeFlags.None)
                {
                    *argv[0] = 0;
                    return;
                }

                UpgradeFlags[] availableUpgrade = Enum.GetValues(typeof(UpgradeFlags)).
                    Cast<UpgradeFlags>().
                    Where(x => availableUpgrades.HasFlag(x) && x != UpgradeFlags.None).ToArray();

                UpgradeFlags randomUpgrade = availableUpgrade[rand.Next(availableUpgrade.Length)];

                logger.PrintMessage(string.Join(" ", availableUpgrade.Select(day => day.ToString()).ToList()), System.Drawing.Color.DarkOrange);

                if (randomUpgrade == UpgradeFlags.EmeraldGem)
                {
                    *argv[0] = 713 + upgrade;
                }
                else if (randomUpgrade == UpgradeFlags.GarnetGem)
                {
                    *argv[0] = 709 + upgrade;
                }
                else if (randomUpgrade == UpgradeFlags.RubyGem)
                {
                    *argv[0] = 705 + upgrade;
                }
                else if (randomUpgrade == UpgradeFlags.SapphireGem)
                {
                    *argv[0] = 701 + upgrade;
                }
                else if (randomUpgrade == UpgradeFlags.OpalGem)
                {
                    *argv[0] = 697 + upgrade;
                }
            }

        }

        internal void UpdateApItemPositions(int position)
        {
            if (conn.session != null)
            {
                if (this.inventoryHandler.ShopSanity == ShopSetting.Global)
                {
                    var id = conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, SHOP_POSITIONS[position]);
                    if (!conn.session.Locations.AllLocationsChecked.Contains(id))
                    {
                        apItemPosition[position] = id;
                    } else
                    {
                        apItemPosition[position] = -1;
                    }
                }
                else if (this.inventoryHandler.ShopSanity == ShopSetting.Regional)
                {
                    
                    var id = conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, LocationUtil.GetBaseLocation() + " " + SHOP_POSITIONS[position]);
                    if (!conn.session.Locations.AllLocationsChecked.Contains(id))
                    {
                        apItemPosition[position] = id;
                    }
                    else
                    {
                        apItemPosition[position] = -1;
                    }
                }
            }
        }

        // Set the item inside the chest to the proper item
        internal RValue* SetItems(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                if (this.inventoryHandler.isActive && conn.isHost)
                {
                    var location = LocationUtil.GetLocationType();

                    if (location == LocationType.Shop)
                    {
                        // Determine which slot item we are at, which should be the first -1
                        for (var i = 0; i < 9; i++)
                        {

                            if (rnsReloaded.FindValue(self, "slots")->Get(2)->Get(i)->Get(1)->ToInt() == -1)
                            {

                                long apItemId = -1;
                                ScoutedItemInfo? scountInfo = null;

                                if (this.inventoryHandler.ShopSanity == ShopSetting.Global)
                                {
                                    if (apItemPosition[i] != -1)
                                    {
                                        scountInfo = scoutHandler.shopContents["global"][i];
                                    }
                                } else if (this.inventoryHandler.ShopSanity == ShopSetting.Regional)
                                {
                                    if (apItemPosition[i] != -1)
                                    {
                                        scountInfo = scoutHandler.shopContents[LocationUtil.GetBaseLocation()][apItemPosition[i]];
                                    }
                                }


                                if (scountInfo != null)
                                {
                                    if (scountInfo.Flags.HasFlag(ItemFlags.Advancement))
                                    {
                                        apItemId = ItemUtil.baseItemId + 1;
                                    }
                                    else
                                    {
                                        apItemId = ItemUtil.baseItemId;
                                    }

                                    if (conn.session != null && MessageHandler.HintConfigIsOn(modConfig, scountInfo.Flags))
                                    {
                                        conn.session.Locations.ScoutLocationsAsync(HintCreationPolicy.CreateAndAnnounceOnce, apItemPosition[i]);
                                    }
                                }

                                switch (i)
                                {
                                    case 0:
                                        SetHpPotion(argv, apItemId);

                                        break;
                                    case 1:
                                        SetLevelPotion(argv, apItemId);

                                        break;
                                    case 2:
                                    case 3:
                                    case 4:
                                        SetPotion(argv, apItemId);

                                        break;
                                    case 5:
                                        SetUpgrade(argv, apItemId, 0);

                                        break;
                                    case 6:
                                        SetUpgrade(argv, apItemId, 1);

                                        break;
                                    case 7:
                                        SetUpgrade(argv, apItemId, 2);

                                        break;
                                    case 8:
                                        SetUpgrade(argv, apItemId, 3);

                                        break;
                                }

                                if (hookHandler.itemSetShopHook != null)
                                {
                                    returnValue = hookHandler.itemSetShopHook.OriginalFunction(self, other, returnValue, argc, argv);
                                }
                                else
                                {
                                    this.logger.PrintMessage("Unable to call item set hook", System.Drawing.Color.Red);
                                }

                                *rnsReloaded.FindValue(self, "storeRefreshStringWidths") = 1;

                                if (ItemUtil.cacheToItemId[i] == 679)
                                {
                                    *rnsReloaded.FindValue(self, "storeSlotHeal")->Get(i) = 1;
                                    *rnsReloaded.FindValue(self, "storeSlotOPC")->Get(i) = 1;
                                }
                                else if (ItemUtil.cacheToItemId[i] == 680)
                                {

                                    *rnsReloaded.FindValue(self, "storeSlotHeal")->Get(i) = 0;
                                    *rnsReloaded.FindValue(self, "storeSlotOPC")->Get(i) = 0;
                                }
                                else if (i <= 4)
                                {
                                    *rnsReloaded.FindValue(self, "storeSlotHeal")->Get(i) = 0;
                                    *rnsReloaded.FindValue(self, "storeSlotOPC")->Get(i) = 1;
                                }
                                else if (i > 4)
                                {
                                    *rnsReloaded.FindValue(self, "storeSlotUpgrade")->Get(i) = 1;
                                    if (argv[0]->ToLong() >= ItemUtil.baseItemId && argv[0]->ToLong() <= ItemUtil.baseItemId + 2)
                                    {
                                        *rnsReloaded.FindValue(self, "storeSlotUpgradeBin")->Get(i) = 0;
                                    }
                                }

                                ItemUtil.cacheToItemId[i] = argv[0]->ToLong();

                                return returnValue;
                            }
                        }
                    }
                }
            }

            if (hookHandler.itemSetShopHook != null)
            {
                returnValue = hookHandler.itemSetShopHook.OriginalFunction(self, other, returnValue, argc, argv);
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
            if (hookHandler.itemSetShopDescriptionHook != null)
            {
                returnValue = hookHandler.itemSetShopDescriptionHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call item set description hook", System.Drawing.Color.Red);
            }

            if (this.inventoryHandler.isActive)
            {

                //if an archipelago item, set the description to the real item
                if (argv[0]->ToLong() >= ItemUtil.baseItemId && argv[0]->ToLong() <= ItemUtil.baseItemId + 2)
                {
                    if (this.inventoryHandler.ShopSanity != ShopSetting.None && LocationUtil.GetLocationType() == LocationType.Shop)
                    {
                        if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded) && conn.session != null)
                        {
                            ScoutedItemInfo? info = null;
                            //TODO: Look into making the better
                            RValue safeSelf = new(self);

                            if (this.inventoryHandler.ShopSanity == ShopSetting.Global)
                            {
                                info = scoutHandler.shopContents["global"][conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, SHOP_POSITIONS[safeSelf["slotId"]->ToInt()])];
                            }
                            else if (this.inventoryHandler.ShopSanity == ShopSetting.Regional)
                            {
                                info = scoutHandler.shopContents[LocationUtil.GetBaseLocation()][conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, LocationUtil.GetBaseLocation() + " " + SHOP_POSITIONS[safeSelf["slotId"]->ToInt()])];
                            }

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
            }

            return returnValue;
        }

        // Set the description for archipelago items to reflect their actual item
        internal RValue* SetUpgradeDescription(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            /*if (this.itemSetUpgradeDescriptionHook != null)
            {
                returnValue = this.itemSetUpgradeDescriptionHook.OriginalFunction(self, other, returnValue, argc, argv);
            } else
            {
                this.logger.PrintMessage("Unable to call item set upgrade description hook", System.Drawing.Color.Red);
            }*/

            // TODO: probably should make a function that tells me what notch room type we are in
            var notchType = LocationUtil.GetLocationType();

            if (notchType == LocationType.Shop)
            {
                //this.logger.PrintMessage(HookUtil.PrintHook(rnsReloaded, "shop", self, returnValue, argc, argv), System.Drawing.Color.DarkOrange);

                /*HookUtil.FindElementInLayer(rnsReloaded, "InventoryInfo", "itemId", out var layer);
                if (layer != null)
                {
                    var element = layer->Layer->Elements.First;

                    while (element != null)
                    {
                        var instance = (CInstance*)element;
                        var shopSlot = rnsReloaded.FindValue(instance, "slotId")->toLong();
                        RValue a = instance;
                        this.logger.PrintMessage(shopSlot + "", System.Drawing.Color.DarkOrange);
                        //this.logger.PrintMessage(shopSlot + " " + rnsReloaded.FindValue(instance, "slotId")->toLong() + " " + Marshal.PtrToStringAnsi((nint)element->Layer->Name), System.Drawing.Color.DarkOrange);
                        if (shopSlot >= 5 && shopSlot <= 8)
                        {
                            rnsReloaded.FindValue(instance, "itemId")->Real = 94;

                        }
                        // if 5 <= slotId <= 8

                        // itemId = 94


                        element = element->Next;
                        return returnValue;
                    }
                }*/
                //RValue a = new(self);
                //this.logger.PrintMessage(a.ToString(), System.Drawing.Color.DarkOrange);
                /*this.logger.PrintMessage(rnsReloaded.FindValue(self, "slotId")->toLong() + "", System.Drawing.Color.DarkOrange);
                var shopSlot = rnsReloaded.FindValue(self, "slotId")->toInt();
                if (shopSlot >= 5 && shopSlot <= 8)
                {
                    rnsReloaded.FindValue(self, "itemId")->Real = 94;

                }*/
            }
            //this.logger.PrintMessage(HookUtil.PrintHook(rnsReloaded, "uh", self, returnValue, argc, argv), System.Drawing.Color.DarkOrange);
            RValue a = new(self);
            this.logger.PrintMessage(a.ToString(), System.Drawing.Color.DarkOrange);
            /*if (this.itemSetUpgradeDescriptionHook != null)
            {
                returnValue = this.itemSetUpgradeDescriptionHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call item set upgrade description hook", System.Drawing.Color.Red);
            }*/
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
                    if (hookHandler.takeShopItemHook != null)
                    {
                        returnValue = hookHandler.takeShopItemHook.OriginalFunction(self, other, returnValue, argc, argv);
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
                    if (this.inventoryHandler.ShopSanity != ShopSetting.None && LocationUtil.GetLocationType() == LocationType.Shop)
                    {
                        if (conn.session != null)
                        {
                            LocationChecksPacket locationPacket = new();
                            if (this.inventoryHandler.ShopSanity == ShopSetting.Global)
                            {
                                locationPacket = new LocationChecksPacket { Locations = [conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, SHOP_POSITIONS[itemPos])] };

                            }
                            else if (this.inventoryHandler.ShopSanity == ShopSetting.Regional)
                            {
                                locationPacket = new LocationChecksPacket { Locations = [conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, LocationUtil.GetBaseLocation() + " " + SHOP_POSITIONS[itemPos])] };
                            }

                            if (conn.session.Locations.AllMissingLocations.Contains(locationPacket.Locations[0]))
                            {
                                MessageHandler.messageId.Enqueue(argv[0]->ToLong());
                            }

                            conn.session?.Socket.SendPacketAsync(locationPacket);

                            // Set the item cache to -1, so we create the right type of item, and then place it
                            
                            RValue items = new(self);
                            if (conn.isHost)
                            {
                                apItemPosition[itemPos] = -1;
                                *items["slots"]->Get(2)->Get(itemPos)->Get(1) = -1;
                                hookHandler.restockShopHook!.Enable();
                            }

                            // TODO: THIS IS TREATED AS A BINARY FLAG (FOR AT LEAST LOCAL PLAYERS) SO INSTEAD OF JUST SETTING TO 0, REMOVE THAT FLAG
                            // Make it so the item hasn't consumed their one per customer purchase
                            *items["storeSlotOPCBin"]->Get(itemPos) = 0;
                            *items["storeSlotUpgradeBin"]->Get(itemPos) = 0;

                        }

                        // TODO: Fix the width of item names
                        // TODO: Subtract user gold, and set price of AP items

                        return returnValue;
                    }
                }
            }

            if (hookHandler.takeShopItemHook != null)
            {
                returnValue = hookHandler.takeShopItemHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call take item hook", System.Drawing.Color.Red);
            }

            return returnValue;
        }

        // Creates and sets a new item when an AP shop item was bought
        internal RValue* RestockShop(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (this.inventoryHandler.isActive)
            {
                if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded))
                {
                    HookUtil.FindElementInLayer("InventoryItems", "slots", out var element);
                    var instance = ((CLayerInstanceElement*)element)->Instance;

                    RValue? buffer = null;
                    for (var i = 0; i < 9; i++)
                    {
                        if (rnsReloaded.FindValue(instance, "slots")->Get(2)->Get(i)->Get(1)->ToInt() == -1)
                        {
                            var newItemId = rnsReloaded.ExecuteScript("scr_itemsys_create_item", instance, other, [0, 0, 2]);
                            rnsReloaded.ExecuteScript("scr_itemsys_place_item_in_row", instance, other, [newItemId!.Value, 2]);
                            rnsReloaded.ExecuteScript("scr_itemsys_populate_loot_end", instance, other, []); // Makes it so the new item is highlightable

                            if (conn.isHost) // Should already be set up so its only host, but just in case
                            {
                                if (buffer.HasValue)
                                {
                                    rnsReloaded.networkUtils.addProtocolToBuffer("ap_shop", buffer.Value, i, apItemPosition[i], ItemUtil.cacheToItemId[i]);
                                } else
                                {
                                    buffer = rnsReloaded.networkUtils.createProtocolBuffer("ap_shop", i, apItemPosition[i], ItemUtil.cacheToItemId[i]);
                                }
                            }
                        }
                    }

                    *rnsReloaded.FindValue(instance, "storeRefreshStringWidths") = 1;
                    hookHandler.restockShopHook!.Disable();

                    if (buffer.HasValue)
                    {
                        rnsReloaded.networkUtils.sendProtocolBuffer(buffer.Value);
                    }
                }
            }

            if (hookHandler.restockShopHook != null)
            {
                returnValue = hookHandler.restockShopHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call restock shop hook", System.Drawing.Color.Red);
            }
            return returnValue;
        }

        // Determines which positions should be AP items and sets them to be repurchaseable
        internal RValue* SetupShop(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (this.inventoryHandler.isActive && conn.isHost) {
                for (var i = 0; i < 9; i++)
                {
                    UpdateApItemPositions(i);
                }
            }

            if (hookHandler.setupShopHook != null)
            {
                returnValue = hookHandler.setupShopHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call setup shop hook", System.Drawing.Color.Red);
            }

            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                for (var i = 0; i < 9; i++)
                {
                    if (ItemUtil.cacheToItemId[i] == 679)
                    {
                        *rnsReloaded.FindValue(self, "storeSlotHeal")->Get(i) = 1;
                        *rnsReloaded.FindValue(self, "storeSlotOPC")->Get(i) = 1;
                    }
                    else if (ItemUtil.cacheToItemId[i] == 680)
                    {

                        *rnsReloaded.FindValue(self, "storeSlotHeal")->Get(i) = 0;
                        *rnsReloaded.FindValue(self, "storeSlotOPC")->Get(i) = 0;
                    }
                    else if (i <= 4)
                    {
                        *rnsReloaded.FindValue(self, "storeSlotHeal")->Get(i) = 0;
                        *rnsReloaded.FindValue(self, "storeSlotOPC")->Get(i) = 1;
                    }
                    else if (i > 4)
                    {
                        *rnsReloaded.FindValue(self, "storeSlotUpgrade")->Get(i) = 1;
                        if (ItemUtil.cacheToItemId[i] >= ItemUtil.baseItemId && ItemUtil.cacheToItemId[i] <= ItemUtil.baseItemId + 2)
                        {
                            *rnsReloaded.FindValue(self, "storeSlotUpgradeBin")->Get(i) = 0;
                        }
                    }
                }
            }

            return returnValue;
        }

        // Given itemkeys determine which positions are AP items
        internal RValue* SendClientShop(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (this.inventoryHandler.isActive)
            {
                if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded))
                {
                    var buffer = argv[0];
                    for (var i = 0; i < 9; i++)
                    {
                        rnsReloaded.networkUtils.addProtocolToBuffer("ap_shop", *buffer, i, apItemPosition[i], ItemUtil.cacheToItemId[i]);
                    }
                }
            }

            if (hookHandler.setupClientShopHook != null)
            {
                returnValue = hookHandler.setupClientShopHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call setup shop hook", System.Drawing.Color.Red);
            }

            return returnValue;
        }

        internal void SetClientShop(RValue dsmap)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                var index = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", [dsmap, "index"])!.Value.ToInt();
                var locationId = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", [dsmap, "locationId"])!.Value.ToLong();
                var itemId = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", [dsmap, "itemId"])!.Value.ToLong();

                HookUtil.FindElementInLayer("InventoryItems", "slots", out var element);
                var instance = ((CLayerInstanceElement*)element)->Instance;
                RValue instanceValue = new(instance);

                *instanceValue["slots"]->Get(2)->Get(index)->Get(1) = -1;
                var newItemId = rnsReloaded.ExecuteScript("scr_itemsys_create_item", instance, null, [itemId, 0, 2]);
                rnsReloaded.ExecuteScript("scr_itemsys_place_item_in_row", instance, null, [newItemId!.Value, 2]);
                rnsReloaded.ExecuteScript("scr_itemsys_populate_loot_end", instance, null, []); // Makes it so the new item is highlightable

                apItemPosition[index] = locationId;
                ItemUtil.cacheToItemId[index] = itemId;

                *rnsReloaded.FindValue(instance, "storeRefreshStringWidths") = 1;

                if (ItemUtil.cacheToItemId[index] == 679)
                {
                    *instanceValue["storeSlotHeal"]->Get(index) = 1;
                    *instanceValue["storeSlotOPC"]->Get(index) = 1;
                }
                else if (ItemUtil.cacheToItemId[index] == 680)
                {

                    *instanceValue["storeSlotHeal"]->Get(index) = 0;
                    *instanceValue["storeSlotOPC"]->Get(index) = 0;
                }
                else if (index <= 4)
                {
                    *instanceValue["storeSlotHeal"]->Get(index) = 0;
                    *instanceValue["storeSlotOPC"]->Get(index) = 1;
                }
                else if (index > 4)
                { 
                    *instanceValue["storeSlotUpgrade"]->Get(index) = 1;
                    *instanceValue["storeSlotUpgradeBin"]->Get(index) = 0;
                }
            }
        }

        // Determines whether a client should actually take the item or not
        internal RValue* ClientTakeItem(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                var index = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", [*argv[0], "slotIndex"])!.Value.ToInt();

                // Don't take the item if the position is an ap item
                if (apItemPosition[index] != -1)
                {
                    // TODO: send host purchase
                    apItemPosition[index] = -1;
                    var buffer = rnsReloaded.networkUtils.createProtocolBuffer("ap_shop_client_buy", index);
                    rnsReloaded.networkUtils.sendProtocolBuffer(buffer.Value, [0]);
                    return returnValue;
                }
            }

            if (hookHandler.clientTakeShopItemHook != null)
            {
                returnValue = hookHandler.clientTakeShopItemHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call host purchase sync hook", System.Drawing.Color.Red);
            }

            return returnValue;
        }

        internal void ReceiveClientBuy(RValue dsmap)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                var index = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", [dsmap, "index"])!.Value.ToInt();

                
                HookUtil.FindElementInLayer("InventoryItems", "slots", out var element);
                var instance = ((CLayerInstanceElement*)element)->Instance;
                RValue instanceValue = new(instance);

                if (apItemPosition[index] != -1)
                {
                    this.logger.PrintMessage("got client buy index: " + index, System.Drawing.Color.Red);

                    apItemPosition[index] = -1;
                    *instanceValue["slots"]->Get(2)->Get(index)->Get(1) = -1;
                    hookHandler.restockShopHook!.Enable();
                }
            }
        }

        // After receiving the host shop, turn off the heal and upgrade restrictions
        internal RValue* TurnOffBuyRestrictions(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (hookHandler.populateStoreFromHostHook != null)
            {
                returnValue = hookHandler.populateStoreFromHostHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call host populate sync hook", System.Drawing.Color.Red);
            }

            if (inventoryHandler.isActive)
            {
                HookUtil.FindElementInLayer("InventoryItems", "slots", out var element);
                var instance = ((CLayerInstanceElement*)element)->Instance;
                RValue instanceValue = new(instance);

                if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
                {
                    *instanceValue["slots"]->Get(2)->Get(0)->Get(1) = -1;
                    var newItemId = rnsReloaded.ExecuteScript("scr_itemsys_create_item", instance, null, [ItemUtil.cacheToItemId[0], 0, 2]);
                    rnsReloaded.ExecuteScript("scr_itemsys_place_item_in_row", instance, null, [newItemId!.Value, 2]);

                    *instanceValue["slots"]->Get(2)->Get(1)->Get(1) = -1;
                    var newItemId2 = rnsReloaded.ExecuteScript("scr_itemsys_create_item", instance, null, [ItemUtil.cacheToItemId[1], 0, 2]);
                    rnsReloaded.ExecuteScript("scr_itemsys_place_item_in_row", instance, null, [newItemId2!.Value, 2]);
                    rnsReloaded.ExecuteScript("scr_itemsys_populate_loot_end", instance, null, []); // Makes it so the new item is highlightable

                    for (var i = 0; i < 9; i++)
                    {
                        *rnsReloaded.FindValue(instance, "storeRefreshStringWidths") = 1;

                        // TODO: RE-TURN THIS ON WHEN THE AP ITEM HAS BEEN BOUGHT
                        // TODO: LOOK TO INTEGRATE THIS WITH ITEM CREATION/PLACEMENT
                        if (ItemUtil.cacheToItemId[i] == 679)
                        {
                            *instanceValue["storeSlotHeal"]->Get(i) = 1;
                            *instanceValue["storeSlotOPC"]->Get(i) = 1;
                        }
                        else if (ItemUtil.cacheToItemId[i] == 680)
                        {

                            *instanceValue["storeSlotHeal"]->Get(i) = 0;
                            *instanceValue["storeSlotOPC"]->Get(i) = 0;
                        }
                        else if (i <= 4)
                        {
                            *instanceValue["storeSlotHeal"]->Get(i) = 0;
                            *instanceValue["storeSlotOPC"]->Get(i) = 1;
                        }
                        else if (i > 4)
                        {
                            *instanceValue["storeSlotUpgrade"]->Get(i) = 1;
                            *instanceValue["storeSlotUpgradeBin"]->Get(i) = 0;
                        }
                    }
                }
            }

            return returnValue;
        }
    }
}
