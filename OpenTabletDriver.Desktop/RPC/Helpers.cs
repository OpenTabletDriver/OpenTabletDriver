using Nerdbank.MessagePack;
using PolyType.SourceGenerator;
using StreamJsonRpc;

namespace OpenTabletDriver.Desktop.RPC
{
    public static class Helpers
    {
        /// <summary>
        /// The default NerdbankMessagePackFormatter with System.Text.Json DOM/JSON type support.
        /// </summary>
        public static readonly MessagePackSerializer UserDataSerializer = NerdbankMessagePackFormatter.DefaultSerializer.WithSystemTextJsonConverters();

        /// <summary>
        /// Generate a new default formatter used for RPC communications.
        /// </summary>
        public static NerdbankMessagePackFormatter GetFormatter() => new()
        {
            TypeShapeProvider = TypeShapeProvider_OpenTabletDriver_Desktop.Default,
            UserDataSerializer = UserDataSerializer,
        };
    }
}
