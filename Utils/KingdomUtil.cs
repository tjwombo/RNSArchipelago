using RnSArchipelago.Connection;
using RnSArchipelago.Game;
using RNSReloaded.Interfaces;
using RNSReloaded.Interfaces.Structs;

namespace RnSArchipelago.Utils
{
    internal static class KingdomUtil
    {
        internal static WeakReference<IRNSReloaded> rnsReloadedRef = null!;
        internal static InventoryHandler inventoryHandler = null!;
        internal static Random rand = new();

        internal static void ResetRandom()
        {
            rand = new Random(inventoryHandler?.seed?.GetHashCode() ?? default);
        }

        // Gets the kingdoms you can visit for your run, excluding the ending hallways
        internal static List<string> GetRunnableKingdoms(ref string currentKingdomGroup)
        {
            if (inventoryHandler.RunType == InventoryHandler.RunTypeSetting.Combined)
            {
                return inventoryHandler.GetCombinedKingdomsAvailable();
            }
            else if (inventoryHandler.RunType == InventoryHandler.RunTypeSetting.Kingdom)
            {
                return inventoryHandler.GetKingdomKingdomsAvailable();
            }
            else if (inventoryHandler.RunType == InventoryHandler.RunTypeSetting.Extra)
            {
                return inventoryHandler.GetExtraKingdomsAvailable();
            }
            else if (inventoryHandler.RunType == InventoryHandler.RunTypeSetting.Either)
            {
                List<string> kingdoms;

                // Try our tab and if nothing is found go to the other tab
                if (currentKingdomGroup == "kingdom")
                {
                    kingdoms = inventoryHandler.GetKingdomKingdomsAvailable();
                    if (kingdoms.Count > 0)
                    {
                        currentKingdomGroup = "kingdom";
                        return kingdoms;
                    }
                    kingdoms = inventoryHandler.GetExtraKingdomsAvailable();
                    currentKingdomGroup = "extra";
                    return kingdoms;
                }
                else if (currentKingdomGroup == "extra")
                {
                    kingdoms = inventoryHandler.GetExtraKingdomsAvailable();
                    if (kingdoms.Count > 0)
                    {
                        currentKingdomGroup = "extra";
                        return kingdoms;
                    }

                    kingdoms = inventoryHandler.GetKingdomKingdomsAvailable();
                    currentKingdomGroup = "kingdom";
                    return kingdoms;
                }
                // Otherwise default to assuming it was a kingdom tab
                else
                {
                    kingdoms = inventoryHandler.GetKingdomKingdomsAvailable();
                    if (kingdoms.Count > 0)
                    {
                        currentKingdomGroup = "kingdom";
                        return kingdoms;
                    }

                    kingdoms = inventoryHandler.GetExtraKingdomsAvailable();
                    currentKingdomGroup = "extra";
                    return kingdoms;
                }
            }

            return [];
        }

        // Gets the kingdoms you can visit for your run at a given kingdom order, excluding the ending hallways
        internal static List<string> GetOrderedRunnableKingdoms(string currentKingdomGroup, int n)
        {
            if (inventoryHandler.RunType == InventoryHandler.RunTypeSetting.Combined)
            {
                return inventoryHandler.GetCombinedKingdomsAvailable(n);
            }
            else if (inventoryHandler.RunType == InventoryHandler.RunTypeSetting.Kingdom || (inventoryHandler.run_type == InventoryHandler.RunTypeSetting.Extra && currentKingdomGroup == "kingdom"))
            {
                return inventoryHandler.GetKingdomKingdomsAvailable(n);
            }
            else if (inventoryHandler.RunType == InventoryHandler.RunTypeSetting.Extra || (inventoryHandler.run_type == InventoryHandler.RunTypeSetting.Extra && currentKingdomGroup == "extra"))
            {
                return inventoryHandler.GetExtraKingdomsAvailable(n);
            }

            return [];
        }

        private static readonly string[] locationSuffix = [" Battle 1", " Battle 2", " Battle 3", " Chest", " Boss"];
        private static readonly int baseLocationWeight = 1;
        private static readonly int goalToKillWeight = 50;
        private static readonly int chestLocationWeight = 5;
        private static readonly int shopLocationWeight = 5;
        private static readonly int classLocationModifier = 30;

