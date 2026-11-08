using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Canvas))]
public class VRUIRigBinding : MonoBehaviour
{
    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        BindRig();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        BindRig();
    }

    private void BindRig()
    {
        var rig = FindFirstObjectByType<OVRCameraRig>();
        var canvas = GetComponent<Canvas>();
        var input = transform.root.GetComponentInChildren<InputSystemUIInputModule>();

        canvas.worldCamera = rig ? rig.centerEyeAnchor.GetComponent<Camera>() : null;
        if (input)
            input.xrTrackingOrigin = rig ? rig.trackingSpace : null;

        if (!rig)
            return;

        // Place the panel relative to the spawn point, rather than attaching it to the user's head.
        var yaw = Quaternion.Euler(0f, rig.transform.eulerAngles.y, 0f);
        transform.SetPositionAndRotation(rig.transform.position + yaw * new Vector3(0f, 1.5f, 2.2f), yaw);
    }
}
