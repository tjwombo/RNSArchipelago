using Reloaded.Mod.Interfaces;
using RnSArchipelago.Connection;
using RnSArchipelago.Utils;
using RNSReloaded.Interfaces;
using RNSReloaded.Interfaces.Structs;
using static RnSArchipelago.Types.Enums;

namespace RnSArchipelago.Game
{
    internal unsafe class HallwayHandler
    {
        private readonly WeakReference<IRNSReloaded> rnsReloadedRef;
        private readonly ILogger logger;
        private readonly HookHandler hookHandler;
        private readonly InventoryHandler inventoryHandler;
        private readonly ArchipelagoConnection conn;

        internal string currentKingdomGroup = "";
        private string selectedKingdom = "";
        private bool shouldUpdateRoute = false;

        internal HallwayHandler(WeakReference<IRNSReloaded> rnsReloadedRef, ILogger logger, HookHandler hookHandler,
            InventoryHandler inventoryHandler, ArchipelagoConnection conn)
        {
            this.rnsReloadedRef = rnsReloadedRef;
            this.logger = logger;
            this.hookHandler = hookHandler;
            this.inventoryHandler = inventoryHandler;
            this.conn = conn;

            this.inventoryHandler.UpdateHallwayOnItemRecieve += OnKingdomRecieve;

            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {

                hookHandler.clientHallwayCallback = rnsReloaded.networkUtils.addProtocolDefinition("ap_hallway", HallwayUtil.ReceiveHostHallway,
                    new("index", TypeToProtobuildType.U8, 0),
                    new("hallkey", TypeToProtobuildType.String, ""),
                    new("subimg", TypeToProtobuildType.U8, 0),
                    new("seed", TypeToProtobuildType.F64, 0)
                );

                hookHandler.clientHallwayLengthCallback = rnsReloaded.networkUtils.addProtocolDefinition("ap_hallway_length", HallwayUtil.SetHallwayLength,
                    new NetworkArgs("hallwayNumber", TypeToProtobuildType.U8, 0)
                );
            }
        }

        // Update the background for the starting kingdom when the run starts
        internal RValue* ChangeStartingKingdom(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                HookUtil.FindElementInLayer("RunMenu_Blocker", "stageNameKey", out var element);
                var instance = ((CLayerInstanceElement*)element)->Instance;

                // TODO: FIND A CALL THIS ON JOIN AFTER ITEM RECEIVING FOR HOST
                rnsReloaded.ExecuteScript("scr_hallwayprogress_change_stage", instance, null, []);
            }

            if (hookHandler.changeStartingKingdomBackgroundScriptHook != null)
            {
                returnValue = hookHandler.changeStartingKingdomBackgroundScriptHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call run start hook", System.Drawing.Color.Red);
            }

            return returnValue;
        }

        // TODO: CANT SEEM TO ACTUALLY MODIFY THE END SCREEN KINGDOM POSITIONS
        internal RValue* ModifyEndScreenIcons(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                if (this.inventoryHandler.isActive)
                {
                    RValue a = new(self);
                    //this.logger.PrintMessage(rnsReloaded.GetString(&a), System.Drawing.Color.DarkOrange);

                    //this.logger.PrintMessage(HookUtil.PrintHook(rnsReloaded, "end", self, returnValue, argc, argv), System.Drawing.Color.DarkOrange);
                    //this.fixEndIconsHook.Disable();
                    HookUtil.FindLayer("RunMenu_Squares", out var layer);
                    //this.logger.PrintMessage(layer->Elements.Count + "", System.Drawing.Color.DarkOrange);

                    CLayerElementBase* hallway = layer->Elements.First;
                    if (layer != null)
                    {
                        //this.logger.PrintMessage("not null: " + layer->Elements.Count, System.Drawing.Color.DarkOrange);
                        //RValue a = new(self);
                        //this.logger.PrintMessage(rnsReloaded.GetString(&a), System.Drawing.Color.DarkOrange);
                        hallway = layer->Elements.First;
                        while (hallway != null)
                        {
                            var instance = (CLayerInstanceElement*)hallway;
                            RValue instanceValue = new(instance->Instance);


                            var seed = rnsReloaded.FindValue((&instanceValue)->Object, "potY");
                            if (seed != null && seed->ToString() != "unset")
                            {
                                //this.logger.PrintMessage(rnsReloaded.GetString(seed) + "", System.Drawing.Color.RebeccaPurple);
                                //ModifyElementVariable(rnsReloaded, hallway, "potY", ModificationType.ModifyArray, [0, 400]);
                                //this.logger.PrintMessage(rnsReloaded.GetString(seed) + "", System.Drawing.Color.RebeccaPurple);
                                //RValue b = new(self);
                                //this.logger.PrintMessage(rnsReloaded.GetString(&b), System.Drawing.Color.DarkOrange);

                                if (hookHandler.fixEndIconsHook != null)
                                {
                                    returnValue = hookHandler.fixEndIconsHook.OriginalFunction(self, other, returnValue, argc, argv);
                                }
                                else
                                {
                                    this.logger.PrintMessage("Unable to call fix end icons hook", System.Drawing.Color.Red);
                                }
                                return returnValue;
                            }
                            //break;
                            //}
                            hallway = hallway->Next;
                        }
                    }
                }
            }

