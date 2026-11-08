using SectorMenu.Domain;
using Zenject;

namespace SectorMenu.Unity
{
    public sealed class SectorMenuInstaller : Installer<SectorMenuInstaller>
    {
        public override void InstallBindings()
        {
            Container.Bind<ISectorSelectionFactory>().FromInstance(new SectorSelectionFactory()).AsSingle();
            var controllerInput = new ControllerStickInput();
            Container.Bind<IControllerStickInput>().FromInstance(controllerInput).AsSingle();
            Container.Bind<IControllerInput>().FromInstance(controllerInput).AsSingle();
        }
    }
}
