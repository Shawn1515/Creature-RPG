using UnityEngine;
using UnityEngine.UI;

public class UnderwaterVolumeController : MonoBehaviour
{
    public Transform playerCamera;
    public Collider waterCollider;
    public Image underwaterOverlay;

    void Update()
    {
        if(GameManager.Instance.GetState() != GameState.Exploration)
        {
            underwaterOverlay.enabled = false;
            return;
        }
        bool cameraUnderwater = waterCollider.bounds.Contains(playerCamera.position);

        underwaterOverlay.enabled = cameraUnderwater;
    }
}