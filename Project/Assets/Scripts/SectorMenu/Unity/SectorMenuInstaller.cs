using SectorMenu.Domain;
using Zenject;

namespace SectorMenu.Unity
{
    public sealed class SectorMenuInstaller : Installer<SectorMenuInstaller>
    {
        public override void InstallBindings()
        {
            Container.Bind<ISectorSelectionFactory>().FromInstance(new SectorSelectionFactory()).AsSingle();
            var capture = new InputCapture();
            Container.Bind<IInputCapture>().FromInstance(capture).AsSingle();
            Container.Bind<IInputCaptureState>().FromInstance(capture).AsSingle();
            var physical = new ControllerStickInput();
            Container.Bind<ControllerStickInput>().FromInstance(physical).AsSingle();
            var controllerInput = new CapturedControllerInput(physical, capture);
            Container.Bind<IControllerStickInput>().FromInstance(controllerInput).AsSingle();
            Container.Bind<IControllerInput>().FromInstance(controllerInput).AsSingle();
        }
    }
}
