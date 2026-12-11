using Reloaded.Mod.Interfaces;
using RnSArchipelago.Connection;
using RnSArchipelago.Utils;
using RNSReloaded.Interfaces;
using RNSReloaded.Interfaces.Structs;

namespace RnSArchipelago.Game
{
    internal unsafe class RouteHandler
    {
        private readonly WeakReference<IRNSReloaded> rnsReloadedRef;
        private readonly ILogger logger;
        private readonly HookHandler hookHandler;
        private readonly InventoryHandler inventoryHandler;
        private readonly LocationHandler locationHandler;
        private readonly ArchipelagoConnection conn;

        internal string currentKingdomGroup = "";
        private string selectedKingdom = "";

        internal RouteHandler(WeakReference<IRNSReloaded> rnsReloadedRef, ILogger logger, HookHandler hookHandler,
            InventoryHandler inventoryHandler, LocationHandler locationHandler, ArchipelagoConnection conn)
        {
            this.rnsReloadedRef = rnsReloadedRef;
            this.logger = logger;
            this.hookHandler = hookHandler;
            this.inventoryHandler = inventoryHandler;
            this.locationHandler = locationHandler;
            this.conn = conn;

            this.inventoryHandler.UpdateHallwayOnItemRecieve += OnKingdomRecieve;
        }

        // Upon loading into the lobby for the first time, update the background to match the real first hallway
        internal RValue* UpdateBackground(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded) && (rnsReloaded.utils.GetGlobalVar("obLobbyType")->ToInt() == 3) && conn.isHost)
            {
                HookUtil.FindElementInLayer("RunMenu_Blocker", "stageNameKey", out var element);

                var instance = (CLayerInstanceElement*)element;
                RValue instanceValue = new(instance->Instance);

                var originalStartingHallway = instanceValue["hallkey"]->Get(0)->ToString();

                rnsReloaded.ExecuteScript("scr_hallwayprogress_choose_halls", instance->Instance, null, []);


                if (originalStartingHallway != instanceValue["hallkey"]->Get(0)->ToString())
                {
                    rnsReloaded.ExecuteScript("scr_hallwayprogress_change_stage", instance->Instance, null, []);
                }

                hookHandler.updateBackgroundHook?.Disable();
            }

            if (hookHandler.updateBackgroundHook != null)
            {
                returnValue = hookHandler.updateBackgroundHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call choose halls hook", System.Drawing.Color.Red);
            }

