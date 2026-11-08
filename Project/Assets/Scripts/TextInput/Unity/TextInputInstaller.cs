using VRTextInput.Application;
using Zenject;

namespace VRTextInput.Unity
{
    public sealed class TextInputInstaller : Installer<TextInputInstaller>
    {
        public override void InstallBindings()
        {
            Container.BindInterfacesTo<EventTextInput>().AsSingle();
            Container.BindInterfacesTo<TextDocument>().AsSingle().NonLazy();
        }
    }
}
