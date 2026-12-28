namespace Game.Core.Net
{
    public enum CommandType : byte { Send = 1, Tank = 2, Rocket = 3 }

    /// <summary>O'yinchidan hostga boradigan buyruq. O'yinchi raqami yo'q: uni host ulanishdan aniqlaydi.</summary>
    public struct NetCommand
    {
        public const int Size = 3;
        public CommandType Type;
        public int FromId;
        public int ToId;

        /// <summary>Yangi buyruq yaratadi.</summary>
        public NetCommand(CommandType type, int fromId, int toId)
        {
            Type = type;
            FromId = fromId;
            ToId = toId;
        }

        /// <summary>Buyruqni baytlarga aylantiradi.</summary>
        public byte[] Encode()
        {
            return new[] { (byte)Type, (byte)FromId, (byte)ToId };
        }

        /// <summary>Baytlarni o'qiydi. Buzuq ma'lumotda false qaytaradi.</summary>
        public static bool TryDecode(byte[] data, out NetCommand command)
        {
            command = default(NetCommand);
            if (data == null || data.Length != Size) return false;
            if (data[0] < (byte)CommandType.Send || data[0] > (byte)CommandType.Rocket) return false;
            command = new NetCommand((CommandType)data[0], data[1], data[2]);
            return true;
        }
    }

    /// <summary>Havoda ketayotgan tank yoki raketa.</summary>
    public sealed class Strike
    {
        public int Id;
        public CommandType Type;
        public int OwnerId;
        public int FromId;
        public int ToId;
        public int TicksLeft;
    }
}