        // Return the index of the kingdom that is chosen weighted randomly prioritizing kingdoms with more checks remaining
        internal static int GetWeightedKingdom(ArchipelagoConnection conn, List<string> kingdoms, bool isOrderedCheck = false)
        {
            if (kingdoms.Count == 0)
            {
                return -1;
            }

            if (conn.session != null)
            {
                var locations = conn.session.Locations.AllMissingLocations;
                var characters = HookUtil.GetClass();

                var weights = new int[kingdoms.Count];
                double sum = 0;

                // Assign weights for each kingdom
                for (var i = 0; i < kingdoms.Count; i++)
                {
                    var kingdom = InventoryHandler.KingdomNotchToLocationName(kingdoms[i]);

                    // Add weights for each of the standard locations
                    for (var j = 0; j < locationSuffix.Length; j++)
                    {
                        if (locations.Contains(conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, kingdom + locationSuffix[j])))
                        {
                            weights[i] += baseLocationWeight;
                            sum += baseLocationWeight;
                        }

                        foreach (var character in characters)
                        {
                            if (character != "")
                            {
                                if (locations.Contains(conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, kingdom + locationSuffix[j] + " - " + character)))
                                {
                                    weights[i] += baseLocationWeight * classLocationModifier;
                                    sum += baseLocationWeight * classLocationModifier;
                                }
                            }
                        }
                    }

                    // Chest for chest item positions
                    for (var j = 0; j < LocationHandler.CHEST_POSITIONS.Length; j++)
                    {
                        if (locations.Contains(conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, kingdom + " Chest " + LocationHandler.CHEST_POSITIONS[j])))
                        {
                            weights[i] += chestLocationWeight;
                            sum += chestLocationWeight;
                        }
                    }

                    // Check for regional shop item positions
                    for (var j = 0; j < LocationHandler.SHOP_POSITIONS.Length; j++)
                    {
                        if (locations.Contains(conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, kingdom + " Chest " + LocationHandler.SHOP_POSITIONS[j])))
                        {
                            weights[i] += shopLocationWeight;
                            sum += shopLocationWeight;
                        }
                    }

                    // Check for Shira/Witch
                    if (kingdom == "Shira" || kingdom == "Witch")
                    {
                        if (locations.Contains(conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, kingdom)))
                        {
                            weights[i] += baseLocationWeight;
                            sum += baseLocationWeight;
                        }

