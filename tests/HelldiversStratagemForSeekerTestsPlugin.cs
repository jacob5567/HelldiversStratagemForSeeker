using BepInEx;
using ModTestRunner;

namespace HelldiversStratagemForSeeker.Tests
{
    // Registers the HelldiversStratagemForSeeker in-game tests with ModTestRunner, which runs them
    // (mod_test --mod HelldiversStratagemForSeeker). Dev-only: it is never packaged or published.
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    [BepInDependency(HelldiversStratagemForSeekerPlugin.PluginGUID)]
    [BepInDependency(ModTestRunnerPlugin.PluginGUID)]
    public class HelldiversStratagemForSeekerTestsPlugin : BaseUnityPlugin
    {
        public const string PluginGUID = "sevenstack.HelldiversStratagemForSeeker.Tests";
        public const string PluginName = "HelldiversStratagemForSeeker.Tests";
        public const string PluginVersion = "0.0.1";

        private void Awake()
        {
            TestRegistry.Register(new HelldiversStratagemForSeekerTests());
        }
    }
}
