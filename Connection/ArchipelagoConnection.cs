using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Models;
using Archipelago.MultiClient.Net.Packets;

using Reloaded.Mod.Interfaces;
using RnSArchipelago.Game;
using RnSArchipelago.Utils;
using RNSReloaded.Interfaces;
using RNSReloaded.Interfaces.Structs;

namespace RnSArchipelago.Connection
{
    internal class ArchipelagoConnection
    {
        private readonly WeakReference<IRNSReloaded> rnsReloadedRef;
        private readonly ILogger logger;
        private readonly HookHandler hookHandler;
        private readonly InventoryHandler inventoryHandler;
        private readonly SaveHandler saveHandler;
        private LobbySettingsHandler lobbySettingsHandler = null!;
        private readonly Config.Config config;

        internal readonly MessageHandler messageHandler;

        internal ArchipelagoSession? session;
        internal bool isHost = true;
        internal int clientId = 0;

        private static readonly NetworkVersion VERSION = new(0, 6, 7);
        internal static readonly string GAME = "Rabbit and Steel";
        private string modVersion;

        internal ArchipelagoConnection(WeakReference<IRNSReloaded> rnsReloadedRef, ILogger logger,
            HookHandler hookHandler, InventoryHandler inventoryHandler, SaveHandler saveHandler,
            ScoutHandler scoutHandler, Config.Config config, String modVersion)
        {
            this.rnsReloadedRef = rnsReloadedRef;
            this.logger = logger;
            this.hookHandler = hookHandler;
            this.inventoryHandler = inventoryHandler;
            this.saveHandler = saveHandler;
            this.config = config;

            this.messageHandler = new MessageHandler(rnsReloadedRef, logger, hookHandler, inventoryHandler, scoutHandler, config);

            this.modVersion = modVersion;

            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                hookHandler.clientApConnectCallback = rnsReloaded.networkUtils.addProtocolDefinition("ap_connect", ReceiveClientConnection, 
                    new("id", TypeToProtobuildType.U8, 0), 
                    new("address", TypeToProtobuildType.String, ""), 
                    new("name", TypeToProtobuildType.String, ""), 
                    new("password", TypeToProtobuildType.String, "")
                );

                hookHandler.clientSyncCallback = rnsReloaded.networkUtils.addProtocolDefinition("ap_sync", ReceiveClientSync,
                    new("protocol", TypeToProtobuildType.String, ""),
                    new("clientId", TypeToProtobuildType.U8, "")
                );
            }

            this.inventoryHandler.SendGoal += SendGoal;
        }

        internal void SetLobbySettings(LobbySettingsHandler lobbySettingsHandler)
        {
            this.lobbySettingsHandler = lobbySettingsHandler;
        }

        // Send the goal packet
        private void SendGoal()
        {
            session?.SetGoalAchieved();
        }

        // Disconnect the client
        internal unsafe RValue* HandleClientDisconnect(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (hookHandler.handleClientDisconnectHook != null)
            {
                returnValue = hookHandler.handleClientDisconnectHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                logger.PrintMessage("Unable to call client disconnect hook", System.Drawing.Color.Red);
            }

            return returnValue;
        }

        internal unsafe RValue* JoinAsNormalLobby(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                *rnsReloaded.utils.GetGlobalVar("obLobbyType") = 2;
            }

            if (hookHandler.joinLobbyHook != null)
            {
                returnValue = hookHandler.joinLobbyHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                logger.PrintMessage("Unable to call client disconnect hook", System.Drawing.Color.Red);
            }

