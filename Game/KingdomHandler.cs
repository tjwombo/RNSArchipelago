using Reloaded.Mod.Interfaces;
using RnSArchipelago.Utils;

using RNSReloaded.Interfaces;
using RNSReloaded.Interfaces.Structs;

namespace RnSArchipelago.Game
{
    internal unsafe class KingdomHandler
    {
        private readonly WeakReference<IRNSReloaded> rnsReloadedRef;
        private readonly ILogger logger;
        private readonly HookHandler hookHandler;
        private readonly InventoryHandler inventoryHandler;
        private readonly RouteHandler routeHandler;
        private readonly Config.Config modConfig;

        internal KingdomHandler(WeakReference<IRNSReloaded> rnsReloadedRef, ILogger logger, HookHandler hookHandler,
            InventoryHandler inventoryHandler, RouteHandler routeHandler, Config.Config modConfig)
        {
            this.rnsReloadedRef = rnsReloadedRef;
            this.logger = logger;
            this.hookHandler = hookHandler;
            this.inventoryHandler = inventoryHandler;
            this.routeHandler = routeHandler;
            this.modConfig = modConfig;

            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                hookHandler.clientSubimgCallback = rnsReloaded.networkUtils.addProtocolDefinition("ap_set_subimg", KingdomUtil.SetSubimg,
                    new("index", TypeToProtobuildType.U8, 0),
                    new("value", TypeToProtobuildType.U8, 0)
                );

                hookHandler.clientHallwayCallback = rnsReloaded.networkUtils.addProtocolDefinition("ap_hallway", KingdomUtil.ReceiveHostHallway,
                    new("index", TypeToProtobuildType.U8, 0),
                    new("hallkey", TypeToProtobuildType.String, ""),
                    new("subimg", TypeToProtobuildType.U8, 0),
                    new("seed", TypeToProtobuildType.U32, 0)
                );

                hookHandler.clientNotchCallback = rnsReloaded.networkUtils.addProtocolDefinition("ap_notch", KingdomUtil.ReceiveHostNotch,
                    new("notchNumber", TypeToProtobuildType.U8, 0),
                    new("type", TypeToProtobuildType.U8, 0),
                    new("dataKey", TypeToProtobuildType.String, ""),
                    new("seed", TypeToProtobuildType.U32, 0),
                    new("flags", TypeToProtobuildType.U8, 0),
                    new("subimgValue", TypeToProtobuildType.U8, -1)
                );

                hookHandler.clientHallwayLengthCallback = rnsReloaded.networkUtils.addProtocolDefinition("ap_hallway_length", KingdomUtil.SetHallwayLength,
                    new NetworkArgs("hallwayNumber", TypeToProtobuildType.U8, 0)
                );
            }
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
    }
}