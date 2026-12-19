using Reloaded.Mod.Interfaces;
using RnSArchipelago.Utils;
using RNSReloaded.Interfaces;
using RNSReloaded.Interfaces.Structs;
using static RnSArchipelago.Types.Enums;

namespace RnSArchipelago.Game
{
    internal unsafe class MapHandler
    {
        private readonly WeakReference<IRNSReloaded> rnsReloadedRef;
        private readonly ILogger logger;
        private readonly HookHandler hookHandler;
        private readonly InventoryHandler inventoryHandler;
        private readonly HallwayHandler hallwayHandler;

        internal MapHandler(WeakReference<IRNSReloaded> rnsReloadedRef, ILogger logger, HookHandler hookHandler, InventoryHandler inventoryHandler, HallwayHandler hallwayHandler)
        {
            this.rnsReloadedRef = rnsReloadedRef;
            this.logger = logger;
            this.hookHandler = hookHandler;
            this.inventoryHandler = inventoryHandler;
            this.hallwayHandler = hallwayHandler;
        }

        internal static string GetSelectedKingdom(WeakReference<IRNSReloaded> rnsReloadedRef)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                HookUtil.FindElementInLayer("ItemExtra", "buttonAvailable", out var map);
                if (map != null)
                {
                    var instance2 = (CLayerInstanceElement*)map;
                    RValue instanceValue2 = instance2->Instance;

                    var routeIcons = instanceValue2["buttonAvailable"];
                    return routeIcons->ArrayLength() switch
                    {
                        6 or 7 => instanceValue2["selectedPos"]->ToInt() switch
                        {
                            0 => "hw_keep",
                            1 => "hw_nest",
                            2 => "hw_arsenal",
                            3 => "hw_lighthouse",
                            4 => "hw_streets",
                            5 => "hw_lakeside",
                            _ => "",
                        },
                        4 => instanceValue2["selectedPos"]->ToInt() switch
                        {
                            0 => "hw_darkhall",
                            1 => "hw_sanct",
                            2 => "hw_depths",
                            3 => "hw_aurum",
                            _ => "",
                        },
                        2 => instanceValue2["selectedPos"]->ToInt() switch
                        {
                            0 => "hw_outskirts",
                            1 => "hw_geode",
                            _ => "",
                        },
                        _ => "",
                    };
                }
            }
            return "";
        }

        private void SetMapIconInfo(int index, CLayerElementBase* element, int activated, string desc, string title)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                var instance = (CLayerInstanceElement*)element;
                RValue instanceValue = new(instance->Instance);

                *instanceValue["buttonAvailable"]->Get(index) = activated;

                *instanceValue["buttonStr"]->Get(index) = desc;

                *instanceValue["buttonTitle"]->Get(index) = title;
            }
        }


        // Toggle the kingdom icons on the route selection screen to only display runnable kingdoms + the pale keep for a random one
        internal void ModifyMapKingdomIcons(RValue* buttons, int buttonCount, CLayerElementBase* element)
        {
            if (buttonCount >= 6)
            {
                hallwayHandler.currentKingdomGroup = "kingdom";
                List<string> kingdoms = HallwayUtil.GetRunnableKingdoms(ref hallwayHandler.currentKingdomGroup);

                if ((inventoryHandler.AvailableKingdoms & KingdomFlags.The_Pale_Keep) != 0)
                {
                    SetMapIconInfo(0, element, 1, "The Pale Keep will be visited if possible.", "The Pale Keep");
                }
                else
                {
                    SetMapIconInfo(0, element, 0, "A route will be taken through at random.", "Random");
                }

                if (kingdoms.Contains("hw_nest"))
                {
                    SetMapIconInfo(1, element, 1, "The Scholar's Nest will be visited first.", "Scholar's Nest");
                }
                else
                {
                    SetMapIconInfo(1, element, 0, "A route will be taken through at random.", "Random");
                }

                if (kingdoms.Contains("hw_arsenal"))
                {
                    SetMapIconInfo(2, element, 1, "The King's Arsenal will be visited first.", "King's Arsenal");
                }
                else
                {
                    SetMapIconInfo(2, element, 0, "A route will be taken through at random.", "Random");
                }

                if (kingdoms.Contains("hw_lighthouse"))
                {
                    SetMapIconInfo(3, element, 1, "The Red Darkhouse will be visited first.", "Red Darkhouse");
                }
                else
                {
                    SetMapIconInfo(3, element, 0, "A route will be taken through at random.", "Random");
                }

                if (kingdoms.Contains("hw_streets"))
                {
                    SetMapIconInfo(4, element, 1, "The Churchmouse Streets will be visited first.", "Churchmouse Streets");
                }
                else
                {
                    SetMapIconInfo(4, element, 0, "A route will be taken through at random.", "Random");
                }

                if (kingdoms.Contains("hw_lakeside"))
                {
                    SetMapIconInfo(5, element, 1, "The Emerald Lakeside will be visited first.", "Emerald Lakeside");
                }
                else
                {
                    SetMapIconInfo(5, element, 0, "A route will be taken through at random.", "Random");
                }

                // Always disallow the extras
                *buttons->Get(6) = 0;
                *buttons->Get(7) = 0;
            }
            else if (buttonCount == 4)
            {
                hallwayHandler.currentKingdomGroup = "extra";
                List<string> kingdoms = HallwayUtil.GetRunnableKingdoms(ref hallwayHandler.currentKingdomGroup);

                if ((inventoryHandler.AvailableKingdoms & KingdomFlags.Looping_Hallway) != 0)
                {
                    SetMapIconInfo(0, element, 1, "The Looping Hallway will be visited if possible.", "Looping Hallway");
                }
                else
                {
                    SetMapIconInfo(0, element, 0, "A route will be taken through at random.", "Random");
                }

                if (kingdoms.Contains("hw_sanct"))
                {
                    SetMapIconInfo(1, element, 1, "The Subterra Sanctum will be visited first.", "Subterra Sanctum");
                }
                else
                {
                    SetMapIconInfo(1, element, 0, "A route will be taken through at random.", "Random");
                }

                if (kingdoms.Contains("hw_depths"))
                {
                    SetMapIconInfo(2, element, 1, "The Darkhouse Depths will be visited first.", "Darkhouse Depths");
                }
                else
                {
                    SetMapIconInfo(2, element, 0, "A route will be taken through at random.", "Random");
                }

                if (kingdoms.Contains("hw_aurum"))
                {
                    SetMapIconInfo(3, element, 1, "The Atelier Aurum will be visited first.", "Atelier Aurum");
                }
                else
                {
                    SetMapIconInfo(3, element, 0, "A route will be taken through at random.", "Random");
                }
            }
            else if (buttonCount == 2)
            {
                if ((inventoryHandler.AvailableKingdoms & KingdomFlags.Kingdom_Outskirts) != 0)
                {
                    SetMapIconInfo(0, element, 1, "The Kingdom Outskirts will be visited.", "Kingdom Outskirts");
                }
                else
                {
                    SetMapIconInfo(0, element, 0, "A route will be taken through at random.", "Random");
                }

                if ((inventoryHandler.AvailableKingdoms & KingdomFlags.Crack_in_the_Geode) != 0)
                {
                    SetMapIconInfo(1, element, 1, "The Crack In The Geode will be visited.", "Crack In The Geode");
                }
                else
                {
                    SetMapIconInfo(1, element, 0, "A route will be taken through at random.", "Random");
                }
            }
        }

        // If we are on the route selection screen, update it to match the available kingdoms
        internal RValue* ModifyMapIcons(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                if (hookHandler.fixChooseIconsHook != null)
                {
                    returnValue = hookHandler.fixChooseIconsHook.OriginalFunction(self, other, returnValue, argc, argv);
                }
                else
                {
                    logger.PrintMessage("Unable to call fix choose icons hook", System.Drawing.Color.Red);
                }
                if (inventoryHandler.isActive)
                {
                    HookUtil.FindElementInLayer("ItemExtra", "buttonAvailable", out var element);

                    if (element == null)
                    {
                        return returnValue;
                    }

                    var instance = (CLayerInstanceElement*)element;
                    RValue instanceValue = new(instance->Instance);

                    var routeIcons = instanceValue["buttonAvailable"];
                    var buttonCount = routeIcons->ArrayLength();

                    if (routeIcons != null && routeIcons->ToString() != "unset" && buttonCount > 0)
                    {
                        ModifyMapKingdomIcons(routeIcons, buttonCount, element);
                        returnValue = routeIcons->Get(buttonCount - 1);
                    }
                }
                return returnValue;
            }
            else
            {
                if (hookHandler.fixChooseIconsHook != null)
                {
                    returnValue = hookHandler.fixChooseIconsHook.OriginalFunction(self, other, returnValue, argc, argv);
                }
                else
                {
                    logger.PrintMessage("Unable to call fix choose icons hook", System.Drawing.Color.Red);
                }
            }

            return returnValue;
        }
    }
}
