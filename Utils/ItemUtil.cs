using Reloaded.Mod.Interfaces;
using RnSArchipelago.Game;
using RNSReloaded.Interfaces;
using RNSReloaded.Interfaces.Structs;

namespace RnSArchipelago.Utils
{
    internal unsafe static class ItemUtil
    {
        internal static WeakReference<IRNSReloaded> rnsReloadedRef = null!;
        internal static ILogger logger = null!;
        internal static HookHandler hookHandler = null!;

        internal static long baseItemId = -1;
        internal static readonly long[] cacheToItemId = new long[9];

        // Update the archipelago items mod data
        internal static RValue* SetupArchipelagoItems(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (hookHandler.setupItemsHook != null)
            {
                returnValue = hookHandler.setupItemsHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                logger.PrintMessage("Unable to call setup items hook", System.Drawing.Color.Red);
            }

            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                var modInfo = rnsReloaded.utils.GetGlobalVar("modInfo");
                var foundMod = false;
                var modInfoLength = modInfo->ArrayLength();
                for (var i = 0; i < modInfoLength; i++)
                {
                    var entry = modInfo->Get(i);
                    if (entry->Get(0)->ToString() == "ArchipelagoItems")
                    {
                        *entry->Get(4) = "Archipelago Items";

                        *entry->Get(5) = "Loot Items,";

                        *entry->Get(8) = 1; // Enabled
                        *entry->Get(10) = 0; // 'Workshop'

                        foundMod = true;

                        break;
                    }
                }

                if (!foundMod)
                {
                    logger.PrintMessage("Unable to find archipelago items mod", System.Drawing.Color.Red);
                }
            }

            return returnValue;
        }

        // After applying mod settings in game, ensure the archipelago items mod is enabled
        internal static RValue* EnableArchipelagoItems(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (hookHandler.enableModHook != null)
            {
                returnValue = hookHandler.enableModHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                logger.PrintMessage("Unable to call enable mod hook", System.Drawing.Color.Red);
            }

            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                var modInfo = rnsReloaded.utils.GetGlobalVar("modInfo");
                var modInfoLength = modInfo->ArrayLength();
                for (var i = 0; i < modInfoLength; i++)
                {
                    var entry = modInfo->Get(i);
                    if (entry->Get(0)->ToString() == "ArchipelagoItems")
                    {
                        *entry->Get(8) = 1; // Enabled

                        return returnValue;
                    }
                }
            }

            return returnValue;
        }

        // Get the ingame item id for the first archipelago item
        internal static RValue* GetItems(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                if (rnsReloaded.GetString(argv[0]).Contains("ArchipelagoItems"))
                {
                    baseItemId = rnsReloaded.FindValue(self, "item_data_entry_max")->ToLong() + 1;
                }
            }

            if (hookHandler.itemGetHook != null)
            {
                returnValue = hookHandler.itemGetHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                logger.PrintMessage("Unable to call item get hook", System.Drawing.Color.Red);
            }

            return returnValue;
        }
    }
}
