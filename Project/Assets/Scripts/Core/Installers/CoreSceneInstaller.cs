using UnityEngine;
using SectorMenu.Unity;
using VRTextInput.Unity;
using VRTextInput.Domain;
using TextEntryModes.Domain;
using TextEntryModes.Unity;
using VRTutorial.Domain;
using VRTutorial.Unity;
using Zenject;

public class CoreSceneInstaller : MonoInstaller
{
    [SerializeField] private OVRCameraRig _cameraRig;
    [SerializeField] private Transform _leftControllerAnchor;
    [SerializeField] private Transform _rightControllerAnchor;
    [SerializeField] private Transform _viewer;
    [SerializeField] private InputModeRoot[] _inputModes;

    public override void InstallBindings()
    {
        Container.Bind<OVRCameraRig>().FromInstance(_cameraRig).AsSingle();
        Container.Bind<ControllerMenuAnchors>().FromInstance(new ControllerMenuAnchors(
            _leftControllerAnchor, _rightControllerAnchor, _viewer)).AsSingle();
        SectorMenuInstaller.Install(Container);
        TextInputInstaller.Install(Container);
        var shift = new ShiftModifier();
        Container.Bind<ShiftModifier>().FromInstance(shift).AsSingle();
        Container.Bind<IShiftModifier>().FromInstance(shift).AsSingle();
        Container.Bind<IHandTextInput>().FromMethod(context => new HandTextInput(
            context.Container.Resolve<ITextInput>(), context.Container.Resolve<IShiftModifier>())).AsSingle();
        Container.Bind<IInputModeSwitcher>().FromInstance(new InputModeSwitcher(_inputModes)).AsSingle();
        Container.Bind<ICoupledInputSessionFactory>().FromMethod(context => new CoupledInputSessionFactory(
            context.Container.Resolve<SectorMenu.Domain.ISectorSelectionFactory>())).AsSingle();
        Container.Bind<TutorialModeCatalog>().FromInstance(new TutorialModeCatalog(_inputModes)).AsSingle();
        Container.Bind<ITutorialSessionFactory>().FromInstance(new TutorialSessionFactory()).AsSingle();
    }
}
