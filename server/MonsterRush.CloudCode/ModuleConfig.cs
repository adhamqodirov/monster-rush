using Unity.Services.CloudCode.Apis.Extensions;
using Unity.Services.CloudCode.Core;

namespace MonsterRush.CloudCode
{
    /// <summary>Registers the services the module's endpoints depend on (Cloud Code creates this once).</summary>
    public sealed class ModuleConfig : ICloudCodeSetup
    {
        public void Setup(ICloudCodeConfig config)
        {
            config.AddGameApiClient();
        }
    }
}
