using Reloaded.Mod.Interfaces;
using RnSArchipelago.Connection;
using RnSArchipelago.Utils;
using RNSReloaded.Interfaces;
using RNSReloaded.Interfaces.Structs;
using static RnSArchipelago.Types.Enums;

namespace RnSArchipelago.Game
{
    internal unsafe class NotchHandler
    {
        private readonly WeakReference<IRNSReloaded> rnsReloadedRef;
        private readonly ILogger logger;
        private readonly HookHandler hookHandler;
        private readonly InventoryHandler inventoryHandler;
        private readonly HallwayHandler hallwayHandler;
        private TreasuresphereHandler treasuresphereHandler = null!;
        private readonly ArchipelagoConnection conn;

        internal NotchHandler(WeakReference<IRNSReloaded> rnsReloadedRef, ILogger logger, HookHandler hookHandler,
            InventoryHandler inventoryHandler, HallwayHandler hallwayHandler, ArchipelagoConnection conn)
        {
            this.rnsReloadedRef = rnsReloadedRef;
            this.logger = logger;
            this.hookHandler = hookHandler;
            this.inventoryHandler = inventoryHandler;
            this.hallwayHandler = hallwayHandler;
            this.conn = conn;

            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {

                hookHandler.clientSubimgCallback = rnsReloaded.networkUtils.addProtocolDefinition("ap_set_subimg", HallwayUtil.SetSubimg,
                    new("index", TypeToProtobuildType.U8, 0),
                    new("value", TypeToProtobuildType.U8, 0)
                );

                hookHandler.clientNotchCallback = rnsReloaded.networkUtils.addProtocolDefinition("ap_notch", HallwayUtil.ReceiveHostNotch,
                    new("notchNumber", TypeToProtobuildType.U8, 0),
                    new("type", TypeToProtobuildType.U8, 0),
                    new("dataKey", TypeToProtobuildType.String, ""),
                    new("seed", TypeToProtobuildType.F64, 0),
                    new("flags", TypeToProtobuildType.U8, 0),
                    new("subimgValue", TypeToProtobuildType.U8, -1)
                );
            }
        }

        internal void SetTreasuresphereHandler(TreasuresphereHandler treasuresphereHandler)
        {
            this.treasuresphereHandler = treasuresphereHandler;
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
                            CompleteNotch();
                        }

                        // Show notch map and stop joining if the first notch is an AP treasuresphere
                        if (currentPos == 0 && hallwayPos == 0 && LocationUtil.GetLocationType((int)currentPos + 1) == LocationType.SpecialChest)
                        {
                            *rnsReloaded.utils.GetGlobalVar("notchExHideMap") = 0;
                            // TODO: Stop the joining message, by finding the ui that includes the difficulty and first stage and switching its state (probably)
                        }
                    }

                    // Ends the route early if kingdom sanity is enabled, but not enough kingdoms are unlocked, or progressive kingdom count != maxKingdoms
                    if (hallwayHandler.ShouldEndRouteEarly())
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



        // Stop client from overriding recieved xsubimg info
        internal RValue* StopXSubimg(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (hookHandler.stopXSubimgHook != null)
            {
                if (conn.session == null || conn.isHost)
                {
                    returnValue = hookHandler.stopXSubimgHook.OriginalFunction(self, other, returnValue, argc, argv);
                }
                else if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded))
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

        // Send the location for completing an encounter
        internal RValue* SendNotchComplete(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (hookHandler.notchCompleteHook != null)
            {
                returnValue = hookHandler.notchCompleteHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call notch complete hook", System.Drawing.Color.Red);
            }

            if (this.inventoryHandler.isActive)
            {
                CompleteNotch();
            }
            return returnValue;
        }

        // After 'completing' the notch, send the location and then spawn any AP treasurespheres
        internal void CompleteNotch()
        {
            SendNotchLoctaion();

            treasuresphereHandler.SpawnTreasuresphere();
        }

        // Send the location for finishing a notch if there is a generic location for it, i.e. battle, chest, or boss (not shop)
        internal void SendNotchLoctaion()
        {
            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                var baseLocation = LocationUtil.GetBaseLocation();

                var characters = HookUtil.GetClass();

                if (conn.session != null)
                {
                    long[] locations = [conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, baseLocation)];

                    if (conn.session.Locations.AllMissingLocations.Contains(locations[0]))
                    {
                        MessageHandler.messageId.Enqueue(0);
                    }

                    for (var i = 0; i < 4; i++)
                    {
                        if (characters[i] == null || characters[i].Equals(""))
                        {
                            continue;
                        }
                        var newLocation = conn.session.Locations.GetLocationIdFromName(ArchipelagoConnection.GAME, baseLocation + " - " + characters[i]);
                        locations = [.. locations, newLocation];
                        if (conn.session.Locations.AllMissingLocations.Contains(newLocation))
                        {
                            MessageHandler.messageId.Enqueue(i);
                        }
                    }
                    conn.session.Locations.CompleteLocationChecksAsync(locations);
                }
            }
        }

        // Remove the go to next screen loader if disconnected
        internal RValue* StopReadyCheck(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (this.rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                if (!this.inventoryHandler.isActive && rnsReloaded.utils.GetGlobalVar("obLobbyType")->ToInt() == 3)
                {
                    HookUtil.FindElementInLayer("PlayerField", "percent", out var fieldElement);
                    if (fieldElement != null)
                    {
                        RValue fieldInstance = ((CLayerInstanceElement*)fieldElement)->Instance;
                        *fieldInstance["percent"] = -0.1;
                    }
                }
            }

            if (hookHandler.readyCheckHook != null)
            {
                returnValue = hookHandler.readyCheckHook.OriginalFunction(self, other, returnValue, argc, argv);
            }

            return returnValue;
        }
    }
}
