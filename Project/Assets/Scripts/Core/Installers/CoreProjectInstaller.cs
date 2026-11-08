using UnityEngine;
using UnityEngine.InputSystem.UI;
using Zenject;

public class CoreProjectInstaller : MonoInstaller
{
    [SerializeField] private InputSystemUIInputModule _uiInputModule;

    public override void InstallBindings()
    {
        Container.BindInterfacesAndSelfTo<EventManager>().AsSingle();
        Container.Bind<InputSystemUIInputModule>().FromInstance(_uiInputModule).AsSingle();
    }
}
