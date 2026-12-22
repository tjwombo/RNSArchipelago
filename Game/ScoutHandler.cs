using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Models;
using Reloaded.Mod.Interfaces;
using RnSArchipelago.Connection;
using RNSReloaded.Interfaces;
using RNSReloaded.Interfaces.Structs;
using static RnSArchipelago.Types.Enums;

namespace RnSArchipelago.Game
{
    internal unsafe class ScoutHandler
    {
        private readonly WeakReference<IRNSReloaded> rnsReloadedRef;
        private readonly ILogger logger;
        private readonly HookHandler hookHandler;
        private readonly InventoryHandler inventoryHandler;
        private ArchipelagoConnection conn = null!;

        internal Dictionary<string, Dictionary<long, ScoutedItemInfo>> chestContents = [];
        internal Dictionary<string, Dictionary<long, ScoutedItemInfo>> shopContents = [];

        internal ScoutHandler(WeakReference<IRNSReloaded> rnsReloadedRef, ILogger logger, HookHandler hookHandler, InventoryHandler inventoryHandler)
        {
            this.rnsReloadedRef = rnsReloadedRef;
            this.logger = logger;
            this.hookHandler = hookHandler;
            this.inventoryHandler = inventoryHandler;
        }

        internal void SetConn(ArchipelagoConnection conn)
        {
            this.conn = conn;
        }

        // Add the task to the chest dictionary and create the new task for the next location
        private Task<Dictionary<long, ScoutedItemInfo>> SetChestLocationAndStartNext(Task<Dictionary<long, ScoutedItemInfo>> task, string oldLocation, string newLocation)
        {

            chestContents[oldLocation] = task.Result;
            task.Dispose();

            var locations = TreasuresphereHandler.CHEST_POSITIONS.Select(x => conn.session!.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, newLocation + " " + x)).ToArray();

            return conn.session!.Locations.ScoutLocationsAsync(HintCreationPolicy.None, locations);
        }