            return returnValue;
        }

        // Send the connection command to the client joining
        internal unsafe RValue* SendClientConnection(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (hookHandler.sendClientConnectionHook != null)
            {
                returnValue = hookHandler.sendClientConnectionHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                logger.PrintMessage("Unable to call send client connect hook", System.Drawing.Color.Red);
            }

            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                if (rnsReloaded.utils.GetGlobalVar("obLobbyType")->ToInt() == 3)
                {
                    rnsReloaded.networkUtils.addProtocolToBuffer("ap_connect", *argv[0], *argv[1], config.StartUpConfig.ArchipelagoAddress, config.StartUpConfig.ArchipelagoName, config.StartUpConfig.ArchipelagoPassword);
                }
            }

            return returnValue;
        }

        internal unsafe void SendHallwayData(ref RValue buffer)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                HookUtil.FindElementInLayer("RunMenu_Blocker", "stageNameKey", out var element);

                var instance = (CLayerInstanceElement*)element;
                RValue instanceValue = new(instance->Instance);

                var hallkey = instanceValue["hallkey"];
                var hallsubimg = instanceValue["hallsubimg"];
                var hallseed = instanceValue["hallseed"];

                var hallkeyLength = instanceValue["hallwayNumber"]->ToInt();

                for (var i = 0; i < hallkeyLength; i++)
                {

                    if (buffer.Type != RValueType.Undefined)
                    {
                        rnsReloaded.networkUtils.addProtocolToBuffer("ap_hallway", buffer, i, *hallkey->Get(i), *hallsubimg->Get(i), *hallseed->Get(i));
                    }
                    else
                    {
                        buffer = rnsReloaded.networkUtils.createProtocolBuffer("ap_hallway", i, *hallkey->Get(i), *hallsubimg->Get(i), *hallseed->Get(i))!.Value;
                    }
                }

                if (buffer.Type != RValueType.Undefined)
                {
                    rnsReloaded.networkUtils.addProtocolToBuffer("ap_hallway_length", buffer, hallkeyLength);
                }
                else
                {
                    buffer = rnsReloaded.networkUtils.createProtocolBuffer("ap_hallway_length", hallkeyLength)!.Value;
                }
                
            }
        }

        internal unsafe void SendNotchData(ref RValue buffer)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                HookUtil.FindElementInLayer("RunMenu_Blocker", "stageNameKey", out var element);

                var instance = (CLayerInstanceElement*)element;
                RValue instanceValue = new(instance->Instance);

                var notches = instanceValue["notches"];
                var notchNumber = instanceValue["notchNumber"];
                var subimg = instanceValue["xSubimg"];

                for (var i = 0; i < notchNumber->ToInt(); i++)
                {
                    if (buffer.Type != RValueType.Undefined)
                    {
                        rnsReloaded.networkUtils.addProtocolToBuffer("ap_notch", buffer, i, *notches->Get(i)->Get(0), *notches->Get(i)->Get(1), *notches->Get(i)->Get(2), *notches->Get(i)->Get(3), *subimg->Get(i));
                    }
                    else
                    {
                        buffer = rnsReloaded.networkUtils.createProtocolBuffer("ap_notch", i, *notches->Get(i)->Get(0), *notches->Get(i)->Get(1), *notches->Get(i)->Get(2), *notches->Get(i)->Get(3), *subimg->Get(i))!.Value;
                    }
                }
            }
        }

        // Connect to the host's AP session
        internal unsafe void ReceiveClientConnection(RValue dsmap)
        {

            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                if (rnsReloaded.ExecuteCodeFunction("ds_map_find_value", [dsmap, "id"])!.Value.ToInt() == rnsReloaded.FindGlobalValue("clientOwnId")->ToInt())
                {
                    config.StartUpConfig.ArchipelagoAddress = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", [dsmap, "address"])!.Value.ToString();
                    config.StartUpConfig.ArchipelagoName = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", [dsmap, "name"])!.Value.ToString();
                    config.StartUpConfig.ArchipelagoPassword = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", [dsmap, "password"])!.Value.ToString();

                    isHost = false;
                    _ = StartConnection(true);

                    saveHandler.UnlockSaveInfo();

                    *rnsReloaded.utils.GetGlobalVar("obLobbyType") = 3;

                    this.logger.PrintMessage("Client Connected", System.Drawing.Color.Orange);
                }
            }

        }

        // Request host to send an ap protocol
        internal void RequestSync(string protocol, int clientId, ref RValue buffer)
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
            {
                if (buffer.Type != RValueType.Undefined) {
                    rnsReloaded.networkUtils.addProtocolToBuffer("ap_sync", buffer, protocol, clientId);
                } else {
                    buffer = rnsReloaded.networkUtils.createProtocolBuffer("ap_sync", protocol, clientId)!.Value;
                }
            }
        }

        internal unsafe void ReceiveClientSync(RValue dsmap)
        {

            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded) && isHost)
            {
                var protocol = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", [dsmap, "protocol"])!.Value.ToString();
                var clientId = rnsReloaded.ExecuteCodeFunction("ds_map_find_value", [dsmap, "clientId"])!.Value.ToInt();
                RValue buffer = new();
                switch(protocol)
                {
                    case "ap_hallway":
                        SendHallwayData(ref buffer);
                        break;
                    case "ap_notch":
                        SendNotchData(ref buffer);
                        break;
                }
                rnsReloaded.networkUtils.sendProtocolBuffer(buffer, clientId);
            }

        }

        // Create and validate the websocket connection to archipelago before moving to the character selection room
        internal unsafe RValue* CreateArchipelagoWebsocket(
            CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv
        )
        {
            if (!rnsReloadedRef.TryGetTarget(out var rnsReloaded)) return returnValue;

            // If the lobby type is archipelago set up the websocket
            if (lobbySettingsHandler != null && rnsReloaded.utils.GetGlobalVar("obLobbyType")->ToInt() == 3)
            {
                config.StartUpConfig.ArchipelagoName = lobbySettingsHandler.ArchipelagoName;
                config.StartUpConfig.ArchipelagoAddress = lobbySettingsHandler.ArchipelagoAddress;
                config.StartUpConfig.ArchipelagoPassword = lobbySettingsHandler.ArchipelagoPassword;
                config.Save?.Invoke();

                isHost = true;
                _ = StartConnection(true);

                saveHandler.UnlockSaveInfo();

                this.logger.PrintMessage(modVersion, System.Drawing.Color.DarkOrange);

                // Setup as if a friends only lobby or solo lobby based on the number of players
                if (lobbySettingsHandler.ArchipelagoNum > 1)
                {
                    *rnsReloaded.utils.GetGlobalVar("obLobbyType") = 1;
                }
                else
                {
                    // TODO: Fix this as there was errors stopping a single player lobby
                    //*rnsReloaded.utils.GetGlobalVar("obLobbyType") = 0;
                    *rnsReloaded.utils.GetGlobalVar("obLobbyType") = 1;
                }
                if (hookHandler.archipelagoWebsocketHook != null)
                {
                    returnValue = hookHandler.archipelagoWebsocketHook.OriginalFunction(self, other, returnValue, argc, argv);
                }
                else
                {
                    this.logger.PrintMessage("Unable to call archipelago websocket hook", System.Drawing.Color.Red);
                }

                // Return to archipelago lobby
                *rnsReloaded.utils.GetGlobalVar("obLobbyType") = 3;
            }
            else
            {
                //TODO: RESTORE SAVE FILE ON REACHING LOBBY ROOM / DISBANDING INSTEAD OF ENTERING AP ROOM TYPE
                saveHandler.RestoreSaveInfo();

                // Continue normally
                if (hookHandler.archipelagoWebsocketHook != null)
                {
                    returnValue = hookHandler.archipelagoWebsocketHook.OriginalFunction(self, other, returnValue, argc, argv);
                }
                else
                {
                    this.logger.PrintMessage("Unable to call archipelago websocket hook", System.Drawing.Color.Red);
                }
            }

            return returnValue;
        }

        // Attempt to start a connection to archipelago with the given configs
        internal async Task StartConnection(bool returnToTitle = false)
        {
            var address = config.StartUpConfig.ArchipelagoAddress;

            if (session == null || !session.Socket.Connected)
            {
                session = ArchipelagoSessionFactory.CreateSession(address);

                if (rnsReloadedRef.TryGetTarget(out var rnsReloaded))
                {
                    session.Socket.PacketReceived += this.messageHandler.OnPacketReceived;
                    session.MessageLog.OnMessageReceived += this.messageHandler.OnMessageReceived;
                    session.Socket.SocketOpened += ConnectionOpened;
                    session.Socket.ErrorReceived += ErrorReceived;
                    session.Socket.SocketClosed += ConnectionClosed;
                }

                try
                {
                    var roomInfo = await session.ConnectAsync();
                    JoinRoom(roomInfo!);
                }
                catch (Exception e)
                {
                    LoginFailure failure = new(e.GetBaseException().Message);
                    string errorMessage = $"Failed to Connect to {address}:";
                    foreach (string error in failure.Errors)
                    {
                        errorMessage += $"\n    {error}";
                    }
                    foreach (ConnectionRefusedError error in failure.ErrorCodes)
                    {
                        errorMessage += $"\n    {error}";
                    }
                    logger.PrintMessage(errorMessage, System.Drawing.Color.Red);

                    if (returnToTitle)
                    {
                        this.messageHandler.errorMessage = "Could not connect to the multiworld";

                        session.Socket.PacketReceived -= this.messageHandler.OnPacketReceived;
                        session.MessageLog.OnMessageReceived -= this.messageHandler.OnMessageReceived;
                        session.Socket.SocketOpened -= ConnectionOpened;
                        session.Socket.ErrorReceived -= ErrorReceived;
                        session.Socket.SocketClosed -= ConnectionClosed;
                        session = null;
                    }
                }
            }
        }

        // Return to the lobby settings
        internal unsafe RValue* ResetConn(CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv)
        {
            if (hookHandler.resetConnHook != null)
            {
                hookHandler.resetConnHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call reset conn hook", System.Drawing.Color.Red);
            }

            // Reset the lobby type so that joining into a non AP lobby afterwards isn't broken
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded) && !isHost)
            {
                *rnsReloaded.utils.GetGlobalVar("obLobbyType") = 0;
            }

            ResetConn();

            return returnValue;
        }

        // Reset the archipelago connection and inventory
        internal void ResetConn()
        {
            this.inventoryHandler.Reset();

            if (this.session != null && this.session.Socket != null)
            {
                if (this.session.Socket.Connected)
                {
                    this.session.Socket.DisconnectAsync().Wait();
                }

                session.Socket.PacketReceived -= this.messageHandler.OnPacketReceived;
                session.MessageLog.OnMessageReceived -= this.messageHandler.OnMessageReceived;
                session.Socket.SocketOpened -= ConnectionOpened;
                session.Socket.ErrorReceived -= ErrorReceived;
                session.Socket.SocketClosed -= ConnectionClosed;
            }

            this.session = null;
            isHost = true; // Need to reset this because leaving crashes if we skip change_stage call, which we do for clients
            clientId = 0;
            inventoryHandler.lastRecievedIndex = -1;
        }

        internal void ConnectionOpened()
        {
            this.logger.PrintMessage("Connection opened", System.Drawing.Color.DarkOrange);
        }

        internal void ConnectionClosed(string reason)
        {
            logger.PrintMessage("Connection closed: " + reason, System.Drawing.Color.Red);
            this.messageHandler.errorMessage = "Disconnected from the multiworld";
            if (session != null && session.Socket != null)
            {
                session.MessageLog.OnMessageReceived -= this.messageHandler.OnMessageReceived;
                session.Socket.SocketOpened -= ConnectionOpened;
                session.Socket.SocketClosed -= ConnectionClosed;
            }
        }

        internal async void ErrorReceived(Exception e, string message)
        {
            logger.PrintMessage(e + ": " + message, System.Drawing.Color.Red);

            if (message == "The remote party closed the WebSocket connection without completing the close handshake." ||
                message.Contains("Unable to connect to the remote server"))
            {
                this.messageHandler.errorMessage = "Disconnected from the multiworld";
                session = null;
            }

            if (session != null)
            {
                try
                {
                    await session.Socket.DisconnectAsync();
                }
                catch (Exception err)
                {
                    logger.PrintMessage("Error in disconnecting: " + err, System.Drawing.Color.Red);
                    session = null;
                }
            }

            this.inventoryHandler.Reset();
        }

        // Attempt to join the archipelago room with the provided data
        internal void JoinRoom(RoomInfoPacket roomInfo)
        {
            var name = config.StartUpConfig.ArchipelagoName;
            var password = config.StartUpConfig.ArchipelagoPassword;

            var connect = new ConnectPacket();
            if (roomInfo.Password)
            {
                connect.Password = password;
            }
            connect.Game = GAME;
            connect.Name = name;
            connect.Version = VERSION;

            connect.ItemsHandling = ItemsHandlingFlags.AllItems;
            connect.Tags = ["AP"]; // TODO: Read from settings (or roominfo?) to get deathlink
            connect.RequestSlotData = true;

            Thread.Sleep(100);

            var data = new GetDataPackagePacket
            {
                Games = ["Rabbit and Steel"]
            };
            session?.Socket.SendMultiplePacketsAsync(new List<ArchipelagoPacketBase>() { data, connect }).Wait();
        }

        internal unsafe RValue* Reconnect(
            CInstance* self, CInstance* other, RValue* returnValue, int argc, RValue** argv
        )
        {
            if (rnsReloadedRef.TryGetTarget(out var rnsReloaded) && 
                (rnsReloaded.FindValue(self, "name")->ToString() == "connected to archipelago" || rnsReloaded.FindValue(self, "name")->ToString() == "disconencted - click to reconnect"))
            {
                logger.PrintMessage("Attempting to Reconnect", System.Drawing.Color.Red);
                StartConnection().Wait();
                rnsReloaded.ExecuteScript("scr_runmenu_lobbysettings_return", null, null, []);

                return returnValue;
            }

            if (hookHandler.reconnectHook != null)
            {
                hookHandler.reconnectHook.OriginalFunction(self, other, returnValue, argc, argv);
            }
            else
            {
                this.logger.PrintMessage("Unable to call reconnect hook", System.Drawing.Color.Red);
            }

            return returnValue;
        }
    }
}