                        // Only account for the character check if we still need kills and that class has a location
                        foreach (var character in characters)
                        {
                            if (character != "")
                            {

                                if ((inventoryHandler.Goal == InventoryHandler.GoalSetting.Shira || inventoryHandler.Goal == InventoryHandler.GoalSetting.Both) &&
                                    kingdom == "Shira" && inventoryHandler.shira_victories.Count < inventoryHandler.shiraKills)
                                {
                                    if (locations.Contains(conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, "Shira - " + character)))
                                    {
                                        weights[i] += goalToKillWeight * classLocationModifier;
                                        sum += goalToKillWeight * classLocationModifier;
                                    }
                                }
                                else if ((inventoryHandler.Goal == InventoryHandler.GoalSetting.Witch || inventoryHandler.Goal == InventoryHandler.GoalSetting.Both) &&
                                    kingdom == "Witch" && inventoryHandler.witch_victories.Count < inventoryHandler.witchKills)
                                {
                                    if (locations.Contains(conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, "Witch - " + character)))
                                    {
                                        weights[i] += goalToKillWeight * classLocationModifier;
                                        sum += goalToKillWeight * classLocationModifier;
                                    }
                                }
                            }
                        }
                    }
                }

                // If there are no checks remaining for any of the kingdoms, choose a random one
                if (sum == 0)
                {
                    if (isOrderedCheck)
                    {
                        return -1;
                    }
                    return rand.Next(kingdoms.Count);
                }
                else
                {
                    double value = rand.NextDouble();

                    for (var i = 0; i < kingdoms.Count; i++)
                    {
                        if (weights.Take(i + 1).Sum() / sum >= value)
                        {
                            return i;
                        }
                    }
                }
            }
            return 0;
        }

        // Get what kingdom setting should be considered with the current options and items
        internal static int GetLastTwoGrouping(string currentKingdomGroup, InventoryHandler.RunTypeSetting run_type, InventoryHandler.KingdomFlags visitableKingdoms, 
            InventoryHandler.KingdomFlags kingdomFlag, InventoryHandler.KingdomFlags extraFlag)
        {
            if ((visitableKingdoms & kingdomFlag) != 0 &&
                (run_type == InventoryHandler.RunTypeSetting.Kingdom || (run_type == InventoryHandler.RunTypeSetting.Either && currentKingdomGroup == "kingdom")))
            {
                return 1;
            }
            else if ((visitableKingdoms & extraFlag) != 0 &&
                run_type == InventoryHandler.RunTypeSetting.Extra || (run_type == InventoryHandler.RunTypeSetting.Either && currentKingdomGroup == "extra"))
            {
                return 2;
            }
            else if (run_type == InventoryHandler.RunTypeSetting.Combined)
            {
                return 3;
            }
            return -1;
        }

        // Get the kingdom from our current items
        internal static string GetLastTwoCombinedKingdom(ArchipelagoConnection conn, List<string> kingdoms, string selectedKingdom, InventoryHandler.KingdomFlags visitableKingdoms,
            InventoryHandler.KingdomFlags kingdomFlag, InventoryHandler.KingdomFlags extraFlag)
        {
            if ((visitableKingdoms & kingdomFlag) != 0 && (visitableKingdoms & extraFlag) != 0)
            {
                if (kingdoms.Contains(selectedKingdom))
                {
                    return selectedKingdom;
                }
                else
                {
                    int selectedIndex = KingdomUtil.GetWeightedKingdom(conn, kingdoms);
                    return kingdoms[selectedIndex];
                }
            }
            else if ((visitableKingdoms & kingdomFlag) != 0)
            {
                return kingdoms[0];
            }
            else if ((visitableKingdoms & extraFlag) != 0)
            {
                return kingdoms[1];
            }
            return "";
        }

        // Set the hallway value and update the buffer with that value
        internal static unsafe void SetHallwayValue(int index, RValue instanceValue, string hallValue, int hallsubimgValue, double hallseedValue, ref RValue buffer)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                if (hallseedValue == 0)
                {
                    hallseedValue = rand.Next();
                }

                SetHallwayValue(index, instanceValue, hallValue, hallsubimgValue, hallseedValue);

                if (buffer.Type != RValueType.Undefined)
                {
                    rnsReloaded.networkUtils.addProtocolToBuffer("ap_hallway", buffer, index, hallValue, hallsubimgValue, hallseedValue);
                }
                else
                {
                    buffer = rnsReloaded.networkUtils.createProtocolBuffer("ap_hallway", index, hallValue, hallsubimgValue, hallseedValue)!.Value;
                }
            }
        }

        // Updates the hallkey, hallsubimg, and hallseed for a given index, while making sure the array has enough entries to modify that index
        // The arrays will have an extra +2, once past default length, to mock having the penultimate and ultimate hallway placed (for early shira purposes, which i dont think is a problem anymore, but keeping anyways)
        internal static unsafe void SetHallwayValue(int index, RValue instanceValue, string hallValue, int hallsubimgValue, double hallseedValue)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                // Add to the hallkey, if we are unable to place it
                var hallkey = instanceValue["hallkey"];
                var hallkeyLength = hallkey->ArrayLength();
                if (hallkeyLength < index + 1)
                {
                    var endArray = new RValue[(index + 1) - hallkeyLength + 1]; // first +1 is to turn 0-based index into length, second is to account for array_push
                    endArray[0] = *hallkey;
                    rnsReloaded.ExecuteCodeFunction("array_push", null, null, endArray);
                }

                // Hallway icons
                var hallsubimg = instanceValue["hallsubimg"];
                var hallsubimgLength = hallsubimg->ArrayLength();
                if (hallsubimgLength < index + 1)
                {
                    var endArray = new RValue[(index + 1) - hallsubimgLength + 1];
                    endArray[0] = *hallsubimg;
                    rnsReloaded.ExecuteCodeFunction("array_push", null, null, endArray);
                }

                // Hallway seed
                var hallseed = instanceValue["hallseed"];
                var hallseedLength = hallseed->ArrayLength();
                if (hallseedLength < index + 1)
                {
                    var endArray = new RValue[(index + 1) - hallseedLength + 1];
                    endArray[0] = *hallseed;
                    rnsReloaded.ExecuteCodeFunction("array_push", null, null, endArray);    
                }

                // Set the values
                *hallkey->Get(index) = hallValue;
                *hallsubimg->Get(index) = hallsubimgValue;
                *hallseed->Get(index) = hallseedValue;
            }
        }

        internal static unsafe void SetSubimg(RValue dsmap)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                var index = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", null, null, [dsmap, "index"])!.Value.ToInt();
                var value = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", null, null, [dsmap, "value"])!.Value.ToInt();

                HookUtil.FindElementInLayer("RunMenu_Blocker", "stageNameKey", out var element);

                var instance = ((CLayerInstanceElement*)element)->Instance;
                var subimg = rnsReloaded.FindValue(instance, "xSubimg");

                *subimg->Get(index) = value;
            }
        }

        internal static unsafe void SetHallwayLength(RValue dsmap)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                var hallwayNumber = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", null, null, [dsmap, "hallwayNumber"])!.Value.ToInt();

                HookUtil.FindElementInLayer("RunMenu_Blocker", "hallkey", out var element);

                var instance = (CLayerInstanceElement*)element;
                RValue instanceValue = new(instance->Instance);

                *instanceValue["hallwayNumber"] = hallwayNumber;
            }
        }

        internal static unsafe void SetNotchValue(int notchNumber, int type, string dataKey, long seed = 0, int flags = 0, int subimgValue = -1)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                HookUtil.FindElementInLayer("RunMenu_Blocker", "stageNameKey", out var element);

                var instance = ((CLayerInstanceElement*)element)->Instance;

                var currentPos = rnsReloaded.FindValue(instance, "currentPos")->ToLong();
                if (currentPos == -1)
                {
                    currentPos = 0;
                }

                var notches = rnsReloaded.FindValue(instance, "notches");
                var subimg = rnsReloaded.FindValue(instance, "xSubimg");

                var notch = new RValue([0, "", 0, 0]);
                // If we are updating an index that is farther than we currently have allocated, insert those missing ones plus the one related to our index
                for (int i = subimg->ArrayLength(); i < notchNumber; i++)
                {
                    rnsReloaded.ExecuteCodeFunction("array_push", instance, null, [*notches, notch]);

                    rnsReloaded.ExecuteCodeFunction("array_push", instance, null, [*subimg, 0]);

                    *rnsReloaded.FindValue(instance, "notchNumber") = rnsReloaded.FindValue(instance, "notchNumber")->ToInt() + 1;


                }
                var newNotch = new RValue([type, dataKey, seed, flags]);
                *notches->Get(notchNumber) = newNotch;

                if (subimgValue != -1)
                {
                    *subimg->Get(notchNumber) = subimgValue;
                }
            }
        }

        // Update the hallway
        internal static unsafe void ReceiveHostHallway(RValue dsmap)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                var index = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", null, null, [dsmap, "index"])!.Value.ToInt();
                var hallway = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", null, null, [dsmap, "hallkey"])!.Value.ToString();
                var subimg = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", null, null, [dsmap, "subimg"])!.Value.ToInt();
                var seed = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", null, null, [dsmap, "seed"])!.Value.ToDouble();

                HookUtil.FindElementInLayer("RunMenu_Blocker", "stageNameKey", out var element);

                var instance = (CLayerInstanceElement*)element;
                RValue instanceValue = new(instance->Instance);

                var hallkey = instanceValue["hallkey"];

                SetHallwayValue(index, instanceValue, hallway, subimg, seed);

                if (instanceValue["hallwayPos"]->ToInt() == 0 && instanceValue["currentPos"]->ToInt() <= 0)
                {
                    if (hallway.ToString() == "hw_outskirts")
                    {
                        rnsReloaded.ExecuteScript("scr_hallwayprogress_change_stage", instance->Instance, null, []);
                        *instanceValue["stageName"] = "Kingdom\r\nOutskirts"; // TODO: MAKE SURE THIS WORKS FOR MAC, BECAUSE THIS IS APPARANTLY A WINDOWS THING AND MAKE IT BETTER
                        *instanceValue["stageKey"] = 1;
                    }
                    else if (hallway.ToString() == "hw_geode")
                    {
                        rnsReloaded.ExecuteScript("scr_hallwayprogress_change_stage", instance->Instance, null, []);
                        *instanceValue["stageName"] = "Crack in\r\nthe Geode";
                        *instanceValue["stageKey"] = 9;
                    }
                }
            }
        }

        internal static unsafe void ReceiveHostNotch(RValue dsmap)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                var notchNumber = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", null, null, [dsmap, "notchNumber"])!.Value.ToInt();
                var type = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", null, null, [dsmap, "type"])!.Value.ToInt();
                var dataKey = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", null, null, [dsmap, "dataKey"])!.Value.ToString();
                var seed = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", null, null, [dsmap, "seed"])!.Value.ToLong();
                var flags = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", null, null, [dsmap, "flags"])!.Value.ToInt();
                var subimgValue = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", null, null, [dsmap, "subimgValue"])!.Value.ToInt();

                SetNotchValue(notchNumber, type, dataKey, seed, flags, subimgValue);

            }
        }

    }
}
