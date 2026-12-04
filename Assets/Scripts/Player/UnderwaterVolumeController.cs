using UnityEngine;
using UnityEngine.UI;

public class UnderwaterVolumeController : MonoBehaviour
{
    public Transform playerCamera;
    public Collider waterCollider;
    public Image underwaterOverlay;

    void Update()
    {
        bool cameraUnderwater = waterCollider.bounds.Contains(playerCamera.position);

        underwaterOverlay.enabled = cameraUnderwater;
    }
}