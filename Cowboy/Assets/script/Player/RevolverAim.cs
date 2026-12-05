using UnityEngine;

// Put this on the Revolver object (the child of the camera)
public class RevolverAim : MonoBehaviour
{
    [SerializeField] private FocusAbility focus;
    [SerializeField] private Vector3 aimPosition = new Vector3(0f, -0.15f, 0.5f);
    [SerializeField] private float aimSpeed = 12f;

    private Vector3 hipPosition;

    private void Awake()
    {
        hipPosition = transform.localPosition;
        if (focus == null) focus = GetComponentInParent<FocusAbility>();
    }

    private void Update()
    {
        // Follows focus mode, so an empty bar also drops the aim
        Vector3 target = focus.IsActive ? aimPosition : hipPosition;

        // Unscaled time keeps the gun responsive during slow motion
        transform.localPosition = Vector3.Lerp(
            transform.localPosition, target, aimSpeed * Time.unscaledDeltaTime);
    }
}