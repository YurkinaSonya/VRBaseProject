using UnityEngine;
using UnityEngine.InputSystem.UI;
using Zenject;

[RequireComponent(typeof(Canvas))]
public sealed class VRUIRigBinding : MonoBehaviour
{
    private OVRCameraRig _rig;
    private InputSystemUIInputModule _input;

    [Inject]
    public void Construct(OVRCameraRig rig, InputSystemUIInputModule input)
    {
        _rig = rig;
        _input = input;
    }

    private void Start()
    {
        GetComponent<Canvas>().worldCamera = _rig.centerEyeAnchor.GetComponent<Camera>();
        _input.xrTrackingOrigin = _rig.trackingSpace;
    }

    private void OnDestroy()
    {
        if (_input && _rig && _input.xrTrackingOrigin == _rig.trackingSpace)
            _input.xrTrackingOrigin = null;
    }
}
