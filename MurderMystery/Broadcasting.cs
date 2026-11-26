using LabFusion.Network;
using LabFusion.Network.Serialization;
using LabFusion.Player;
using LabFusion.SDK.Modules;

namespace MurderMystery
{
    public class MMM : Module
    {
        public override string Name => "Murder Mystery";
        public override string Author => "AMOAM";
        public override Version Version => new(1, 0, 0);
        public override ConsoleColor Color => ConsoleColor.Red;

        private static List<Action> broadcastQueue = new();

        public static void UpdateQueue()
        {
            if (broadcastQueue.Count > 0)
            {
                broadcastQueue[0].Invoke();
                broadcastQueue.RemoveAt(0);
            }
        }

        protected override void OnModuleRegistered()
        {
            ModuleMessageManager.RegisterHandler<GameBroadcaster>();
        }

        public static void Broadcast(string message, byte target)
        {
            broadcastQueue.Add(() =>
            {
                MessageRelay.RelayModule<GameBroadcaster, BHMessage>(new()
                {
                    Message = message
                }, new MessageRoute(target, NetworkChannel.Reliable));
            });
        }
        
        public static void Broadcast(string message, RelayType target = RelayType.ToClients)
        {
            broadcastQueue.Add(() =>
            {
                MessageRelay.RelayModule<GameBroadcaster, BHMessage>(new()
                {
                    Message = message
                }, new MessageRoute(target, NetworkChannel.Reliable));
            });
        }
    }

    public class GameBroadcaster : ModuleMessageHandler
    {
        protected override void OnHandleMessage(ReceivedMessage msg)
        {
            // UNWRAP MESSAGE

            BHMessage incoming = msg.ReadData<BHMessage>();

            // MelonLogger.Msg(incoming.Message);

            if (msg.Sender == null) return;
            
            PlayerID sender = PlayerIDManager.GetPlayerID((byte)msg.Sender);

            string senderName = MMCore.PlayerName(sender);

            // MelonLogger.Msg("Sent by " + senderName + " (SmallID " + msg.Sender + ")");
            
            // ORGANIZE MESSAGE

            List<StringKey> data = new();

            string[] variables = incoming.Message.Split(",");

            for (int v = 0; v < variables.Length; v++)
            {
                string[] pair = variables[v].Split(":");

                StringKey key = new() 
                {
                    Key = pair[0]
                };

                if (pair.Length > 1) key.Value = pair[1];

                data.Add(key);
            }

            BHCore.Instance.ReceiveMessage(data, sender);
        }
    }

    public class StringKey
    {
        public string Key = "";
        public string Value = "";
    }

    internal class BHMessage : INetSerializable
    {
        public string Message = "";

        public int? GetSize() => sizeof(byte) * 2 + Message.GetSize();
        
        public void Serialize(INetSerializer serializer)
        {
            serializer.SerializeValue(ref Message);
        }
    }
}