        // Scout all the items in the current chest and then start scouting the shop items
        internal void GetArchipelagoChestItemInfo()
        {
            if (conn.session != null)
            {
                var locations = TreasuresphereHandler.CHEST_POSITIONS.Select(x => conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, "Crack in the Geode Chest 1 " + x)).ToArray();

                // Have to chain them like this, otherwise the task doesn't get set properly
                conn.session.Locations.ScoutLocationsAsync(HintCreationPolicy.None, locations).ContinueWith((task) =>
                {
                    return SetChestLocationAndStartNext(task, "Crack in the Geode Chest 1", "Kingdom Outskirts Chest 1");
                }).Unwrap().ContinueWith((task) =>
                {
                    return SetChestLocationAndStartNext(task, "Kingdom Outskirts Chest 1", "Crack in the Geode Chest 2");
                }).Unwrap().ContinueWith((task) =>
                {
                    return SetChestLocationAndStartNext(task, "Crack in the Geode Chest 2", "Kingdom Outskirts Chest 2");
                }).Unwrap().ContinueWith((task) =>
                {
                    return SetChestLocationAndStartNext(task, "Kingdom Outskirts Chest 2", "Scholar's Nest Chest");
                }).Unwrap().ContinueWith((task) =>
                {
                    return SetChestLocationAndStartNext(task, "Scholar's Nest Chest", "King's Arsenal Chest");
                }).Unwrap().ContinueWith((task) =>
                {
                    return SetChestLocationAndStartNext(task, "King's Arsenal Chest", "Red Darkhouse Chest");
                }).Unwrap().ContinueWith((task) =>
                {
                    return SetChestLocationAndStartNext(task, "Red Darkhouse Chest", "Emerald Lakeside Chest");
                }).Unwrap().ContinueWith((task) =>
                {
                    return SetChestLocationAndStartNext(task, "Emerald Lakeside Chest", "Churchmouse Streets Chest");
                }).Unwrap().ContinueWith((task) =>
                {
                    return SetChestLocationAndStartNext(task, "Churchmouse Streets Chest", "The Pale Keep Chest");
                }).Unwrap().ContinueWith((task) =>
                {
                    return SetChestLocationAndStartNext(task, "The Pale Keep Chest", "Darkhouse Depths Chest");
                }).Unwrap().ContinueWith((task) =>
                {
                    return SetChestLocationAndStartNext(task, "Darkhouse Depths Chest", "Subterra Sanctum Chest");
                }).Unwrap().ContinueWith((task) =>
                {
                    return SetChestLocationAndStartNext(task, "Subterra Sanctum Chest", "Atelier Aurum Chest");
                }).Unwrap().ContinueWith((task) =>
                {
                    return SetChestLocationAndStartNext(task, "Atelier Aurum Chest", "Looping Hallway Chest");
                }).Unwrap().ContinueWith((task) =>
                {

                    chestContents["Looping Hallway Chest"] = task.Result;

                    GetArchipelagoShopItemInfo();
                });
            }
        }

        // Add the task to the shop dictionary and create the new task for the next location
        private Task<Dictionary<long, ScoutedItemInfo>> SetShopLocationAndStartNext(Task<Dictionary<long, ScoutedItemInfo>> task, string oldLocation, string newLocation)
        {

            shopContents[oldLocation] = task.Result;
            task.Dispose();


            var locations = ShopHandler.SHOP_POSITIONS.Select(x => conn.session!.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, newLocation + " " + x)).ToArray();

            return conn.session!.Locations.ScoutLocationsAsync(HintCreationPolicy.None, locations);
        }

        // Scout all the items in the current shop
        internal void GetArchipelagoShopItemInfo()
        {
            long[] locations = [];

            if (conn.session != null)
            {
                if (inventoryHandler.ShopSanity == ShopSetting.Global)
                {
                    locations = ShopHandler.SHOP_POSITIONS.Select(x => conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, x)).ToArray();
                    shopContents["global"] = conn.session.Locations.ScoutLocationsAsync(HintCreationPolicy.None, locations).Result;
                }
                else if (inventoryHandler.ShopSanity == ShopSetting.Regional)
                {
                    locations = ShopHandler.SHOP_POSITIONS.Select(x => conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, "Scholar's Nest Shop " + x)).ToArray();

                    // Have to chain them like this, otherwise the task doesn't get set properly
                    conn.session.Locations.ScoutLocationsAsync(HintCreationPolicy.None, locations).ContinueWith((task) =>
                    {
                        return SetShopLocationAndStartNext(task, "Scholar's Nest Shop", "King's Arsenal Shop");
                    }).Unwrap().ContinueWith((task) =>
                    {
                        return SetShopLocationAndStartNext(task, "King's Arsenal Shop", "Red Darkhouse Shop");
                    }).Unwrap().ContinueWith((task) =>
                    {
                        return SetShopLocationAndStartNext(task, "Red Darkhouse Shop", "Emerald Lakeside Shop");
                    }).Unwrap().ContinueWith((task) =>
                    {
                        return SetShopLocationAndStartNext(task, "Emerald Lakeside Shop", "Churchmouse Streets Shop");
                    }).Unwrap().ContinueWith((task) =>
                    {
                        return SetShopLocationAndStartNext(task, "Churchmouse Streets Shop", "The Pale Keep Shop");
                    }).Unwrap().ContinueWith((task) =>
                    {
                        return SetShopLocationAndStartNext(task, "The Pale Keep Shop", "Darkhouse Depths Shop");
                    }).Unwrap().ContinueWith((task) =>
                    {
                        return SetShopLocationAndStartNext(task, "Darkhouse Depths Shop", "Subterra Sanctum Shop");
                    }).Unwrap().ContinueWith((task) =>
                    {
                        return SetShopLocationAndStartNext(task, "Subterra Sanctum Shop", "Atelier Aurum Shop");
                    }).Unwrap().ContinueWith((task) =>
                    {
                        return SetShopLocationAndStartNext(task, "Atelier Aurum Shop", "Looping Hallway Shop");
                    }).Unwrap().ContinueWith((task) =>
                    {
                        shopContents["Looping Hallway Shop"] = task.Result;
                    });
                }

            }
        }
    }
}