            if (hookHandler.fixEndIconsHook != null)
            {
                returnValue = hookHandler.fixEndIconsHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call fix end icons hook", System.Drawing.Color.Red);
            }

            return returnValue;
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
        internal void OnKingdomRecieve()
        {
            if (conn.isHost)
            {
                shouldUpdateRoute = true;
            }
        }

        // End the route early if we arent allowed to continue
        internal bool ShouldEndRouteEarly()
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

                var kingdoms = HallwayUtil.GetRunnableKingdoms(ref currentKingdomGroup);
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

                var hallwayNumber = rnsReloaded.utils.GetGlobalVar("hallwayCurrent")->ToLong(); // 0 is Kingdom Outskirts / Crack in the Geode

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

                            if (inventoryHandler.run_type == RunTypeSetting.Kingdom)
                            {
                                if (!(inventoryHandler.AvailableKingdoms.HasFlag(KingdomFlags.The_Pale_Keep) && hallkey->Get(maxVisitableKingdoms + 1)->ToString() == "hw_keep")) // Might not need the secondary condition, but keeping it as safegaurd
                                {
                                    this.logger.PrintMessage("Ending route early as The Pale Keep has not been obtained", System.Drawing.Color.Red);
                                    return true;
                                }
                            }
                            else if (inventoryHandler.run_type == RunTypeSetting.Extra)
                            {
                                if (!(inventoryHandler.AvailableKingdoms.HasFlag(KingdomFlags.Looping_Hallway) && hallkey->Get(maxVisitableKingdoms + 1)->ToString() == "hw_darkhall"))
                                {
                                    this.logger.PrintMessage("Ending route early as Looping Hallway has not been obtained", System.Drawing.Color.Red);
                                    return true;
                                }
                            }
                            else if (inventoryHandler.run_type == RunTypeSetting.Combined)
                            {
                                if (!((inventoryHandler.AvailableKingdoms.HasFlag(KingdomFlags.The_Pale_Keep) && hallkey->Get(maxVisitableKingdoms + 1)->ToString() == "hw_keep") ||
                                    (inventoryHandler.AvailableKingdoms.HasFlag(KingdomFlags.Looping_Hallway) && hallkey->Get(maxVisitableKingdoms + 1)->ToString() == "hw_darkhall")))
                                {
                                    this.logger.PrintMessage("Ending route early as neither The Pale Keep nor Looping Hallway has not been obtained", System.Drawing.Color.Red);
                                    return true;
                                }
                            }
                            else if (inventoryHandler.run_type == RunTypeSetting.Either)
                            {
                                if (hallkey->Get(0)->ToString() == "hw_outskirts")
                                {
                                    if (!(inventoryHandler.AvailableKingdoms.HasFlag(KingdomFlags.The_Pale_Keep) && hallkey->Get(maxVisitableKingdoms + 1)->ToString() == "hw_keep"))
                                    {
                                        this.logger.PrintMessage("Ending route early as The Pale Keep has not been obtained", System.Drawing.Color.Red);
                                        return true;
                                    }
                                }
                                else if (hallkey->Get(0)->ToString() == "hw_geode")
                                {
                                    if (!(inventoryHandler.AvailableKingdoms.HasFlag(KingdomFlags.Looping_Hallway) && hallkey->Get(maxVisitableKingdoms + 1)->ToString() == "hw_darkhall"))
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

                            if (inventoryHandler.run_type == RunTypeSetting.Kingdom)
                            {
                                if (!(inventoryHandler.AvailableKingdoms.HasFlag(KingdomFlags.Moonlit_Pinnacle) && hallkey->Get(maxVisitableKingdoms + 2)->ToString() == "hw_pinnacle")) // Might not need the secondary condition, but keeping it as safegaurd
                                {
                                    this.logger.PrintMessage("Ending route early as Moonlit Pinnacle has not been obtained", System.Drawing.Color.Red);
                                    return true;
                                }
                            }
                            else if (inventoryHandler.run_type == RunTypeSetting.Extra)
                            {
                                if (!(inventoryHandler.AvailableKingdoms.HasFlag(KingdomFlags.Reflecting_Pool) && hallkey->Get(maxVisitableKingdoms + 2)->ToString() == "hw_reflection"))
                                {
                                    this.logger.PrintMessage("Ending route early as Reflecting Pool has not been obtained", System.Drawing.Color.Red);
                                    return true;
                                }
                            }
                            else if (inventoryHandler.run_type == RunTypeSetting.Combined)
                            {
                                if (!((inventoryHandler.AvailableKingdoms.HasFlag(KingdomFlags.Moonlit_Pinnacle) && hallkey->Get(maxVisitableKingdoms + 2)->ToString() == "hw_pinnacle")
                                    || (inventoryHandler.AvailableKingdoms.HasFlag(KingdomFlags.Reflecting_Pool) && hallkey->Get(maxVisitableKingdoms + 2)->ToString() == "hw_reflection")))
                                {
                                    this.logger.PrintMessage("Ending route early as neither Moonlit Pinnacle nor Reflecting Pool has not been obtained", System.Drawing.Color.Red);
                                    return true;
                                }
                            }
                            else if (inventoryHandler.run_type == RunTypeSetting.Either)
                            {
                                if (hallkey->Get(0)->ToString() == "hw_outskirts")
                                {
                                    if (!(inventoryHandler.AvailableKingdoms.HasFlag(KingdomFlags.Moonlit_Pinnacle) && hallkey->Get(maxVisitableKingdoms + 2)->ToString() == "hw_pinnacle"))
                                    {
                                        this.logger.PrintMessage("Ending route early as Moonlit Pinnacle has not been obtained", System.Drawing.Color.Red);
                                        return true;
                                    }
                                }
                                else if (hallkey->Get(0)->ToString() == "hw_geode")
                                {
                                    if (!(inventoryHandler.AvailableKingdoms.HasFlag(KingdomFlags.Reflecting_Pool) && hallkey->Get(maxVisitableKingdoms + 2)->ToString() == "hw_reflection"))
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

                var kingdoms = HallwayUtil.GetRunnableKingdoms(ref currentKingdomGroup);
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

        // Modify the route to take a route that corresponds to the kingdom order
        internal void ModifyRoute(int maxCanRun, KingdomFlags visitableKingdoms, bool currentHallwayPosAware)
        {
            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                UpdateRouteLength();

                HookUtil.FindElementInLayer("RunMenu_Blocker", "stageNameKey", out var element);

                var instance = (CLayerInstanceElement*)element;
                RValue instanceValue = new(instance->Instance);

                var unplacedKingdoms = HallwayUtil.GetRunnableKingdoms(ref currentKingdomGroup);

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
                        if (selectedKingdom == "hw_outskirts")
                        {
                            HallwayUtil.SetHallwayValue(0, instanceValue, "hw_outskirts", 7, hallseed->Get(0)->ToDouble(), ref protobuildBuffer);
                        }
                        else
                        {
                            HallwayUtil.SetHallwayValue(0, instanceValue, "hw_geode", 9, hallseed->Get(0)->ToDouble(), ref protobuildBuffer);
                        }
                    }
                    // If we contain both, set it to the correct kingdom for the grouping if we can only visit one, otherwise weighted random
                    else if (unplacedKingdoms.Contains("hw_outskirts") && unplacedKingdoms.Contains("hw_geode"))
                    {
                        if (inventoryHandler.run_type == RunTypeSetting.Either)
                        {
                            if (currentKingdomGroup == "kingdom")
                            {
                                HallwayUtil.SetHallwayValue(0, instanceValue, "hw_outskirts", 7, hallseed->Get(0)->ToDouble(), ref protobuildBuffer);
                            }
                            else
                            {
                                HallwayUtil.SetHallwayValue(0, instanceValue, "hw_geode", 9, hallseed->Get(0)->ToDouble(), ref protobuildBuffer);
                            }
                        }
                        else
                        {
                            int selectedIndex = HallwayUtil.GetWeightedKingdom(conn, ["hw_outskirts", "hw_geode"]);
                            HallwayUtil.SetHallwayValue(1, instanceValue, unplacedKingdoms[selectedIndex], selectedIndex == 0 ? 7 : 9, hallseed->Get(0)->ToDouble(), ref protobuildBuffer);
                        }
                    }
                    // Otherwise set it to the only visitble kingdom
                    else if (unplacedKingdoms.Contains("hw_outskirts"))
                    {
                        HallwayUtil.SetHallwayValue(0, instanceValue, "hw_outskirts", 7, hallseed->Get(0)->ToDouble(), ref protobuildBuffer);
                    }
                    else if (unplacedKingdoms.Contains("hw_geode"))
                    {
                        HallwayUtil.SetHallwayValue(0, instanceValue, "hw_geode", 9, hallseed->Get(0)->ToDouble(), ref protobuildBuffer);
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
                    HallwayUtil.SetHallwayValue(1, instanceValue, selectedKingdom, 6, hallseed->Get(1)->ToDouble(), ref protobuildBuffer);
                    unplacedKingdoms.Remove(selectedKingdom);
                }
                else
                {
                    int selectedIndex = HallwayUtil.GetWeightedKingdom(conn, unplacedKingdoms);
                    HallwayUtil.SetHallwayValue(1, instanceValue, unplacedKingdoms[selectedIndex], 6, hallseed->Get(1)->ToDouble(), ref protobuildBuffer);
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
                    var availibleNthKingdoms = HallwayUtil.GetOrderedRunnableKingdoms(currentKingdomGroup, i).Intersect(unplacedKingdoms).ToList();
                    int selectedIndex = HallwayUtil.GetWeightedKingdom(conn, availibleNthKingdoms, true);

                    // Prioritize the kingdom of the correct order if there are checks remaining for that order
                    if (selectedIndex != -1)
                    {
                        HallwayUtil.SetHallwayValue(i, instanceValue, availibleNthKingdoms[selectedIndex], 6, hallseed->Get(i)->ToDouble(), ref protobuildBuffer);
                        unplacedKingdoms.Remove(availibleNthKingdoms[selectedIndex]);
                    }
                    else
                    {
                        selectedIndex = HallwayUtil.GetWeightedKingdom(conn, unplacedKingdoms);
                        HallwayUtil.SetHallwayValue(i, instanceValue, unplacedKingdoms[selectedIndex], 6, hallseed->Get(i)->ToDouble(), ref protobuildBuffer);
                        unplacedKingdoms.Remove(unplacedKingdoms[selectedIndex]);
                    }
                }

                // Place the last 2 where they need to be, if they are visitable 
                var isProgressive = this.inventoryHandler.isProgressive;
                if (maxCanRun == maxKingdoms && (!isProgressive || this.inventoryHandler.ProgressiveRegions >= maxKingdoms + 1))
                {
                    var groupping = HallwayUtil.GetLastTwoGrouping(currentKingdomGroup, this.inventoryHandler.run_type, visitableKingdoms, KingdomFlags.The_Pale_Keep, KingdomFlags.Looping_Hallway);

                    if (currentHallwayPosAware && currentHallwayPos >= maxKingdoms + 1)
                    {
                        // Keep the already placed kingdom
                    }
                    else if (groupping == 1) // Options led to just kingdom
                    {
                        HallwayUtil.SetHallwayValue(maxCanRun + 1, instanceValue, "hw_keep", 0, hallseed->Get(maxCanRun + 1)->ToDouble(), ref protobuildBuffer);
                    }
                    else if (groupping == 2) // Options led to just extra
                    {
                        HallwayUtil.SetHallwayValue(maxCanRun + 1, instanceValue, "hw_darkhall", 13, hallseed->Get(maxCanRun + 1)->ToDouble(), ref protobuildBuffer);
                    }
                    else if (groupping == 3) // Option is combined
                    {
                        List<string> kingdoms = ["hw_keep", "hw_darkhall"];

                        var kingdom = HallwayUtil.GetLastTwoCombinedKingdom(conn, kingdoms, selectedKingdom, visitableKingdoms, KingdomFlags.The_Pale_Keep, KingdomFlags.Looping_Hallway);

                        var subimg = selectedKingdom == "hw_keep" ? 0 : 13;

                        HallwayUtil.SetHallwayValue(maxCanRun + 1, instanceValue, kingdom, subimg, hallseed->Get(maxCanRun + 1)->ToDouble(), ref protobuildBuffer);
                    }
                }

                if (maxCanRun == maxKingdoms && (!isProgressive || this.inventoryHandler.ProgressiveRegions >= maxKingdoms + 2))
                {
                    var groupping = HallwayUtil.GetLastTwoGrouping(currentKingdomGroup, this.inventoryHandler.run_type, visitableKingdoms, KingdomFlags.Moonlit_Pinnacle, KingdomFlags.Reflecting_Pool);

                    if (currentHallwayPosAware && currentHallwayPos >= maxKingdoms + 2)
                    {
                        // Keep the already placed kingdom
                    }
                    else if (groupping == 1) // Options led to just kingdom
                    {
                        HallwayUtil.SetHallwayValue(maxCanRun + 2, instanceValue, "hw_pinnacle", 0, hallseed->Get(maxCanRun + 2)->ToDouble(), ref protobuildBuffer);
                    }
                    else if (groupping == 2) // Options led to just extra
                    {
                        HallwayUtil.SetHallwayValue(maxCanRun + 2, instanceValue, "hw_reflection", 13, hallseed->Get(maxCanRun + 2)->ToDouble(), ref protobuildBuffer);
                    }
                    else if (groupping == 3) // Option is combined
                    {
                        List<string> kingdoms = ["hw_pinnacle", "hw_reflection"];

                        var kingdom = HallwayUtil.GetLastTwoCombinedKingdom(conn, kingdoms, selectedKingdom, visitableKingdoms, KingdomFlags.Moonlit_Pinnacle, KingdomFlags.Reflecting_Pool);

                        var subimg = selectedKingdom == "hw_pinnacle" ? 0 : 13;

                        HallwayUtil.SetHallwayValue(maxCanRun + 2, instanceValue, kingdom, subimg, hallseed->Get(maxCanRun + 2)->ToDouble(), ref protobuildBuffer);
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

            var kingdoms = HallwayUtil.GetRunnableKingdoms(ref currentKingdomGroup);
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
                }
                else
                {
                    HookUtil.FindElementInLayer("RunMenu_Blocker", "stageNameKey", out var element);

                    var instance = (CLayerInstanceElement*)element;
                    RValue instanceValue = new(instance->Instance);
                    var hallkey = instanceValue["hallkey"];

                    selectedKingdom = hallkey->Get(1)->ToString();
                }

                if (inventoryHandler.GetAvailableKingdomHallways().Contains(selectedKingdom))
                {
                    currentKingdomGroup = "kingdom";
                }
                else if (inventoryHandler.GetAvailableExtraHallways().Contains(selectedKingdom))
                {
                    currentKingdomGroup = "extra";
                }

                if (this.inventoryHandler.isActive)
                {
                    UpdateRoute(false);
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

        // If accounting for shira bug, make hallways and hallwaylength aggree on size
        internal RValue* UpdateDeathLengthOnDeath(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded) && (rnsReloaded.utils.GetGlobalVar("obLobbyType")->ToInt() == 3))
            {
                HookUtil.FindElementInLayer("RunMenu_Blocker", "hallkey", out var element);

                var instance = (CLayerInstanceElement*)element;
                RValue instanceValue = new(instance->Instance);

                var hallways = instanceValue["hallkey"];
                for (var i = rnsReloaded.ArrayGetLength(hallways)!.Value.ToInt() + 1; i <= inventoryHandler.maxKingdoms + 3; i++)
                {
                    HallwayUtil.SetHallwayValue(i, instanceValue, "", 0, 0);
                }

            }

            if (hookHandler.updateDeathRouteLength != null)
            {
                returnValue = hookHandler.updateDeathRouteLength.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call defeat setup hook", System.Drawing.Color.Red);
            }

            return returnValue;
        }

        internal RValue* UpdateRouteOnKingdomReceive(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (hookHandler.receiveApRouteItem != null)
            {
                returnValue = hookHandler.receiveApRouteItem.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call defeat setup hook", System.Drawing.Color.Red);
            }

            if (shouldUpdateRoute && (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded) && (rnsReloaded.utils.GetGlobalVar("obLobbyType")->ToInt() == 3)))
            {
                UpdateRoute(true);
                shouldUpdateRoute = false;
            }

            return returnValue;
        }
    }
}
