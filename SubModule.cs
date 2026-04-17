using HarmonyLib;
using Bannerlord.UIExtenderEx;
using TaleWorlds.MountAndBlade;


namespace CLRI
{
    public class SubModule : MBSubModuleBase
    {
        private UIExtender? _uiExtender;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            _uiExtender = new UIExtender("CLRI");
            _uiExtender.Register(typeof(SubModule).Assembly);
            _uiExtender.Enable();
            new Harmony("golancstudio.clri").PatchAll();
        }

        protected override void OnSubModuleUnloaded()
        {
            base.OnSubModuleUnloaded();

        }

        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();

        }
    }
}