            return returnValue;
        }

        // Update the kingdoms we visit and the number of kingdoms we should be visiting
        internal void OnKingdomRecieve(bool currentHallwayPosAware = true)
        {
            if (conn.isHost)
            {
                UpdateRouteLength();

                UpdateRoute(currentHallwayPosAware);
            }
        }

        // End the route early if we arent allowed to continue
        private bool EndRouteEarly()
        {
            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {

                HookUtil.FindElementInLayer("RunMenu_Blocker", "hallkey", out var element);

                if (element == null)
                {
                    return false;
                }

                var instance = (CLayerInstanceElement*)element;
                RValue instanceValue = new(instance->Instance);

                var hallkey = instanceValue["hallkey"];

                var kingdoms = KingdomUtil.GetRunnableKingdoms(ref currentKingdomGroup);
                var maxVisitableKingdoms = kingdoms.Count;
                if (kingdoms.Contains("hw_outskirts"))
                {
                    maxVisitableKingdoms--;
                }
                if (kingdoms.Contains("hw_geode"))
                {
                    maxVisitableKingdoms--;
                }

                if (this.inventoryHandler.isProgressive)
                {
                    maxVisitableKingdoms = (int)Math.Min(maxVisitableKingdoms, this.inventoryHandler.ProgressiveRegions);
                }

                maxVisitableKingdoms = (int)Math.Min(maxVisitableKingdoms, this.inventoryHandler.maxKingdoms);

                var hallwayNumber =rnsReloaded.utils.GetGlobalVar("hallwayCurrent")->ToLong(); // 0 is Kingdom Outskirts / Crack in the Geode

                if (hallwayNumber < maxVisitableKingdoms)
                {
                    return false;
                }

                var currentPos = instanceValue["currentPos"];
                var notchNumber = instanceValue["notchNumber"];

                if (currentPos != null && notchNumber != null)
                {
                    // Check to see if we are at the last notch in the hallway
                    if (currentPos->ToInt() == notchNumber->ToInt() - 1)
                    {
                        if (hallwayNumber == maxVisitableKingdoms)
                        {
                            if (inventoryHandler.isProgressive)
                            {
                                if (inventoryHandler.ProgressiveRegions < maxVisitableKingdoms + 1)
                                {
                                    this.logger.PrintMessage("Ending route early as there is not enough progressive regions", System.Drawing.Color.Red);
                                    return true;
                                }
                            }

                            if (maxVisitableKingdoms < this.inventoryHandler.maxKingdoms)
                            {
                                this.logger.PrintMessage("Ending route early as there is not enough kingdoms recieved", System.Drawing.Color.Red);
                                return true;
                            }

                            if (inventoryHandler.run_type == InventoryHandler.RunTypeSetting.Kingdom)
                            {
                                if (!(inventoryHandler.AvailableKingdoms.HasFlag(InventoryHandler.KingdomFlags.The_Pale_Keep) && hallkey->Get(maxVisitableKingdoms + 1)->ToString() == "hw_keep")) // Might not need the secondary condition, but keeping it as safegaurd
                                {
                                    this.logger.PrintMessage("Ending route early as The Pale Keep has not been obtained", System.Drawing.Color.Red);
                                    return true;
                                }
                            }
                            else if (inventoryHandler.run_type == InventoryHandler.RunTypeSetting.Extra)
                            {
                                if (!(inventoryHandler.AvailableKingdoms.HasFlag(InventoryHandler.KingdomFlags.Looping_Hallway) && hallkey->Get(maxVisitableKingdoms + 1)->ToString() == "hw_darkhall"))
                                {
                                    this.logger.PrintMessage("Ending route early as Looping Hallway has not been obtained", System.Drawing.Color.Red);
                                    return true;
                                }
                            }
                            else if (inventoryHandler.run_type == InventoryHandler.RunTypeSetting.Combined)
                            {
                                if (!((inventoryHandler.AvailableKingdoms.HasFlag(InventoryHandler.KingdomFlags.The_Pale_Keep) && hallkey->Get(maxVisitableKingdoms + 1)->ToString() == "hw_keep") ||
                                    (inventoryHandler.AvailableKingdoms.HasFlag(InventoryHandler.KingdomFlags.Looping_Hallway) && hallkey->Get(maxVisitableKingdoms + 1)->ToString() == "hw_darkhall")))
                                {
                                    this.logger.PrintMessage("Ending route early as neither The Pale Keep nor Looping Hallway has not been obtained", System.Drawing.Color.Red);
                                    return true;
                                }
                            }
                            else if (inventoryHandler.run_type == InventoryHandler.RunTypeSetting.Either)
                            {
                                if (hallkey->Get(0)->ToString() == "hw_outskirts")
                                {
                                    if (!(inventoryHandler.AvailableKingdoms.HasFlag(InventoryHandler.KingdomFlags.The_Pale_Keep) && hallkey->Get(maxVisitableKingdoms + 1)->ToString() == "hw_keep"))
                                    {
                                        this.logger.PrintMessage("Ending route early as The Pale Keep has not been obtained", System.Drawing.Color.Red);
                                        return true;
                                    }
                                }
                                else if (hallkey->Get(0)->ToString() == "hw_geode")
                                {
                                    if (!(inventoryHandler.AvailableKingdoms.HasFlag(InventoryHandler.KingdomFlags.Looping_Hallway) && hallkey->Get(maxVisitableKingdoms + 1)->ToString() == "hw_darkhall"))
                                    {
                                        this.logger.PrintMessage("Ending route early as Looping Hallway has not been obtained", System.Drawing.Color.Red);
                                        return true;
                                    }
                                }
                            }
                        }
                        else if (hallwayNumber == maxVisitableKingdoms + 1)
                        {
                            if (inventoryHandler.isProgressive)
                            {
                                if (inventoryHandler.ProgressiveRegions < maxVisitableKingdoms + 2)
                                {
                                    this.logger.PrintMessage("Ending route early as there is not enough progressive regions", System.Drawing.Color.Red);
                                    return true;
                                }
                            }

                            if (inventoryHandler.run_type == InventoryHandler.RunTypeSetting.Kingdom)
                            {
                                if (!(inventoryHandler.AvailableKingdoms.HasFlag(InventoryHandler.KingdomFlags.Moonlit_Pinnacle) && hallkey->Get(maxVisitableKingdoms + 2)->ToString() == "hw_pinnacle")) // Might not need the secondary condition, but keeping it as safegaurd
                                {
                                    this.logger.PrintMessage("Ending route early as Moonlit Pinnacle has not been obtained", System.Drawing.Color.Red);
                                    return true;
                                }
                            }
                            else if (inventoryHandler.run_type == InventoryHandler.RunTypeSetting.Extra)
                            {
                                if (!(inventoryHandler.AvailableKingdoms.HasFlag(InventoryHandler.KingdomFlags.Reflecting_Pool) && hallkey->Get(maxVisitableKingdoms + 2)->ToString() == "hw_reflection"))
                                {
                                    this.logger.PrintMessage("Ending route early as Reflecting Pool has not been obtained", System.Drawing.Color.Red);
                                    return true;
                                }
                            }
                            else if (inventoryHandler.run_type == InventoryHandler.RunTypeSetting.Combined)
                            {
                                if (!((inventoryHandler.AvailableKingdoms.HasFlag(InventoryHandler.KingdomFlags.Moonlit_Pinnacle) && hallkey->Get(maxVisitableKingdoms + 2)->ToString() == "hw_pinnacle")
                                    || (inventoryHandler.AvailableKingdoms.HasFlag(InventoryHandler.KingdomFlags.Reflecting_Pool) && hallkey->Get(maxVisitableKingdoms + 2)->ToString() == "hw_reflection")))
                                {
                                    this.logger.PrintMessage("Ending route early as neither Moonlit Pinnacle nor Reflecting Pool has not been obtained", System.Drawing.Color.Red);
                                    return true;
                                }
                            }
                            else if (inventoryHandler.run_type == InventoryHandler.RunTypeSetting.Either)
                            {
                                if (hallkey->Get(0)->ToString() == "hw_outskirts")
                                {
                                    if (!(inventoryHandler.AvailableKingdoms.HasFlag(InventoryHandler.KingdomFlags.Moonlit_Pinnacle) && hallkey->Get(maxVisitableKingdoms + 2)->ToString() == "hw_pinnacle"))
                                    {
                                        this.logger.PrintMessage("Ending route early as Moonlit Pinnacle has not been obtained", System.Drawing.Color.Red);
                                        return true;
                                    }
                                }
                                else if (hallkey->Get(0)->ToString() == "hw_geode")
                                {
                                    if (!(inventoryHandler.AvailableKingdoms.HasFlag(InventoryHandler.KingdomFlags.Reflecting_Pool) && hallkey->Get(maxVisitableKingdoms + 2)->ToString() == "hw_reflection"))
                                    {
                                        this.logger.PrintMessage("Ending route early as Reflecting Pool has not been obtained", System.Drawing.Color.Red);
                                        return true;
                                    }
                                }
                            }
                        }
                    }
                }

            }
            return false;
        }

        // Update the route length to the maximum value value
        private void UpdateRouteLength()
        {
            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                HookUtil.FindElementInLayer("RunMenu_Blocker", "hallkey", out var element);

                if (element == null)
                {
                    return;
                }

                var instance = (CLayerInstanceElement*)element;
                RValue instanceValue = new(instance->Instance);

                var kingdoms = KingdomUtil.GetRunnableKingdoms(ref currentKingdomGroup);
                var maxCanRun = kingdoms.Count;
                if (kingdoms.Contains("hw_outskirts"))
                {
                    maxCanRun--;
                }
                if (kingdoms.Contains("hw_geode"))
                {
                    maxCanRun--;
                }
                maxCanRun = (int)Math.Min(maxCanRun, this.inventoryHandler.maxKingdoms);

                if (this.inventoryHandler.isProgressive)
                {
                    maxCanRun = (int)Math.Min(maxCanRun, this.inventoryHandler.ProgressiveRegions);
                }

                // Always add 3, so that we dont get the weird Shira visual glitch and account for outskirts
                *instanceValue["hallwayNumber"] = maxCanRun + 3;
            }
        }

        // Various functions that are needed to call before moving to the next notch
        internal RValue* MoveNext(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                if (this.inventoryHandler.isActive)
                {
                    HookUtil.FindElementInLayer("RunMenu_Blocker", "currentPos", out var element);
                    if (element != null)
                    {
                        RValue instance = ((CLayerInstanceElement*)element)->Instance;
                        var currentPos = instance["currentPos"]->ToLong(); // Wasn't playing well with IsEqualToNumeric
                        var hallwayPos = instance["hallwayPos"]->ToLong();

                        // Backup send location in case they disconnected during the fight
                        // First check is to prevent shop, second is general transitions, and last is final boss
                        if (currentPos != -1 && !(hallwayPos == this.inventoryHandler.maxKingdoms + 2 && currentPos == 0))
                        {
                            // TODO: Maybe disable on normal chests as it may be ideal to skip it if hinted it was useless
                            locationHandler.CompleteNotch();
                        }

                        // Show notch map and stop joining if the first notch is an AP treasuresphere
                        if (currentPos == 0 && hallwayPos == 0 && LocationUtil.GetLocationType((int)currentPos + 1) == LocationUtil.LocationType.SpecialChest)
                        {
                            *rnsReloaded.utils.GetGlobalVar("notchExHideMap") = 0;
                            // TODO: Stop the joining message, by finding the ui that includes the difficulty and first stage and switching its state (probably)
                        }
                    }

                    // Ends the route early if kingdom sanity is enabled, but not enough kingdoms are unlocked, or progressive kingdom count != maxKingdoms
                    if (EndRouteEarly())
                    {
                        rnsReloaded.ExecuteScript("scr_hallwayprogress_make_defeat", self, other, []);

                        return returnValue;
                    }
                }
            }
            if (hookHandler.endHallsHook != null)
            {
                returnValue = hookHandler.endHallsHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call end halls hook", System.Drawing.Color.Red);
            }

            return returnValue;
        }

        // Modify the route to take a route that corresponds to the kingdom order
        internal void ModifyRoute(int maxCanRun, InventoryHandler.KingdomFlags visitableKingdoms, bool currentHallwayPosAware)
        {
            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                HookUtil.FindElementInLayer("RunMenu_Blocker", "stageNameKey", out var element);

                var instance = (CLayerInstanceElement*)element;
                RValue instanceValue = new(instance->Instance);

                var unplacedKingdoms = KingdomUtil.GetRunnableKingdoms(ref currentKingdomGroup);

                var hallkey = instanceValue["hallkey"];
                var hallseed = instanceValue["hallseed"];
                var maxKingdoms = this.inventoryHandler.maxKingdoms;

                var currentHallwayPos = instanceValue["hallwayPos"]->ToInt();
                var currentPos = instanceValue["currentPos"]->ToInt();

                RValue protobuildBuffer = new();

                // Handle the 0th position
                if (!currentHallwayPosAware || currentHallwayPos < 0 || (currentPos <= 0 && currentHallwayPos == 0))
                {
                    // If we selected the starting hallway and contain that hallway set it
                    if ((selectedKingdom == "hw_outskirts" && unplacedKingdoms.Contains("hw_outskirts")) ||
                        (selectedKingdom == "hw_geode" && unplacedKingdoms.Contains("hw_geode")))
                    {
                        if (selectedKingdom == "hw_outskirts") {
                            KingdomUtil.SetHallwayValue(0, instanceValue, "hw_outskirts", 7, hallseed->Get(0)->ToDouble(), ref protobuildBuffer);
                        }
                        else
                        {
                            KingdomUtil.SetHallwayValue(0, instanceValue, "hw_geode", 9, hallseed->Get(0)->ToDouble(), ref protobuildBuffer);
                        }
                    }
                    // If we contain both, set it to the correct kingdom for the grouping if we can only visit one, otherwise weighted random
                    else if (unplacedKingdoms.Contains("hw_outskirts") && unplacedKingdoms.Contains("hw_geode"))
                    {
                        if (inventoryHandler.run_type == InventoryHandler.RunTypeSetting.Either)
                        {
                            if (currentKingdomGroup == "kingdom")
                            {
                                KingdomUtil.SetHallwayValue(0, instanceValue, "hw_outskirts", 7, hallseed->Get(0)->ToDouble(), ref protobuildBuffer);
                            }
                            else
                            {
                                KingdomUtil.SetHallwayValue(0, instanceValue, "hw_geode", 9, hallseed->Get(0)->ToDouble(), ref protobuildBuffer);
                            }
                        } else
                        {
                            int selectedIndex = KingdomUtil.GetWeightedKingdom(conn, ["hw_outskirts", "hw_geode"]);
                            KingdomUtil.SetHallwayValue(1, instanceValue, unplacedKingdoms[selectedIndex], selectedIndex == 0 ? 7 : 9, hallseed->Get(0)->ToDouble(), ref protobuildBuffer);
                        }
                    }
                    // Otherwise set it to the only visitble kingdom
                    else if (unplacedKingdoms.Contains("hw_outskirts"))
                    {
                        KingdomUtil.SetHallwayValue(0, instanceValue, "hw_outskirts", 7, hallseed->Get(0)->ToDouble(), ref protobuildBuffer);
                    }
                    else if (unplacedKingdoms.Contains("hw_geode"))
                    {
                        KingdomUtil.SetHallwayValue(0, instanceValue, "hw_geode", 9, hallseed->Get(0)->ToDouble(), ref protobuildBuffer);
                    }

                    // Generate the hallway data
                    if (hallkey->Get(0)->ToString().Equals("hw_outskirts"))
                    {
                        rnsReloaded.ExecuteScript("scr_hallwaygen_outskirts", instance->Instance, null, []);
                    }
                    else if (hallkey->Get(0)->ToString().Equals("hw_geode"))
                    {
                        rnsReloaded.ExecuteScript("scr_hallwaygen_geode", instance->Instance, null, []);
                    }

                    // Update the name
                    *instanceValue["stageNameRefresh"] = 1; // TODO: Probably safe to remove after UpdateBackground introduction, but keeping it for now just in case
                }

                unplacedKingdoms.Remove("hw_outskirts");
                unplacedKingdoms.Remove("hw_geode");

                if (maxCanRun == 0)
                {
                    return;
                }

                // Handle the 1st position, trying to encorporate their request
                if (currentHallwayPosAware && currentHallwayPos >= 1)
                {
                    unplacedKingdoms.Remove(hallkey->Get(1)->ToString());
                }
                else if (unplacedKingdoms.Contains(selectedKingdom))
                {
                    KingdomUtil.SetHallwayValue(1, instanceValue, selectedKingdom, 6, hallseed->Get(1)->ToDouble(), ref protobuildBuffer);
                    unplacedKingdoms.Remove(selectedKingdom);
                }
                else
                {
                    int selectedIndex = KingdomUtil.GetWeightedKingdom(conn, unplacedKingdoms);
                    KingdomUtil.SetHallwayValue(1, instanceValue, unplacedKingdoms[selectedIndex], 6, hallseed->Get(1)->ToDouble(), ref protobuildBuffer);
                    unplacedKingdoms.Remove(unplacedKingdoms[selectedIndex]);
                }

                int startingNewKingdomPosition = 2;

                // Perform initial limiting
                if (currentHallwayPosAware)
                {
                    // Remove kingdoms that are already placed for the list of possible kingdoms
                    for (var i = 2; i <= currentHallwayPos; i++)
                    {
                        unplacedKingdoms.Remove(hallkey->Get(i)->ToString());
                    }

                    // We've already handled pos 0 and 1, so we need to start at least at 2
                    startingNewKingdomPosition = Math.Max(currentHallwayPos + 1, 2);
                }

                // Assign the remaining kingdoms
                for (var i = startingNewKingdomPosition; i <= maxCanRun; i++)
                {
                    var availibleNthKingdoms = KingdomUtil.GetOrderedRunnableKingdoms(currentKingdomGroup, i).Intersect(unplacedKingdoms).ToList();
                    int selectedIndex = KingdomUtil.GetWeightedKingdom(conn, availibleNthKingdoms, true);

                    // Prioritize the kingdom of the correct order if there are checks remaining for that order
                    if (selectedIndex != -1)
                    {
                        KingdomUtil.SetHallwayValue(i, instanceValue, availibleNthKingdoms[selectedIndex], 6, hallseed->Get(i)->ToDouble(), ref protobuildBuffer);
                        unplacedKingdoms.Remove(availibleNthKingdoms[selectedIndex]);
                    }
                    else
                    {
                        selectedIndex = KingdomUtil.GetWeightedKingdom(conn, unplacedKingdoms);
                        KingdomUtil.SetHallwayValue(i, instanceValue, unplacedKingdoms[selectedIndex], 6, hallseed->Get(i)->ToDouble(), ref protobuildBuffer);
                        unplacedKingdoms.Remove(unplacedKingdoms[selectedIndex]);
                    }
                }

                // Place the last 2 where they need to be, if they are visitable 
                var isProgressive = this.inventoryHandler.isProgressive;
                if (maxCanRun == maxKingdoms && (!isProgressive || this.inventoryHandler.ProgressiveRegions >= maxKingdoms + 1))
                {
                    var groupping = KingdomUtil.GetLastTwoGrouping(currentKingdomGroup, this.inventoryHandler.run_type, visitableKingdoms,
                        InventoryHandler.KingdomFlags.The_Pale_Keep, InventoryHandler.KingdomFlags.Looping_Hallway);

                    if (currentHallwayPosAware && currentHallwayPos >= maxKingdoms + 1)
                    {
                        // Keep the already placed kingdom
                    }
                    else if (groupping == 1) // Options led to just kingdom
                    {
                        KingdomUtil.SetHallwayValue(maxCanRun + 1, instanceValue, "hw_keep", 0, hallseed->Get(maxCanRun + 1)->ToDouble(), ref protobuildBuffer);
                    }
                    else if (groupping == 2) // Options led to just extra
                    {
                        KingdomUtil.SetHallwayValue(maxCanRun + 1, instanceValue, "hw_darkhall", 13, hallseed->Get(maxCanRun + 1)->ToDouble(), ref protobuildBuffer);
                    }
                    else if (groupping == 3) // Option is combined
                    {
                        List<string> kingdoms = ["hw_keep", "hw_darkhall"];

                        var kingdom = KingdomUtil.GetLastTwoCombinedKingdom(conn, kingdoms, selectedKingdom, visitableKingdoms,
                            InventoryHandler.KingdomFlags.The_Pale_Keep, InventoryHandler.KingdomFlags.Looping_Hallway);

                        var subimg = selectedKingdom == "hw_keep" ? 0 : 13;

                        KingdomUtil.SetHallwayValue(maxCanRun + 1, instanceValue, kingdom, subimg, hallseed->Get(maxCanRun + 1)->ToDouble(), ref protobuildBuffer);
                    }
                }

                if (maxCanRun == maxKingdoms && (!isProgressive || this.inventoryHandler.ProgressiveRegions >= maxKingdoms + 2))
                {
                    var groupping = KingdomUtil.GetLastTwoGrouping(currentKingdomGroup, this.inventoryHandler.run_type, visitableKingdoms,
                        InventoryHandler.KingdomFlags.Moonlit_Pinnacle, InventoryHandler.KingdomFlags.Reflecting_Pool);

                    if (currentHallwayPosAware && currentHallwayPos >= maxKingdoms + 2)
                    {
                        // Keep the already placed kingdom
                    }
                    else if (groupping == 1) // Options led to just kingdom
                    {
                        KingdomUtil.SetHallwayValue(maxCanRun + 2, instanceValue, "hw_pinnacle", 0, hallseed->Get(maxCanRun + 2)->ToDouble(), ref protobuildBuffer);
                    }
                    else if (groupping == 2) // Options led to just extra
                    {
                        KingdomUtil.SetHallwayValue(maxCanRun + 2, instanceValue, "hw_reflection", 13, hallseed->Get(maxCanRun + 2)->ToDouble(), ref protobuildBuffer);
                    }
                    else if (groupping == 3) // Option is combined
                    {
                        List<string> kingdoms = ["hw_pinnacle", "hw_reflection"];

                        var kingdom = KingdomUtil.GetLastTwoCombinedKingdom(conn, kingdoms, selectedKingdom, visitableKingdoms,
                            InventoryHandler.KingdomFlags.Moonlit_Pinnacle, InventoryHandler.KingdomFlags.Reflecting_Pool);

                        var subimg = selectedKingdom == "hw_pinnacle" ? 0 : 13;

                        KingdomUtil.SetHallwayValue(maxCanRun + 2, instanceValue, kingdom, subimg, hallseed->Get(maxCanRun + 2)->ToDouble(), ref protobuildBuffer);
                    }
                }

                if (protobuildBuffer.Type != RValueType.Undefined)
                {
                    rnsReloaded.networkUtils.addProtocolToBuffer("ap_hallway_length", protobuildBuffer, *instanceValue["hallwayNumber"]);
                    rnsReloaded.networkUtils.sendProtocolBuffer(protobuildBuffer);
                }
            }
        }

        // Update the route from the start or from the current position + 1
        internal void UpdateRoute(bool currentHallwayPosAware)
        {
            this.logger.PrintMessage("Updating route", System.Drawing.Color.DarkOrange);

            var visitableKingdoms = this.inventoryHandler.AvailableKingdoms;

            var kingdoms = KingdomUtil.GetRunnableKingdoms(ref currentKingdomGroup);
            var maxCanRun = kingdoms.Count;
            if (kingdoms.Contains("hw_outskirts"))
            {
                maxCanRun--;
            }
            if (kingdoms.Contains("hw_geode"))
            {
                maxCanRun--;
            }
            maxCanRun = (int)Math.Min(maxCanRun, this.inventoryHandler.maxKingdoms);

            if (this.inventoryHandler.isProgressive)
            {
                maxCanRun = (int)Math.Min(maxCanRun, this.inventoryHandler.ProgressiveRegions);
            }

            this.logger.PrintMessage("Main Kingdoms Route length: " + maxCanRun, System.Drawing.Color.DarkOrange);

            ModifyRoute(maxCanRun, visitableKingdoms, currentHallwayPosAware);
        }

        // Create the route such that you only visit kingdoms you are allowed to with your settings and items combo
        internal RValue* CreateRoute(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded) && (rnsReloaded.utils.GetGlobalVar("obLobbyType")->ToInt() == 3))
            {
                
                if (hookHandler.chooseHallsHook != null)
                {
                    returnValue = hookHandler.chooseHallsHook.OriginalFunction(self, other, returnValue, argc, argv);
                }
                else
                {
                    this.logger.PrintMessage("Unable to call choose halls hook", System.Drawing.Color.Red);
                }

                // TODO: MOVE THIS BEFORE THE ORIGINAL FUNCTION CALL, BUT NEED TO FIGURE OUT HOW TO LET CLIENT NOT CRASH ON HOST LOBBY RESTART
                if (!conn.isHost)
                {
                    RValue buffer = new();
                    conn.RequestSync("ap_hallway", rnsReloaded.FindGlobalValue("clientOwnId")->ToInt(), ref buffer);
                    rnsReloaded.networkUtils.sendProtocolBuffer(buffer, 0);
                    return returnValue;
                }

                // Get the user selected kingdom
                var lobbyKingdom = LobbySettingsHandler.GetSelectedKingdom();
                var mapKingdom = MapHandler.GetSelectedKingdom(rnsReloadedRef);

                if (!lobbyKingdom.Equals(""))
                {
                    selectedKingdom = lobbyKingdom;
                }
                else if (!mapKingdom.Equals(""))
                {
                    selectedKingdom = mapKingdom;
                } else
                {
                    HookUtil.FindElementInLayer("RunMenu_Blocker", "stageNameKey", out var element);

                    var instance = (CLayerInstanceElement*)element;
                    RValue instanceValue = new(instance->Instance);
                    var hallkey = instanceValue["hallkey"];

                    selectedKingdom = hallkey->Get(1)->ToString();
                }

                if (inventoryHandler.GetKingdomKingdomsAvailable().Contains(selectedKingdom))
                {
                    currentKingdomGroup = "kingdom";
                } else if (inventoryHandler.GetExtraKingdomsAvailable().Contains(selectedKingdom))
                {
                    currentKingdomGroup = "extra";
                }

                if (this.inventoryHandler.isActive)
                {
                    OnKingdomRecieve(false);
                }

                return returnValue;
            }
            
            if (hookHandler.chooseHallsHook != null)
            {
                returnValue = hookHandler.chooseHallsHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call choose halls hook", System.Drawing.Color.Red);
            }

            return returnValue;
        }

        // When creating the buffer to send the client a route, append our information so that it will always be right
        internal RValue* SendClientRoute(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (hookHandler.receiveHallsHook != null)
            {
                returnValue = hookHandler.receiveHallsHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call client receive halls hook", System.Drawing.Color.Red);
            }

            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded) && (rnsReloaded.utils.GetGlobalVar("obLobbyType")->ToInt() == 3) && conn.isHost)
            {
                conn.SendHallwayData(ref *argv[0]);
                conn.SendNotchData(ref *argv[0]);
            }
            return returnValue;
        }

        // Stop client from overriding recieved xsubimg info
        internal RValue* StopXSubimg(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (hookHandler.stopXSubimgHook != null)
            {
                if (conn.session == null || conn.isHost)
                {
                    returnValue = hookHandler.stopXSubimgHook.OriginalFunction(self, other, returnValue, argc, argv);
                } else if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded))
                {
                    var currentPos = rnsReloaded.FindValue(self, "currentPos")->ToInt();

                    if (currentPos != 0)
                    {
                        returnValue = hookHandler.stopXSubimgHook.OriginalFunction(self, other, returnValue, argc, argv);
                    }
                }
            }
            else
            {
                this.logger.PrintMessage("Unable to call xsubimg hook", System.Drawing.Color.Red);
            }

            return returnValue;
        }
    }
}
